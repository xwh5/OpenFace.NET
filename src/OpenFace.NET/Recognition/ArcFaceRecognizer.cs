using Microsoft.Extensions.Logging;

namespace OpenFace.NET.Recognition;

/// <summary>
/// ArcFace recognizer implementation using MobileNet-based ONNX model.
/// Produces 512-dimensional embedding vectors for face comparison.
/// </summary>
public sealed class ArcFaceRecognizer : IFaceRecognizer
{
    private readonly Inference.OnnxInferenceEngine _engine;
    private readonly ILogger<ArcFaceRecognizer>? _logger;

    // Model constants
    private const int InputSize = 112;
    private const int EmbeddingDim = 512;

    /// <inheritdoc/>
    public int EmbeddingDimension => EmbeddingDim;

    /// <summary>
    /// Initializes a new instance of the ArcFaceRecognizer.
    /// </summary>
    /// <param name="modelPath">Path to the ArcFace ONNX model file.</param>
    /// <param name="logger">Optional logger for diagnostic messages.</param>
    /// <exception cref="FileNotFoundException">Thrown when model file does not exist.</exception>
    public ArcFaceRecognizer(string modelPath, ILogger<ArcFaceRecognizer>? logger = null)
    {
        _engine = new Inference.OnnxInferenceEngine(modelPath);
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<float[]> ExtractAsync(string faceImagePath)
    {
        ArgumentNullException.ThrowIfNull(faceImagePath);

        if (!File.Exists(faceImagePath))
        {
            throw new FileNotFoundException($"Face image not found: {faceImagePath}", faceImagePath);
        }

        var imageData = await LoadFaceImageAsync(faceImagePath);
        return await ExtractAsync(imageData.Data, imageData.Width, imageData.Height);
    }

    /// <inheritdoc/>
    public async Task<float[]> ExtractAsync(byte[] faceData, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(faceData);

        var input = PreprocessFace(faceData, width, height);
        var output = await _engine.RunAsync(input, "input", "output");

        // L2 normalize the embedding
        return L2Normalize(output);
    }

    /// <inheritdoc/>
    public double Compare(float[] embedding1, float[] embedding2)
    {
        ArgumentNullException.ThrowIfNull(embedding1);
        ArgumentNullException.ThrowIfNull(embedding2);

        if (embedding1.Length != embedding2.Length)
        {
            throw new ArgumentException("Embedding vectors must have the same dimension.");
        }

        // Cosine similarity since embeddings are L2 normalized
        var dotProduct = 0.0;
        for (var i = 0; i < embedding1.Length; i++)
        {
            dotProduct += embedding1[i] * embedding2[i];
        }

        // Clamp to [-1, 1] to handle floating point errors
        return Math.Clamp(dotProduct, -1.0, 1.0);
    }

    private static byte[] PreprocessFace(byte[] faceData, int width, int height)
    {
        // Resize and normalize face image to model input size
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

                // Normalize to [-1, 1] (ImageNet style)
                resized[dstIdx] = (faceData[srcIdx] / 255.0f - 0.5f) * 2;     // R
                resized[dstIdx + 1] = (faceData[srcIdx + 1] / 255.0f - 0.5f) * 2; // G
                resized[dstIdx + 2] = (faceData[srcIdx + 2] / 255.0f - 0.5f) * 2; // B
            }
        }

        // Convert float to byte for ONNX input
        var inputBytes = new byte[resized.Length];
        for (var i = 0; i < resized.Length; i++)
        {
            inputBytes[i] = (byte)((resized[i] + 1) * 127.5);
        }

        return inputBytes;
    }

    private static float[] L2Normalize(float[] vector)
    {
        var norm = 0.0f;
        for (var i = 0; i < vector.Length; i++)
        {
            norm += vector[i] * vector[i];
        }
        norm = MathF.Sqrt(norm);

        if (norm < 1e-6f)
        {
            return vector;
        }

        var normalized = new float[vector.Length];
        for (var i = 0; i < vector.Length; i++)
        {
            normalized[i] = vector[i] / norm;
        }

        return normalized;
    }

    private static async Task<(byte[] Data, int Width, int Height)> LoadFaceImageAsync(string path)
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