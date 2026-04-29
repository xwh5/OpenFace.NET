using FluentAssertions;
using OpenFace.NET.Storage;

namespace OpenFace.NET.Tests.Storage;

public class SqliteAttendanceStoreTests : IDisposable
{
    private readonly string _dbPath;
    private readonly SqliteAttendanceStore _store;
    private bool _disposed;

    public SqliteAttendanceStoreTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.db");
        _store = new SqliteAttendanceStore(_dbPath);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _store.Dispose();
        }
    }

    [Fact]
    public async Task RegisterPersonAsync_ShouldReturnPersonId()
    {
        // Arrange
        var name = "Test Person";
        var embedding = GenerateRandomEmbedding();

        // Act
        var personId = await _store.RegisterPersonAsync(name, embedding, "metadata");

        // Assert
        personId.Should().NotBeNullOrEmpty();
        personId.Should().HaveLength(36); // GUID format
    }

    [Fact]
    public async Task FindPersonAsync_WithNoMatch_ShouldReturnNull()
    {
        // Arrange
        var embedding = GenerateRandomEmbedding();

        // Act
        var result = await _store.FindPersonAsync(embedding, threshold: 0.9f);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_ShouldStoreAttendanceRecord()
    {
        // Arrange
        var personId = await _store.RegisterPersonAsync("Test", GenerateRandomEmbedding(), null);
        var record = new AttendanceRecord(
            0,
            "Test Person",
            personId,
            DateTime.UtcNow,
            0.95f,
            true,
            "Test remark"
        );

        // Act
        await _store.SaveAsync(record);
        var records = await _store.QueryAsync(DateTime.UtcNow.Date);

        // Assert
        records.Should().HaveCount(1);
        records.First().PersonName.Should().Be("Test Person");
        records.First().Confidence.Should().Be(0.95f);
    }

    [Fact]
    public async Task QueryAsync_WithDateFilter_ShouldReturnOnlyRecordsForThatDate()
    {
        // Arrange
        var personId = await _store.RegisterPersonAsync("Test", GenerateRandomEmbedding(), null);
        await _store.SaveAsync(new AttendanceRecord(
            0, "Test", personId, DateTime.UtcNow.AddDays(-1), 0.9f, true, null));
        await _store.SaveAsync(new AttendanceRecord(
            0, "Test", personId, DateTime.UtcNow, 0.95f, true, null));

        // Act
        var todayRecords = await _store.QueryAsync(DateTime.UtcNow.Date);

        // Assert
        todayRecords.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetAllPersonsAsync_ShouldReturnAllRegisteredPersons()
    {
        // Arrange
        await _store.RegisterPersonAsync("Person 1", GenerateRandomEmbedding(), null);
        await _store.RegisterPersonAsync("Person 2", GenerateRandomEmbedding(), null);

        // Act
        var persons = await _store.GetAllPersonsAsync();

        // Assert
        persons.Should().HaveCount(2);
    }

    [Fact]
    public async Task DeletePersonAsync_ShouldRemovePersonAndAttendance()
    {
        // Arrange
        var personId = await _store.RegisterPersonAsync("ToDelete", GenerateRandomEmbedding(), null);
        await _store.SaveAsync(new AttendanceRecord(
            0, "ToDelete", personId, DateTime.UtcNow, 0.9f, true, null));

        // Act
        await _store.DeletePersonAsync(personId);
        var persons = await _store.GetAllPersonsAsync();
        var records = await _store.QueryAsync(DateTime.UtcNow.Date);

        // Assert
        persons.Should().BeEmpty();
        records.Should().BeEmpty();
    }

    private static float[] GenerateRandomEmbedding()
    {
        var embedding = new float[512];
        var random = new Random();
        for (var i = 0; i < 512; i++)
        {
            embedding[i] = (float)(random.NextDouble() - 0.5);
        }
        // L2 normalize
        var norm = MathF.Sqrt(embedding.Sum(x => x * x));
        for (var i = 0; i < 512; i++)
            embedding[i] /= norm;
        return embedding;
    }
}