namespace OpenFace.NET.Inference;

/// <summary>
/// ONNX Runtime inference engine for model execution.
/// </summary>
public sealed class OnnxInferenceEngine : IDisposable
{
    private readonly Microsoft.ML.OnnxRuntime.InferenceSession _session;
    private readonly string _modelPath;

    /// <summary>
    /// Initializes a new instance of the OnnxInferenceEngine.
    /// </summary>
    /// <param name="modelPath">Path to the ONNX model file.</param>
    /// <exception cref="FileNotFoundException">Thrown when model file does not exist.</exception>
    public OnnxInferenceEngine(string modelPath)
    {
        if (!File.Exists(modelPath))
        {
            throw new FileNotFoundException($"ONNX model not found: {modelPath}", modelPath);
        }

        _modelPath = modelPath;
        var sessionOptions = new Microsoft.ML.OnnxRuntime.SessionOptions();
        sessionOptions.GraphOptimizationLevel = Microsoft.ML.OnnxRuntime.GraphOptimizationLevel.ORT_ENABLE_ALL;
        _session = new Microsoft.ML.OnnxRuntime.InferenceSession(modelPath, sessionOptions);
    }

    /// <summary>
    /// Runs inference on the input tensor (byte input).
    /// </summary>
    /// <param name="input">Input tensor data as bytes.</param>
    /// <param name="inputName">Name of the input node.</param>
    /// <param name="outputName">Name of the output node.</param>
    /// <returns>Output tensor data as floats.</returns>
    public Task<float[]> RunAsync(byte[] input, string inputName = "input", string outputName = "output")
    {
        var inputTensor = new Microsoft.ML.OnnxRuntime.Tensors.DenseTensor<byte>(input, new[] { 1, input.Length });
        var inputs = new[]
        {
            Microsoft.ML.OnnxRuntime.NamedOnnxValue.CreateFromTensor(inputName, inputTensor)
        };

        using var results = _session.Run(inputs);
        var output = results.FirstOrDefault()?.AsEnumerable<float>().ToArray() ?? Array.Empty<float>();
        return Task.FromResult(output);
    }

    /// <summary>
    /// Runs inference with multi-dimensional input (byte input).
    /// </summary>
    public Task<float[]> RunMultiDimAsync(byte[] input, int[] dimensions, string inputName = "input", string outputName = "output")
    {
        var inputTensor = new Microsoft.ML.OnnxRuntime.Tensors.DenseTensor<byte>(input, dimensions);
        var inputs = new[]
        {
            Microsoft.ML.OnnxRuntime.NamedOnnxValue.CreateFromTensor(inputName, inputTensor)
        };

        using var results = _session.Run(inputs);
        var output = results.FirstOrDefault()?.AsEnumerable<float>().ToArray() ?? Array.Empty<float>();
        return Task.FromResult(output);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _session?.Dispose();
    }
}