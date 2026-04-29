using OpenFace.NET.Detection;
using Microsoft.Extensions.Logging;

namespace OpenFace.NET.Liveness;

/// <summary>
/// Action-based liveness detector implementation.
/// Uses sequential image analysis to verify user performs requested actions.
/// </summary>
public sealed class ActionLivenessDetector : IActionLivenessDetector
{
    private readonly IFaceDetector _faceDetector;
    private readonly ILogger<ActionLivenessDetector>? _logger;
    private readonly Random _random = new();

    private LivenessAction? _currentAction;

    /// <summary>
    /// Initializes a new instance of the ActionLivenessDetector.
    /// </summary>
    /// <param name="faceDetector">Face detector for landmark tracking.</param>
    /// <param name="logger">Optional logger for diagnostic messages.</param>
    public ActionLivenessDetector(IFaceDetector faceDetector, ILogger<ActionLivenessDetector>? logger = null)
    {
        _faceDetector = faceDetector ?? throw new ArgumentNullException(nameof(faceDetector));
        _logger = logger;
    }

    /// <inheritdoc/>
    public LivenessAction RequestAction()
    {
        var actions = Enum.GetValues<LivenessAction>();
        _currentAction = actions[_random.Next(actions.Length)];
        return _currentAction.Value;
    }

    /// <inheritdoc/>
    public async Task<ActionLivenessResult> VerifyActionAsync(
        string previousImage,
        string currentImage,
        LivenessAction expectedAction)
    {
        ArgumentNullException.ThrowIfNull(previousImage);
        ArgumentNullException.ThrowIfNull(currentImage);

        if (!File.Exists(previousImage))
            throw new FileNotFoundException($"Previous image not found: {previousImage}", previousImage);
        if (!File.Exists(currentImage))
            throw new FileNotFoundException($"Current image not found: {currentImage}", currentImage);

        var previousFaces = await _faceDetector.DetectAsync(previousImage);
        var currentFaces = await _faceDetector.DetectAsync(currentImage);

        if (previousFaces.Length == 0 || currentFaces.Length == 0)
        {
            return new ActionLivenessResult(false, expectedAction, 0f, 0f);
        }

        // Use the face with highest confidence
        var prevFace = previousFaces.OrderByDescending(f => f.Confidence).First();
        var currFace = currentFaces.OrderByDescending(f => f.Confidence).First();

        return expectedAction switch
        {
            LivenessAction.Blink => VerifyBlink(prevFace.Landmarks, currFace.Landmarks, expectedAction),
            LivenessAction.Nod => VerifyNod(prevFace.Landmarks, currFace.Landmarks, expectedAction),
            LivenessAction.TurnHead => VerifyTurnHead(prevFace.Landmarks, currFace.Landmarks, expectedAction),
            LivenessAction.Smile => VerifySmile(prevFace.Landmarks, currFace.Landmarks, expectedAction),
            _ => new ActionLivenessResult(false, expectedAction, 0f, 0f)
        };
    }

    /// <inheritdoc/>
    public void Reset()
    {
        _currentAction = null;
    }

    private ActionLivenessResult VerifyBlink(FacialLandmarks prev, FacialLandmarks curr, LivenessAction action)
    {
        // Eye aspect ratio: (|p2-p6| + |p3-p5|) / (2 * |p1-p4|)
        var prevBlink = EyeAspectRatio(prev.LeftEye, prev.RightEye, prev.LeftMouth);
        var currBlink = EyeAspectRatio(curr.LeftEye, curr.RightEye, curr.LeftMouth);

        var diff = Math.Abs(currBlink - prevBlink);
        var progress = Math.Clamp(diff / 0.2f, 0f, 1f);
        var performed = diff > 0.15f && progress > 0.6f;

        return new ActionLivenessResult(performed, action, progress, progress);
    }

    private ActionLivenessResult VerifyNod(FacialLandmarks prev, FacialLandmarks curr, LivenessAction action)
    {
        var noseYDiff = curr.Nose.Y - prev.Nose.Y;
        var progress = Math.Clamp(Math.Abs(noseYDiff) / 30f, 0f, 1f);
        var performed = Math.Abs(noseYDiff) > 20f && progress > 0.5f;

        return new ActionLivenessResult(performed, action, progress, progress);
    }

    private ActionLivenessResult VerifyTurnHead(FacialLandmarks prev, FacialLandmarks curr, LivenessAction action)
    {
        // Use eye positions to detect head rotation
        var prevEyeCenterX = (prev.LeftEye.X + prev.RightEye.X) / 2;
        var currEyeCenterX = (curr.LeftEye.X + curr.RightEye.X) / 2;
        var eyeXDiff = currEyeCenterX - prevEyeCenterX;

        var progress = Math.Clamp(Math.Abs(eyeXDiff) / 50f, 0f, 1f);
        var performed = Math.Abs(eyeXDiff) > 35f && progress > 0.5f;

        return new ActionLivenessResult(performed, action, progress, progress);
    }

    private ActionLivenessResult VerifySmile(FacialLandmarks prev, FacialLandmarks curr, LivenessAction action)
    {
        // Mouth aspect ratio: width / height
        var prevMouthWidth = curr.RightMouth.X - curr.LeftMouth.X;
        var currMouthWidth = curr.RightMouth.X - curr.LeftMouth.X;
        var mouthWidthDiff = currMouthWidth - prevMouthWidth;

        var progress = Math.Clamp(mouthWidthDiff / 15f, 0f, 1f);
        var performed = mouthWidthDiff > 10f && progress > 0.6f;

        return new ActionLivenessResult(performed, action, progress, progress);
    }

    private static float EyeAspectRatio(PointF leftEye, PointF rightEye, PointF mouth)
    {
        // Simplified: use eye distance relative to face size as proxy
        var eyeDist = Math.Abs(rightEye.X - leftEye.X);
        var faceWidth = Math.Abs(mouth.X - leftEye.X) * 2;
        return faceWidth > 0 ? eyeDist / faceWidth : 0;
    }
}