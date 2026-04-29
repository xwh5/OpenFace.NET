using FluentAssertions;
using OpenFace.NET.Models;

namespace OpenFace.NET.Tests.Models;

public class ModelManagerTests : IDisposable
{
    private readonly string _modelsDir;
    private readonly ModelManager _modelManager;

    public ModelManagerTests()
    {
        _modelsDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _modelManager = new ModelManager(_modelsDir);
    }

    public void Dispose()
    {
        _modelManager.Dispose();
        if (Directory.Exists(_modelsDir))
        {
            Directory.Delete(_modelsDir, true);
        }
    }

    [Fact]
    public void GetModelPath_ShouldReturnCorrectPath()
    {
        // Act
        var path = _modelManager.GetModelPath("retinaface");

        // Assert
        path.Should().EndWith("retinaface.onnx");
        path.Should().StartWith(_modelsDir);
    }

    [Fact]
    public void IsModelAvailable_WithNonExistentModel_ShouldReturnFalse()
    {
        // Act
        var available = _modelManager.IsModelAvailable("nonexistent");

        // Assert
        available.Should().BeFalse();
    }

    [Fact]
    public void IsModelAvailable_WithExistingModel_ShouldReturnTrue()
    {
        // Arrange
        var modelPath = _modelManager.GetModelPath("testmodel");
        File.WriteAllBytes(modelPath, new byte[] { 0x00 });

        // Act
        var available = _modelManager.IsModelAvailable("testmodel");

        // Assert
        available.Should().BeTrue();
    }

    [Fact]
    public void DeleteModel_WithExistingModel_ShouldDeleteFile()
    {
        // Arrange
        var modelPath = _modelManager.GetModelPath("todelete");
        File.WriteAllBytes(modelPath, new byte[] { 0x00 });

        // Act
        _modelManager.DeleteModel("todelete");

        // Assert
        File.Exists(modelPath).Should().BeFalse();
    }

    [Fact]
    public void DeleteModel_WithNonExistentModel_ShouldNotThrow()
    {
        // Act
        Action act = () => _modelManager.DeleteModel("nonexistent");

        // Assert
        act.Should().NotThrow();
    }
}

public class DefaultModelsTests
{
    [Fact]
    public void RetinaFace_ShouldHaveValidProperties()
    {
        // Assert
        DefaultModels.RetinaFace.Id.Should().Be("retinaface");
        DefaultModels.RetinaFace.Name.Should().Be("RetinaFace");
        DefaultModels.RetinaFace.Type.Should().Be(ModelType.Detection);
        DefaultModels.RetinaFace.DownloadUrl.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void ArcFace_ShouldHaveValidProperties()
    {
        // Assert
        DefaultModels.ArcFace.Id.Should().Be("arcface_mobilenet");
        DefaultModels.ArcFace.Name.Should().Be("ArcFace (MobileNet)");
        DefaultModels.ArcFace.Type.Should().Be(ModelType.Recognition);
        DefaultModels.ArcFace.DownloadUrl.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void RgbLiveness_ShouldHaveValidProperties()
    {
        // Assert
        DefaultModels.RgbLiveness.Id.Should().Be("rgb_liveness");
        DefaultModels.RgbLiveness.Name.Should().Be("RGB Liveness");
        DefaultModels.RgbLiveness.Type.Should().Be(ModelType.Liveness);
        DefaultModels.RgbLiveness.DownloadUrl.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void GetDefaultModels_ShouldReturnAllThreeModels()
    {
        // Act
        var models = ModelManager.GetDefaultModels();

        // Assert
        models.Should().HaveCount(3);
        models.Should().Contain(m => m.Type == ModelType.Detection);
        models.Should().Contain(m => m.Type == ModelType.Recognition);
        models.Should().Contain(m => m.Type == ModelType.Liveness);
    }
}