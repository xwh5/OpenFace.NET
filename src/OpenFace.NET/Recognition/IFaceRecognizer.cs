namespace OpenFace.NET.Recognition;

/// <summary>
/// Interface for face recognition implementations.
/// </summary>
public interface IFaceRecognizer
{
    /// <summary>
    /// Extracts a face embedding vector from the provided face image.
    /// </summary>
    /// <param name="faceImagePath">Path to the face image file (cropped face).</param>
    /// <returns>512-dimensional embedding vector normalized to unit length.</returns>
    Task<float[]> ExtractAsync(string faceImagePath);

    /// <summary>
    /// Extracts a face embedding vector from the provided face image data.
    /// </summary>
    /// <param name="faceData">Raw face image bytes (RGB format, cropped to face).</param>
    /// <param name="width">Image width.</param>
    /// <param name="height">Image height.</param>
    /// <returns>512-dimensional embedding vector normalized to unit length.</returns>
    Task<float[]> ExtractAsync(byte[] faceData, int width, int height);

    /// <summary>
    /// Compares two face embeddings and returns similarity score.
    /// </summary>
    /// <param name="embedding1">First embedding vector.</param>
    /// <param name="embedding2">Second embedding vector.</param>
    /// <returns>Similarity score (0.0 = different, 1.0 = identical).</returns>
    double Compare(float[] embedding1, float[] embedding2);

    /// <summary>
    /// Gets the dimension of the embedding vector produced by this recognizer.
    /// </summary>
    int EmbeddingDimension { get; }
}