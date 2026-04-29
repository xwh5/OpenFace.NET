using FluentAssertions;
using OpenFace.NET.Liveness;

namespace OpenFace.NET.Tests.Liveness;

public class RgbLivenessDetectorTests
{
    [Fact]
    public void Constructor_WithNonExistentModelPath_ShouldThrowFileNotFoundException()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".onnx");

        // Act
        Action act = () => new RgbLivenessDetector(nonExistentPath);

        // Assert
        act.Should().Throw<FileNotFoundException>();
    }
}

public class ActionLivenessDetectorTests
{
    [Fact]
    public void Constructor_WithNullFaceDetector_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new ActionLivenessDetector(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void RequestAction_ShouldReturnValidLivenessAction()
    {
        // Arrange
        var mockDetector = new Moq.Mock<OpenFace.NET.Detection.IFaceDetector>();
        var detector = new ActionLivenessDetector(mockDetector.Object);

        // Act
        var action = detector.RequestAction();

        // Assert
        Enum.GetValues<LivenessAction>().Should().Contain(action);
    }

    [Fact]
    public void Reset_ShouldClearState()
    {
        // Arrange
        var mockDetector = new Moq.Mock<OpenFace.NET.Detection.IFaceDetector>();
        var detector = new ActionLivenessDetector(mockDetector.Object);
        detector.RequestAction();

        // Act
        detector.Reset();

        // Assert - should not throw
        var action = detector.RequestAction();
        action.Should().BeOneOf(Enum.GetValues<LivenessAction>());
    }
}

public class LivenessResultTests
{
    [Fact]
    public void LivenessResult_ShouldStoreAllProperties()
    {
        // Arrange
        var isLive = true;
        var confidence = 0.95f;
        var details = new LivenessDetails(0.8f, 0.9f, 0.85f);

        // Act
        var result = new LivenessResult(isLive, confidence, details);

        // Assert
        result.IsLive.Should().BeTrue();
        result.Confidence.Should().Be(0.95f);
        result.Details.Should().NotBeNull();
        result.Details!.Value.Brightness.Should().Be(0.8f);
    }

    [Fact]
    public void LivenessResult_WithNullDetails_ShouldWork()
    {
        // Act
        var result = new LivenessResult(true, 0.95f, null);

        // Assert
        result.IsLive.Should().BeTrue();
        result.Details.Should().BeNull();
    }
}

public class LivenessActionTests
{
    [Fact]
    public void LivenessAction_ShouldHaveExpectedValues()
    {
        // Assert
        Enum.GetNames<LivenessAction>().Should().Contain("Blink");
        Enum.GetNames<LivenessAction>().Should().Contain("Nod");
        Enum.GetNames<LivenessAction>().Should().Contain("TurnHead");
        Enum.GetNames<LivenessAction>().Should().Contain("Smile");
    }
}