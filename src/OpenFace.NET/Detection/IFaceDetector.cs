namespace OpenFace.NET.Detection;

/// <summary>
/// Represents a detected face with bounding box and facial landmarks.
/// </summary>
public readonly record struct FaceDetectionResult(
    /// <summary>
    /// Bounding box of the detected face.
    /// </summary>
    FaceRect Rect,

    /// <summary>
    /// Five facial landmarks (eyes, nose, mouth corners).
    /// </summary>
    FacialLandmarks Landmarks,

    /// <summary>
    /// Detection confidence score (0.0 to 1.0).
    /// </summary>
    float Confidence);

/// <summary>
/// Face bounding box coordinates.
/// </summary>
public readonly record struct FaceRect(
    /// <summary>
    /// X coordinate of the top-left corner.
    /// </summary>
    float X,

    /// <summary>
    /// Y coordinate of the top-left corner.
    /// </summary>
    float Y,

    /// <summary>
    /// Width of the bounding box.
    /// </summary>
    float Width,

    /// <summary>
    /// Height of the bounding box.
    /// </summary>
    float Height)
{
    /// <summary>
    /// Center point of the face rectangle.
    /// </summary>
    public float CenterX => X + Width / 2;

    /// <summary>
    /// Center point of the face rectangle.
    /// </summary>
    public float CenterY => Y + Height / 2;
}

/// <summary>
/// Five facial landmarks: left eye, right eye, nose, left mouth, right mouth.
/// </summary>
public readonly record struct FacialLandmarks(
    /// <summary>
    /// Left eye coordinates.
    /// </summary>
    PointF LeftEye,

    /// <summary>
    /// Right eye coordinates.
    /// </summary>
    PointF RightEye,

    /// <summary>
    /// Nose coordinates.
    /// </summary>
    PointF Nose,

    /// <summary>
    /// Left mouth corner coordinates.
    /// </summary>
    PointF LeftMouth,

    /// <summary>
    /// Right mouth corner coordinates.
    /// </summary>
    PointF RightMouth);

/// <summary>
/// Represents a 2D point with float coordinates.
/// </summary>
public readonly record struct PointF(float X, float Y);

/// <summary>
/// Interface for face detection implementations.
/// </summary>
public interface IFaceDetector
{
    /// <summary>
    /// Detects faces in the provided image.
    /// </summary>
    /// <param name="imagePath">Path to the image file.</param>
    /// <returns>Array of detected faces with bounding boxes and landmarks.</returns>
    Task<FaceDetectionResult[]> DetectAsync(string imagePath);

    /// <summary>
    /// Detects faces in the provided image data.
    /// </summary>
    /// <param name="imageData">Raw image bytes (RGB format).</param>
    /// <param name="width">Image width.</param>
    /// <param name="height">Image height.</param>
    /// <returns>Array of detected faces with bounding boxes and landmarks.</returns>
    Task<FaceDetectionResult[]> DetectAsync(byte[] imageData, int width, int height);
}