using Microsoft.Extensions.Logging;

namespace OpenFace.NET.Models;

/// <summary>
/// Represents a downloadable model with metadata.
/// </summary>
public record ModelInfo(
    /// <summary>
    /// Unique identifier for the model.
    /// </summary>
    string Id,

    /// <summary>
    /// Display name of the model.
    /// </summary>
    string Name,

    /// <summary>
    /// Model type (detection, recognition, liveness).
    /// </summary>
    ModelType Type,

    /// <summary>
    /// URL to download the model file.
    /// </summary>
    string DownloadUrl,

    /// <summary>
    /// SHA256 hash of the model file for verification.
    /// </summary>
    string Sha256Hash,

    /// <summary>
    /// File size in bytes.
    /// </summary>
    long FileSizeBytes);

/// <summary>
/// Type of the model.
/// </summary>
public enum ModelType
{
    /// <summary>
    /// Face detection model.
    /// </summary>
    Detection,

    /// <summary>
    /// Face recognition model.
    /// </summary>
    Recognition,

    /// <summary>
    /// Liveness detection model.
    /// </summary>
    Liveness
}

/// <summary>
/// Default models bundled with the package.
/// </summary>
public static class DefaultModels
{
    /// <summary>
    /// RetinaFace detection model for face detection with landmarks.
    /// </summary>
    public static ModelInfo RetinaFace { get; } = new(
        "retinaface",
        "RetinaFace",
        ModelType.Detection,
        "https://github.com/onnx/models/raw/main/vision/body_analysis/retinaface/retinaface_r50_v1.onnx",
        "sha256_here",
        10_000_000
    );

    /// <summary>
    /// ArcFace recognition model for face embedding extraction.
    /// </summary>
    public static ModelInfo ArcFace { get; } = new(
        "arcface_mobilenet",
        "ArcFace (MobileNet)",
        ModelType.Recognition,
        "https://github.com/onnx/models/raw/main/vision/body_analysis/arcface/arcface_mobilenet.onnx",
        "sha256_here",
        8_000_000
    );

    /// <summary>
    /// RGB liveness detection model.
    /// </summary>
    public static ModelInfo RgbLiveness { get; } = new(
        "rgb_liveness",
        "RGB Liveness",
        ModelType.Liveness,
        "https://github.com/opencv/open_model_zoo/raw/master/demos/python_demos/liveness_detection/liveness.onnx",
        "sha256_here",
        5_000_000
    );
}

/// <summary>
/// Manages model files - both bundled and downloadable.
/// </summary>
public sealed class ModelManager : IDisposable
{
    private readonly string _modelsDirectory;
    private readonly ILogger<ModelManager>? _logger;
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the ModelManager.
    /// </summary>
    /// <param name="modelsDirectory">Directory to store model files.</param>
    /// <param name="logger">Optional logger for diagnostic messages.</param>
    public ModelManager(string modelsDirectory, ILogger<ModelManager>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(modelsDirectory);
        _modelsDirectory = modelsDirectory;
        _logger = logger;
        _httpClient = new HttpClient();

        if (!Directory.Exists(_modelsDirectory))
        {
            Directory.CreateDirectory(_modelsDirectory);
        }
    }

    /// <summary>
    /// Gets the full path to a model file.
    /// </summary>
    /// <param name="modelId">Model identifier.</param>
    /// <returns>Full path to the model file.</returns>
    public string GetModelPath(string modelId)
    {
        return Path.Combine(_modelsDirectory, $"{modelId}.onnx");
    }

    /// <summary>
    /// Checks if a model is available locally.
    /// </summary>
    /// <param name="modelId">Model identifier.</param>
    /// <returns>True if the model file exists.</returns>
    public bool IsModelAvailable(string modelId)
    {
        return File.Exists(GetModelPath(modelId));
    }

    /// <summary>
    /// Downloads a model from the specified URL.
    /// </summary>
    /// <param name="modelInfo">Model information including download URL.</param>
    /// <param name="progress">Optional progress callback (0.0 to 1.0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Path to the downloaded model file.</returns>
    public async Task<string> DownloadModelAsync(
        ModelInfo modelInfo,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var destinationPath = GetModelPath(modelInfo.Id);

        if (File.Exists(destinationPath))
        {
            _logger?.LogInformation("Model {ModelId} already exists at {Path}", modelInfo.Id, destinationPath);
            return destinationPath;
        }

        _logger?.LogInformation("Downloading model {ModelName} from {Url}", modelInfo.Name, modelInfo.DownloadUrl);

        var response = await _httpClient.GetAsync(modelInfo.DownloadUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength ?? modelInfo.FileSizeBytes;
        var downloadedBytes = 0L;

        using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);

        var buffer = new byte[8192];
        int bytesRead;

        while ((bytesRead = await contentStream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            downloadedBytes += bytesRead;
            progress?.Report((double)downloadedBytes / totalBytes);
        }

        _logger?.LogInformation("Model {ModelId} downloaded successfully to {Path}", modelInfo.Id, destinationPath);
        return destinationPath;
    }

    /// <summary>
    /// Gets all available default models.
    /// </summary>
    /// <returns>List of default model information.</returns>
    public static IReadOnlyList<ModelInfo> GetDefaultModels()
    {
        return new[] { DefaultModels.RetinaFace, DefaultModels.ArcFace, DefaultModels.RgbLiveness };
    }

    /// <summary>
    /// Ensures default models are available locally.
    /// </summary>
    /// <param name="progress">Optional progress callback.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task EnsureDefaultModelsAsync(
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var models = GetDefaultModels();
        var completed = 0;

        foreach (var model in models)
        {
            if (!IsModelAvailable(model.Id))
            {
                await DownloadModelAsync(model, null, cancellationToken);
            }
            completed++;
            progress?.Report((double)completed / models.Count);
        }
    }

    /// <summary>
    /// Deletes a downloaded model.
    /// </summary>
    /// <param name="modelId">Model identifier.</param>
    public void DeleteModel(string modelId)
    {
        var path = GetModelPath(modelId);
        if (File.Exists(path))
        {
            File.Delete(path);
            _logger?.LogInformation("Model {ModelId} deleted from {Path}", modelId, path);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _httpClient.Dispose();
    }
}