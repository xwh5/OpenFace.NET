using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace OpenFace.NET.Storage;

/// <summary>
/// SQLite implementation of attendance storage.
/// </summary>
public sealed class SqliteAttendanceStore : IAttendanceStore, IDisposable
{
    private readonly string _connectionString;
    private readonly ILogger<SqliteAttendanceStore>? _logger;
    private SqliteConnection? _connection;

    /// <summary>
    /// Initializes a new instance of the SqliteAttendanceStore.
    /// </summary>
    /// <param name="dbPath">Path to the SQLite database file.</param>
    /// <param name="logger">Optional logger for diagnostic messages.</param>
    public SqliteAttendanceStore(string dbPath, ILogger<SqliteAttendanceStore>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(dbPath);
        _logger = logger;
        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS persons (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                embedding BLOB NOT NULL,
                registered_at TEXT NOT NULL,
                metadata TEXT
            );

            CREATE TABLE IF NOT EXISTS attendance (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                person_name TEXT NOT NULL,
                person_id TEXT NOT NULL,
                timestamp TEXT NOT NULL,
                confidence REAL NOT NULL,
                liveness_verified INTEGER NOT NULL,
                remarks TEXT,
                FOREIGN KEY (person_id) REFERENCES persons(id)
            );

            CREATE INDEX IF NOT EXISTS idx_attendance_date ON attendance(timestamp);
            CREATE INDEX IF NOT EXISTS idx_attendance_person ON attendance(person_id);
        ";
        command.ExecuteNonQuery();
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<AttendanceRecord>> QueryAsync(DateTime date, string? personName = null)
    {
        var connection = await GetConnectionAsync();
        var command = connection.CreateCommand();

        var startOfDay = date.Date;
        var endOfDay = startOfDay.AddDays(1);

        if (personName != null)
        {
            command.CommandText = @"
                SELECT id, person_name, person_id, timestamp, confidence, liveness_verified, remarks
                FROM attendance
                WHERE timestamp >= @start AND timestamp < @end AND person_name = @personName
                ORDER BY timestamp DESC";
            command.Parameters.AddWithValue("@personName", personName);
        }
        else
        {
            command.CommandText = @"
                SELECT id, person_name, person_id, timestamp, confidence, liveness_verified, remarks
                FROM attendance
                WHERE timestamp >= @start AND timestamp < @end
                ORDER BY timestamp DESC";
        }

        command.Parameters.AddWithValue("@start", startOfDay.ToString("o"));
        command.Parameters.AddWithValue("@end", endOfDay.ToString("o"));

        var records = new List<AttendanceRecord>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            records.Add(new AttendanceRecord(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                DateTime.Parse(reader.GetString(3)),
                reader.GetFloat(4),
                reader.GetInt32(5) == 1,
                reader.IsDBNull(6) ? null : reader.GetString(6)
            ));
        }

        return records;
    }

    /// <inheritdoc/>
    public async Task SaveAsync(AttendanceRecord record)
    {
        var connection = await GetConnectionAsync();
        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO attendance (person_name, person_id, timestamp, confidence, liveness_verified, remarks)
            VALUES (@personName, @personId, @timestamp, @confidence, @livenessVerified, @remarks)";

        command.Parameters.AddWithValue("@personName", record.PersonName);
        command.Parameters.AddWithValue("@personId", record.PersonId);
        command.Parameters.AddWithValue("@timestamp", record.Timestamp.ToString("o"));
        command.Parameters.AddWithValue("@confidence", record.Confidence);
        command.Parameters.AddWithValue("@livenessVerified", record.LivenessVerified ? 1 : 0);
        command.Parameters.AddWithValue("@remarks", record.Remarks ?? (object)DBNull.Value);

        await command.ExecuteNonQueryAsync();
    }

    /// <inheritdoc/>
    public async Task<string> RegisterPersonAsync(string name, float[] embedding, string? metadata = null)
    {
        var personId = Guid.NewGuid().ToString();
        var connection = await GetConnectionAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO persons (id, name, embedding, registered_at, metadata)
            VALUES (@id, @name, @embedding, @registeredAt, @metadata)";

        command.Parameters.AddWithValue("@id", personId);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@embedding", SerializeEmbedding(embedding));
        command.Parameters.AddWithValue("@registeredAt", DateTime.UtcNow.ToString("o"));
        command.Parameters.AddWithValue("@metadata", metadata ?? (object)DBNull.Value);

        await command.ExecuteNonQueryAsync();
        return personId;
    }

    /// <inheritdoc/>
    public async Task<PersonRecord?> FindPersonAsync(float[] embedding, float threshold = 0.7f)
    {
        var connection = await GetConnectionAsync();
        var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, embedding, registered_at, metadata FROM persons";

        PersonRecord? bestMatch = null;
        double bestSimilarity = threshold;

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var storedEmbedding = DeserializeEmbedding(reader.GetFieldValue<byte[]>(2));
            var similarity = CosineSimilarity(embedding, storedEmbedding);

            if (similarity > bestSimilarity)
            {
                bestSimilarity = similarity;
                bestMatch = new PersonRecord(
                    reader.GetString(0),
                    reader.GetString(1),
                    storedEmbedding,
                    DateTime.Parse(reader.GetString(3)),
                    reader.IsDBNull(4) ? null : reader.GetString(4)
                );
            }
        }

        return bestMatch;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<PersonRecord>> GetAllPersonsAsync()
    {
        var connection = await GetConnectionAsync();
        var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, embedding, registered_at, metadata FROM persons ORDER BY registered_at DESC";

        var persons = new List<PersonRecord>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            persons.Add(new PersonRecord(
                reader.GetString(0),
                reader.GetString(1),
                DeserializeEmbedding(reader.GetFieldValue<byte[]>(2)),
                DateTime.Parse(reader.GetString(3)),
                reader.IsDBNull(4) ? null : reader.GetString(4)
            ));
        }

        return persons;
    }

    /// <inheritdoc/>
    public async Task DeletePersonAsync(string personId)
    {
        var connection = await GetConnectionAsync();

        using var transaction = connection.BeginTransaction();

        var deleteAttendance = connection.CreateCommand();
        deleteAttendance.CommandText = "DELETE FROM attendance WHERE person_id = @personId";
        deleteAttendance.Parameters.AddWithValue("@personId", personId);
        deleteAttendance.Transaction = transaction;

        var deletePerson = connection.CreateCommand();
        deletePerson.CommandText = "DELETE FROM persons WHERE id = @id";
        deletePerson.Parameters.AddWithValue("@id", personId);
        deletePerson.Transaction = transaction;

        await deleteAttendance.ExecuteNonQueryAsync();
        await deletePerson.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
    }

    private async Task<SqliteConnection> GetConnectionAsync()
    {
        if (_connection == null)
        {
            _connection = new SqliteConnection(_connectionString);
            await _connection.OpenAsync();
        }
        else if (_connection.State != System.Data.ConnectionState.Open)
        {
            await _connection.OpenAsync();
        }

        return _connection;
    }

    private static byte[] SerializeEmbedding(float[] embedding)
    {
        var bytes = new byte[embedding.Length * 4];
        Buffer.BlockCopy(embedding, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static float[] DeserializeEmbedding(byte[] data)
    {
        var embedding = new float[data.Length / 4];
        Buffer.BlockCopy(data, 0, embedding, 0, data.Length);
        return embedding;
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        var dotProduct = 0.0;
        for (var i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
        }
        return dotProduct;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _connection?.Dispose();
    }
}