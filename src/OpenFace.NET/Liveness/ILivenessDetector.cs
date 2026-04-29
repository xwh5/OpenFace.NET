namespace OpenFace.NET.Liveness;

/// <summary>
/// Result of a liveness verification check.
/// </summary>
public readonly record struct LivenessResult(
    /// <summary>
    /// Whether the face is classified as live (real) or spoof (fake).
    /// </summary>
    bool IsLive,

    /// <summary>
    /// Confidence score of the classification (0.0 to 1.0).
    /// </summary>
    float Confidence,

    /// <summary>
    /// Detailed breakdown of checks if available.
    /// </summary>
    LivenessDetails? Details = null);

/// <summary>
/// Additional details from liveness analysis.
/// </summary>
public readonly record struct LivenessDetails(
    /// <summary>
    /// Brightness score (0.0 to 1.0).
    /// </summary>
    float Brightness,

    /// <summary>
    /// Sharpness score (0.0 to 1.0).
    /// </summary>
    float Sharpness,

    /// <summary>
    /// Color consistency score (0.0 to 1.0).
    /// </summary>
    float ColorConsistency);

/// <summary>
/// Action-based liveness check type.
/// </summary>
public enum LivenessAction
{
    /// <summary>
    /// Blink action - user is asked to blink.
    /// </summary>
    Blink,

    /// <summary>
    /// Nod action - user is asked to nod.
    /// </summary>
    Nod,

    /// <summary>
    /// Turn head action - user is asked to turn left or right.
    /// </summary>
    TurnHead,

    /// <summary>
    /// Smile action - user is asked to smile.
    /// </summary>
    Smile
}

/// <summary>
/// Result of an action-based liveness check.
/// </summary>
public readonly record struct ActionLivenessResult(
    /// <summary>
    /// Whether the action was performed correctly.
    /// </summary>
    bool ActionPerformed,

    /// <summary>
    /// The expected action that was requested.
    /// </summary>
    LivenessAction ExpectedAction,

    /// <summary>
    /// Progress towards completing the action (0.0 to 1.0).
    /// </summary>
    float Progress,

    /// <summary>
    /// Confidence score of the classification.
    /// </summary>
    float Confidence);

/// <summary>
/// Interface for RGB (passive) liveness detection.
/// Uses single image analysis to detect spoofing attacks.
/// </summary>
public interface IRgbLivenessDetector
{
    /// <summary>
    /// Verifies if the face in the image is live (real) or spoof (fake).
    /// </summary>
    /// <param name="imagePath">Path to the image file.</param>
    /// <returns>Liveness verification result.</returns>
    Task<LivenessResult> VerifyAsync(string imagePath);

    /// <summary>
    /// Verifies if the face in the image data is live (real) or spoof (fake).
    /// </summary>
    /// <param name="faceData">Raw face image bytes (RGB format).</param>
    /// <param name="width">Image width.</param>
    /// <param name="height">Image height.</param>
    /// <returns>Liveness verification result.</returns>
    Task<LivenessResult> VerifyAsync(byte[] faceData, int width, int height);
}

/// <summary>
/// Interface for action-based (active) liveness detection.
/// Requires user to perform specific actions (blink, nod, etc.).
/// </summary>
public interface IActionLivenessDetector
{
    /// <summary>
    /// Requests a specific action to be performed.
    /// </summary>
    /// <returns>The action the user should perform.</returns>
    LivenessAction RequestAction();

    /// <summary>
    /// Verifies if the user performed the requested action.
    /// </summary>
    /// <param name="previousImage">Image from previous frame.</param>
    /// <param name="currentImage">Current frame image.</param>
    /// <param name="expectedAction">The action that was requested.</param>
    /// <returns>Result of the action verification.</returns>
    Task<ActionLivenessResult> VerifyActionAsync(
        string previousImage,
        string currentImage,
        LivenessAction expectedAction);

    /// <summary>
    /// Resets the internal state for a new verification session.
    /// </summary>
    void Reset();
}