using Microsoft.Extensions.Logging;

namespace OpenFace.NET.Detection;

/// <summary>
/// RetinaFace detector implementation using ONNX Runtime.
/// Provides face detection with bounding boxes and 5-point facial landmarks.
/// </summary>
public sealed class RetinaFaceDetector : IFaceDetector
{
    private readonly Inference.OnnxInferenceEngine _engine;
    private readonly ILogger<RetinaFaceDetector>? _logger;

    // Model constants
    private const int InputWidth = 640;
    private const int InputHeight = 640;
    private const int NumLandmarks = 10; // 5 points * 2 coordinates

    /// <summary>
    /// Initializes a new instance of the RetinaFaceDetector.
    /// </summary>
    /// <param name="modelPath">Path to the RetinaFace ONNX model file.</param>
    /// <param name="logger">Optional logger for diagnostic messages.</param>
    /// <exception cref="FileNotFoundException">Thrown when model file does not exist.</exception>
    public RetinaFaceDetector(string modelPath, ILogger<RetinaFaceDetector>? logger = null)
    {
        _engine = new Inference.OnnxInferenceEngine(modelPath);
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<FaceDetectionResult[]> DetectAsync(string imagePath)
    {
        ArgumentNullException.ThrowIfNull(imagePath);

        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException($"Image file not found: {imagePath}", imagePath);
        }

        var imageData = await LoadImageAsync(imagePath);
        return await DetectAsync(imageData.Data, imageData.Width, imageData.Height);
    }

    /// <inheritdoc/>
    public async Task<FaceDetectionResult[]> DetectAsync(byte[] imageData, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(imageData);

        var input = PreprocessImage(imageData, width, height);
        var output = await _engine.RunAsync(input, "input", "output");

        return ParseOutput(output, width, height);
    }

    private static byte[] PreprocessImage(byte[] imageData, int width, int height)
    {
        // Convert RGB to BGR and resize to model input size
        var resized = new byte[InputWidth * InputHeight * 3];
        var factorX = (float)width / InputWidth;
        var factorY = (float)height / InputHeight;

        for (var y = 0; y < InputHeight; y++)
        {
            for (var x = 0; x < InputWidth; x++)
            {
                var srcX = (int)(x * factorX);
                var srcY = (int)(y * factorY);
                srcX = Math.Min(srcX, width - 1);
                srcY = Math.Min(srcY, height - 1);

                var srcIdx = (srcY * width + srcX) * 3;
                var dstIdx = (y * InputWidth + x) * 3;

                // RGB to BGR
                resized[dstIdx] = imageData[srcIdx + 2];     // B
                resized[dstIdx + 1] = imageData[srcIdx + 1]; // G
                resized[dstIdx + 2] = imageData[srcIdx];     // R
            }
        }

        // Normalize to [0, 1]
        var normalized = new float[InputWidth * InputHeight * 3];
        for (var i = 0; i < resized.Length; i++)
        {
            normalized[i] = resized[i] / 255.0f;
        }

        // Convert to bytes for ONNX input (quantization would be better but keeping simple)
        var inputBytes = new byte[normalized.Length];
        for (var i = 0; i < normalized.Length; i++)
        {
            inputBytes[i] = (byte)(normalized[i] * 255);
        }

        return inputBytes;
    }

    private FaceDetectionResult[] ParseOutput(float[] output, int origWidth, int origHeight)
    {
        // RetinaFace output format:
        // [face_count, face_data] where face_data = [x1, y1, x2, y2, score, landm1_x, landm1_y, ..., landm5_x, landm5_y]
        var faceCount = (int)output[0];
        var results = new List<FaceDetectionResult>(faceCount);

        var stride = 5 + NumLandmarks; // bbox(4) + score(1) + landmarks(10)

        for (var i = 0; i < faceCount; i++)
        {
            var offset = 1 + i * stride;
            var x1 = output[offset];
            var y1 = output[offset + 1];
            var x2 = output[offset + 2];
            var y2 = output[offset + 3];
            var score = output[offset + 4];

            // Scale coordinates back to original image size
            var scaleX = (float)origWidth / InputWidth;
            var scaleY = (float)origHeight / InputHeight;

            var rect = new FaceRect(
                x1 * scaleX,
                y1 * scaleY,
                (x2 - x1) * scaleX,
                (y2 - y1) * scaleY
            );

            var landmarks = new FacialLandmarks(
                new PointF(output[offset + 5] * scaleX, output[offset + 6] * scaleY),       // left eye
                new PointF(output[offset + 7] * scaleX, output[offset + 8] * scaleY),       // right eye
                new PointF(output[offset + 9] * scaleX, output[offset + 10] * scaleY),      // nose
                new PointF(output[offset + 11] * scaleX, output[offset + 12] * scaleY),     // left mouth
                new PointF(output[offset + 13] * scaleX, output[offset + 14] * scaleY)      // right mouth
            );

            results.Add(new FaceDetectionResult(rect, landmarks, score));
        }

        return results.ToArray();
    }

    private static async Task<(byte[] Data, int Width, int Height)> LoadImageAsync(string path)
    {
        // Use SixLabors.ImageSharp for image loading
        using var image = await SixLabors.ImageSharp.Image.LoadAsync<SixLabors.ImageSharp.PixelFormats.Rgb24>(path);

        var width = image.Width;
        var height = image.Height;
        var pixels = new byte[width * height * 3];

        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < width; x++)
                {
                    var idx = (y * width + x) * 3;
                    pixels[idx] = row[x].R;
                    pixels[idx + 1] = row[x].G;
                    pixels[idx + 2] = row[x].B;
                }
            }
        });

        return (pixels, width, height);
    }
}