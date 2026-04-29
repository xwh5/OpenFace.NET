namespace OpenFace.NET.Storage;

/// <summary>
/// Represents an attendance record.
/// </summary>
public record AttendanceRecord(
    /// <summary>
    /// Unique identifier for the record.
    /// </summary>
    int Id,

    /// <summary>
    /// Name of the person.
    /// </summary>
    string PersonName,

    /// <summary>
    /// Person ID (from registration).
    /// </summary>
    string PersonId,

    /// <summary>
    /// Timestamp of the attendance check.
    /// </summary>
    DateTime Timestamp,

    /// <summary>
    /// Recognition confidence score (0.0 to 1.0).
    /// </summary>
    float Confidence,

    /// <summary>
    /// Whether liveness was verified.
    /// </summary>
    bool LivenessVerified,

    /// <summary>
    /// Optional remarks or notes.
    /// </summary>
    string? Remarks = null);

/// <summary>
/// Represents a registered person.
/// </summary>
public record PersonRecord(
    /// <summary>
    /// Unique identifier for the person.
    /// </summary>
    string Id,

    /// <summary>
    /// Name of the person.
    /// </summary>
    string Name,

    /// <summary>
    /// Face embedding vector (512 dimensions).
    /// </summary>
    float[] Embedding,

    /// <summary>
    /// Registration timestamp.
    /// </summary>
    DateTime RegisteredAt,

    /// <summary>
    /// Optional metadata (department, employee ID, etc.).
    /// </summary>
    string? Metadata = null);

/// <summary>
/// Interface for attendance storage implementations.
/// </summary>
public interface IAttendanceStore
{
    /// <summary>
    /// Queries attendance records by date and optional person filter.
    /// </summary>
    /// <param name="date">Date to query.</param>
    /// <param name="personName">Optional person name filter.</param>
    /// <returns>Collection of matching attendance records.</returns>
    Task<IEnumerable<AttendanceRecord>> QueryAsync(DateTime date, string? personName = null);

    /// <summary>
    /// Saves an attendance record.
    /// </summary>
    /// <param name="record">Attendance record to save.</param>
    Task SaveAsync(AttendanceRecord record);

    /// <summary>
    /// Registers a new person with their face embedding.
    /// </summary>
    /// <param name="name">Name of the person.</param>
    /// <param name="embedding">Face embedding vector.</param>
    /// <param name="metadata">Optional metadata.</param>
    /// <returns>Generated person ID.</returns>
    Task<string> RegisterPersonAsync(string name, float[] embedding, string? metadata = null);

    /// <summary>
    /// Finds the most similar registered person to the given embedding.
    /// </summary>
    /// <param name="embedding">Query embedding vector.</param>
    /// <param name="threshold">Similarity threshold (0.0 to 1.0).</param>
    /// <returns>Matching person or null if no match found.</returns>
    Task<PersonRecord?> FindPersonAsync(float[] embedding, float threshold = 0.7f);

    /// <summary>
    /// Gets all registered persons.
    /// </summary>
    /// <returns>Collection of all registered persons.</returns>
    Task<IEnumerable<PersonRecord>> GetAllPersonsAsync();

    /// <summary>
    /// Deletes a registered person.
    /// </summary>
    /// <param name="personId">ID of the person to delete.</param>
    Task DeletePersonAsync(string personId);
}