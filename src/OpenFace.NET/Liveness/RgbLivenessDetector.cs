using Microsoft.Extensions.Logging;

namespace OpenFace.NET.Liveness;

/// <summary>
/// RGB liveness detector implementation using ONNX model.
/// Analyzes single face image to detect spoofing attacks (print, replay, mask).
/// </summary>
public sealed class RgbLivenessDetector : IRgbLivenessDetector
{
    private readonly Inference.OnnxInferenceEngine _engine;
    private readonly ILogger<RgbLivenessDetector>? _logger;

    private const int InputSize = 128;

    /// <summary>
    /// Initializes a new instance of the RgbLivenessDetector.
    /// </summary>
    /// <param name="modelPath">Path to the RGB liveness ONNX model file.</param>
    /// <param name="logger">Optional logger for diagnostic messages.</param>
    /// <exception cref="FileNotFoundException">Thrown when model file does not exist.</exception>
    public RgbLivenessDetector(string modelPath, ILogger<RgbLivenessDetector>? logger = null)
    {
        _engine = new Inference.OnnxInferenceEngine(modelPath);
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<LivenessResult> VerifyAsync(string imagePath)
    {
        ArgumentNullException.ThrowIfNull(imagePath);

        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException($"Image file not found: {imagePath}", imagePath);
        }

        var imageData = await LoadImageAsync(imagePath);
        return await VerifyAsync(imageData.Data, imageData.Width, imageData.Height);
    }

    /// <inheritdoc/>
    public async Task<LivenessResult> VerifyAsync(byte[] faceData, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(faceData);

        var input = PreprocessImage(faceData, width, height);
        var output = await _engine.RunAsync(input, "input", "output");

        // Output: [live_score, spoof_score]
        var liveScore = output[0];
        var isLive = liveScore > 0.5f;

        // Compute additional details for debugging
        var details = ComputeDetails(faceData, width, height);

        return new LivenessResult(isLive, Math.Clamp(liveScore, 0f, 1f), details);
    }

    private static byte[] PreprocessImage(byte[] imageData, int width, int height)
    {
        var resized = new float[InputSize * InputSize * 3];
        var factorX = (float)width / InputSize;
        var factorY = (float)height / InputSize;

        for (var y = 0; y < InputSize; y++)
        {
            for (var x = 0; x < InputSize; x++)
            {
                var srcX = (int)(x * factorX);
                var srcY = (int)(y * factorY);
                srcX = Math.Min(srcX, width - 1);
                srcY = Math.Min(srcY, height - 1);

                var srcIdx = (srcY * width + srcX) * 3;
                var dstIdx = (y * InputSize + x) * 3;

                // Normalize to [0, 1]
                resized[dstIdx] = imageData[srcIdx] / 255.0f;
                resized[dstIdx + 1] = imageData[srcIdx + 1] / 255.0f;
                resized[dstIdx + 2] = imageData[srcIdx + 2] / 255.0f;
            }
        }

        // Convert to bytes for ONNX input
        var inputBytes = new byte[resized.Length];
        for (var i = 0; i < resized.Length; i++)
        {
            inputBytes[i] = (byte)(resized[i] * 255);
        }

        return inputBytes;
    }

    private static LivenessDetails ComputeDetails(byte[] faceData, int width, int height)
    {
        // Compute brightness (average luminance)
        var brightnessSum = 0.0f;
        for (var i = 0; i < faceData.Length; i += 3)
        {
            brightnessSum += (faceData[i] * 0.299f + faceData[i + 1] * 0.587f + faceData[i + 2] * 0.114f);
        }
        var brightness = brightnessSum / (faceData.Length / 3) / 255.0f;

        // Compute simple sharpness using Laplacian variance
        var sharpness = ComputeSharpness(faceData, width, height);

        // Compute color consistency (standard deviation of RGB channels)
        var rMean = 0f; var gMean = 0f; var bMean = 0f;
        for (var i = 0; i < faceData.Length; i += 3)
        {
            rMean += faceData[i];
            gMean += faceData[i + 1];
            bMean += faceData[i + 2];
        }
        var pixelCount = faceData.Length / 3;
        rMean /= pixelCount; gMean /= pixelCount; bMean /= pixelCount;

        var rStd = 0f; var gStd = 0f; var bStd = 0f;
        for (var i = 0; i < faceData.Length; i += 3)
        {
            rStd += (faceData[i] - rMean) * (faceData[i] - rMean);
            gStd += (faceData[i + 1] - gMean) * (faceData[i + 1] - gMean);
            bStd += (faceData[i + 2] - bMean) * (faceData[i + 2] - bMean);
        }
        rStd = MathF.Sqrt(rStd / pixelCount);
        gStd = MathF.Sqrt(gStd / pixelCount);
        bStd = MathF.Sqrt(bStd / pixelCount);

        var colorConsistency = 1.0f - (rStd + gStd + bStd) / (3.0f * 255.0f);
        colorConsistency = Math.Clamp(colorConsistency, 0f, 1f);

        return new LivenessDetails(brightness, sharpness, colorConsistency);
    }

    private static float ComputeSharpness(byte[] data, int width, int height)
    {
        // Simple Laplacian-like edge detection
        var sum = 0.0;
        for (var y = 1; y < height - 1; y++)
        {
            for (var x = 1; x < width - 1; x++)
            {
                var idx = y * width + x;
                var center = data[idx * 3];
                var left = data[(idx - 1) * 3];
                var right = data[(idx + 1) * 3];
                var top = data[(idx - width) * 3];
                var bottom = data[(idx + width) * 3];

                var diff = Math.Abs(center - left) + Math.Abs(center - right) +
                           Math.Abs(center - top) + Math.Abs(center - bottom);
                sum += diff;
            }
        }

        var pixelCount = (width - 2) * (height - 2);
        var sharpness = (float)(sum / pixelCount / 255.0);
        return Math.Clamp(sharpness, 0f, 1f);
    }

    private static async Task<(byte[] Data, int Width, int Height)> LoadImageAsync(string path)
    {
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