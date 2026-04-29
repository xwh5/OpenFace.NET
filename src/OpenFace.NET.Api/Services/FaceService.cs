using OpenFace.NET.Detection;
using OpenFace.NET.Recognition;
using OpenFace.NET.Liveness;
using OpenFace.NET.Storage;

namespace OpenFace.NET.Api.Services;

public interface IFaceService
{
    Task<FaceDetectionResult[]> DetectFacesAsync(string imagePath);
    Task<float[]> ExtractEmbeddingAsync(string imagePath);
    Task<LivenessResult> VerifyLivenessAsync(string imagePath);
    Task<PersonRecord?> RecognizeAsync(string imagePath, float threshold = 0.7f);
    Task<string> RegisterPersonAsync(string name, string imagePath, string? metadata = null);
    Task<IEnumerable<AttendanceRecord>> GetAttendanceAsync(DateTime date, string? personName = null);
}

public sealed class FaceService : IFaceService
{
    private readonly IFaceDetector _faceDetector;
    private readonly IFaceRecognizer _faceRecognizer;
    private readonly IRgbLivenessDetector _livenessDetector;
    private readonly IAttendanceStore _attendanceStore;

    public FaceService(
        IFaceDetector faceDetector,
        IFaceRecognizer faceRecognizer,
        IRgbLivenessDetector livenessDetector,
        IAttendanceStore attendanceStore)
    {
        _faceDetector = faceDetector ?? throw new ArgumentNullException(nameof(faceDetector));
        _faceRecognizer = faceRecognizer ?? throw new ArgumentNullException(nameof(faceRecognizer));
        _livenessDetector = livenessDetector ?? throw new ArgumentNullException(nameof(livenessDetector));
        _attendanceStore = attendanceStore ?? throw new ArgumentNullException(nameof(attendanceStore));
    }

    public async Task<FaceDetectionResult[]> DetectFacesAsync(string imagePath)
    {
        return await _faceDetector.DetectAsync(imagePath);
    }

    public async Task<float[]> ExtractEmbeddingAsync(string imagePath)
    {
        return await _faceRecognizer.ExtractAsync(imagePath);
    }

    public async Task<LivenessResult> VerifyLivenessAsync(string imagePath)
    {
        return await _livenessDetector.VerifyAsync(imagePath);
    }

    public async Task<PersonRecord?> RecognizeAsync(string imagePath, float threshold = 0.7f)
    {
        var embedding = await _faceRecognizer.ExtractAsync(imagePath);
        return await _attendanceStore.FindPersonAsync(embedding, threshold);
    }

    public async Task<string> RegisterPersonAsync(string name, string imagePath, string? metadata = null)
    {
        var embedding = await _faceRecognizer.ExtractAsync(imagePath);
        return await _attendanceStore.RegisterPersonAsync(name, embedding, metadata);
    }

    public async Task<IEnumerable<AttendanceRecord>> GetAttendanceAsync(DateTime date, string? personName = null)
    {
        return await _attendanceStore.QueryAsync(date, personName);
    }
}