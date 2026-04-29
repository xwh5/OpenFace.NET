# OpenFace.NET

A lightweight, cross-platform face recognition kernel library for .NET, supporting detection, recognition, and liveness verification.

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![.NET 8.0](https://img.shields.io/badge/.NET-8.0-blue.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)

## Features

- **Face Detection**: RetinaFace-based detection with 5-point facial landmarks
- **Face Recognition**: ArcFace MobileNet for 512-dimensional embedding extraction
- **Liveness Detection**: RGB passive liveness + action-based liveness (blink, nod, turn head, smile)
- **Attendance Storage**: Built-in SQLite storage with extensible interface
- **Model Management**: Bundled default models with download support
- **Cross-Platform**: Windows, Linux, macOS support via .NET 8

## Architecture

```
OpenFace.NET/
├── src/
│   ├── OpenFace.NET/           # Core kernel library
│   ├── OpenFace.NET.WPF/      # WPF desktop demo
│   └── OpenFace.NET.Api/      # Web API demo
├── tests/
│   └── OpenFace.NET.Tests/    # Unit tests
└── docs/                      # Design documents
```

## Quick Start

### Installation

```bash
dotnet add package OpenFace.NET
```

### WPF Desktop Application

```csharp
using OpenFace.NET.Detection;
using OpenFace.NET.Recognition;
using OpenFace.NET.Models;

// Initialize detectors
var modelDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models");
var modelManager = new ModelManager(modelDir);

// Download default models
await modelManager.EnsureDefaultModelsAsync();

// Create detectors
var detector = new RetinaFaceDetector(modelManager.GetModelPath("retinaface"));
var recognizer = new ArcFaceRecognizer(modelManager.GetModelPath("arcface_mobilenet"));

// Detect faces
var faces = await detector.DetectAsync("photo.jpg");

// Extract embedding
var embedding = await recognizer.ExtractAsync("face_crop.jpg");
```

### Web API

```csharp
// Program.cs
builder.Services.AddSingleton<IFaceDetector>(sp => {
    var modelManager = sp.GetRequiredService<ModelManager>();
    return new RetinaFaceDetector(modelManager.GetModelPath("retinaface"));
});
builder.Services.AddSingleton<IFaceRecognizer>(sp => {
    var modelManager = sp.GetRequiredService<ModelManager>();
    return new ArcFaceRecognizer(modelManager.GetModelPath("arcface_mobilenet"));
});
```

## API Endpoints

| Endpoint | Method | Description |
|----------|--------|-------------|
| `/api/face/detect` | POST | Detect faces in uploaded image |
| `/api/face/recognize` | POST | Recognize face against registered persons |
| `/api/face/register` | POST | Register a new person with face image |
| `/api/face/liveness` | POST | Verify liveness of a face |
| `/api/face/attendance` | GET | Query attendance records |

## Model Management

### Default Models

| Model | ID | Description |
|-------|-----|-------------|
| RetinaFace | `retinaface` | Face detection with landmarks |
| ArcFace | `arcface_mobilenet` | Face recognition embedding |
| RGB Liveness | `rgb_liveness` | Passive liveness detection |

### Download Models Programmatically

```csharp
var modelManager = new ModelManager("./models");
await modelManager.EnsureDefaultModelsAsync();
```

## Configuration

### Required NuGet Packages

- `Microsoft.ML.OnnxRuntime` (1.24.4)
- `SixLabors.ImageSharp` (3.x)
- `Microsoft.Data.Sqlite` (8.x)

### System Requirements

- .NET 8.0 SDK or later
- ONNX Runtime supports Windows, Linux, macOS

## Development

### Build

```bash
dotnet build OpenFace.NET.sln
```

### Test

```bash
dotnet test
```

### Run WPF Demo

```bash
dotnet run --project src/OpenFace.NET.WPF
```

### Run API Demo

```bash
dotnet run --project src/OpenFace.NET.Api
```

## Technical Details

### Face Detection Result

```csharp
public readonly record struct FaceDetectionResult(
    FaceRect Rect,                              // Bounding box
    FacialLandmarks Landmarks,                  // 5-point landmarks
    float Confidence);                          // Detection confidence

public readonly record struct FaceRect(float X, float Y, float Width, float Height);
public readonly record struct FacialLandmarks(
    PointF LeftEye, PointF RightEye, PointF Nose,
    PointF LeftMouth, PointF RightMouth);
```

### Face Recognition

- Output: 512-dimensional float embedding vector
- Comparison: Cosine similarity
- Threshold: Default 0.7 for matching

### Liveness Detection

- **RGB Liveness**: Single-image analysis for spoofing detection
- **Action Liveness**: Sequential analysis for blink/nod/turn/smile verification

## Contributing

Contributions are welcome! Please see [CONTRIBUTING.md](CONTRIBUTING.md) for guidelines.

## License

This project is licensed under the MIT License - see [LICENSE](LICENSE) for details.

## Acknowledgments

- [InsightFace](https://github.com/deepinsight/insightface) - Pre-trained models
- [ONNX Runtime](https://github.com/microsoft/onnxruntime) - Inference engine
- [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp) - Image processing