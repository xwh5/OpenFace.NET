using FluentAssertions;
using OpenFace.NET.Detection;

namespace OpenFace.NET.Tests.Detection;

public class RetinaFaceDetectorTests
{
    [Fact]
    public void Constructor_WithNonExistentModelPath_ShouldThrowFileNotFoundException()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".onnx");

        // Act
        Action act = () => new RetinaFaceDetector(nonExistentPath);

        // Assert
        act.Should().Throw<FileNotFoundException>();
    }
}

public class FaceDetectionResultTests
{
    [Fact]
    public void FaceRect_CenterX_ShouldCalculateCorrectly()
    {
        // Arrange
        var rect = new FaceRect(10, 20, 100, 80);

        // Assert
        rect.CenterX.Should().Be(60); // 10 + 100/2
    }

    [Fact]
    public void FaceRect_CenterY_ShouldCalculateCorrectly()
    {
        // Arrange
        var rect = new FaceRect(10, 20, 100, 80);

        // Assert
        rect.CenterY.Should().Be(60); // 20 + 80/2
    }

    [Fact]
    public void FaceDetectionResult_ShouldStoreAllProperties()
    {
        // Arrange
        var rect = new FaceRect(10, 20, 100, 80);
        var landmarks = new FacialLandmarks(
            new PointF(1, 2), new PointF(3, 4), new PointF(5, 6),
            new PointF(7, 8), new PointF(9, 10)
        );
        var confidence = 0.95f;

        // Act
        var result = new FaceDetectionResult(rect, landmarks, confidence);

        // Assert
        result.Rect.Should().Be(rect);
        result.Landmarks.Should().Be(landmarks);
        result.Confidence.Should().Be(confidence);
    }

    [Fact]
    public void PointF_ShouldStoreCoordinates()
    {
        // Arrange & Act
        var point = new PointF(100.5f, 200.75f);

        // Assert
        point.X.Should().Be(100.5f);
        point.Y.Should().Be(200.75f);
    }
}