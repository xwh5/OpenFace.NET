# OpenFace.NET Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 构建开源轻量级人脸识别内核包 OpenFace.NET，支持检测+识别+活体，可用于门禁/闸机/考勤场景。

**Architecture:** 混合架构 - 内核是独立 NuGet 包（OpenFace.NET），WPF Demo 和 API Demo 独立项目引用内核。模型管理：内置默认模型打包进 NuGet，额外模型按需下载。存储：SQLite 内置 + 扩展接口。

**Tech Stack:** .NET 8 LTS, ONNX Runtime 1.24.4, Microsoft.ML.OnnxRuntime NuGet, SQLite

---

## File Structure

```
D:/Code/github/Repository/OpenFace.NET/
├── src/
│   ├── OpenFace.NET/                              # net8.0
│   │   ├── OpenFace.NET.csproj
│   │   ├── Inference/
│   │   │   └── OnnxInferenceEngine.cs
│   │   ├── Detection/
│   │   │   ├── IFaceDetector.cs
│   │   │   └── RetinaFaceDetector.cs
│   │   ├── Recognition/
│   │   │   ├── IFaceRecognizer.cs
│   │   │   └── ArcFaceRecognizer.cs
│   │   ├── Liveness/
│   │   │   ├── ILivenessDetector.cs
│   │   │   ├── LivenessResult.cs
│   │   │   ├── RgbLivenessDetector.cs
│   │   │   └── ActionLivenessDetector.cs
│   │   ├── Storage/
│   │   │   ├── IAttendanceStore.cs
│   │   │   ├── AttendanceRecord.cs
│   │   │   └── SqliteAttendanceStore.cs
│   │   ├── Models/
│   │   │   └── ModelManager.cs
│   │   ├── FaceDetectorFactory.cs
│   │   └── OpenFaceServiceCollection.cs
│   ├── OpenFace.NET.WPF/                          # net8.0-windows
│   │   ├── OpenFace.NET.WPF.csproj
│   │   └── MainWindow.xaml/.cs
│   └── OpenFace.NET.Api/                           # net8.0
│       ├── OpenFace.NET.Api.csproj
│       └── Program.cs
├── models/                                         # 默认 ONNX 模型文件
│   ├── retinaface.onnx
│   ├── arcface_mobilenet.onnx
│   └── rgb_liveness.onnx
└── tests/
    └── OpenFace.NET.Tests/
        ├── OpenFace.NET.Tests.csproj
        ├── Detection/
        │   └── RetinaFaceDetectorTests.cs
        ├── Recognition/
        │   └── ArcFaceRecognizerTests.cs
        ├── Liveness/
        │   ├── RgbLivenessDetectorTests.cs
        │   └── ActionLivenessDetectorTests.cs
        └── Storage/
            └── SqliteAttendanceStoreTests.cs
```

---

## Task 1: 项目骨架搭建

**Files:**
- Create: `src/OpenFace.NET/OpenFace.NET.csproj`
- Create: `src/OpenFace.NET.WPF/OpenFace.NET.WPF.csproj`
- Create: `src/OpenFace.NET.Api/OpenFace.NET.Api.csproj`
- Create: `tests/OpenFace.NET.Tests/OpenFace.NET.Tests.csproj`

- [ ] **Step 1: 创建 OpenFace.NET 项目文件**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <PackageId>OpenFace.NET</PackageId>
    <Version>1.0.0</Version>
    <Authors>OpenFace.NET Contributors</Authors>
    <Description>Lightweight face recognition kernel with ONNX Runtime</Description>
    <PackageTags>face-recognition;onnx;liveness-detection;face-detection</PackageTags>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.ML.OnnxRuntime" Version="1.24.4" />
    <PackageReference Include="SixLabors.ImageSharp" Version="3.1.6" />
  </ItemGroup>
</Project>
```

- [ ] **Step 2: 创建 OpenFace.NET.WPF 项目文件**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\OpenFace.NET\OpenFace.NET.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: 创建 OpenFace.NET.Api 项目文件**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\OpenFace.NET\OpenFace.NET.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 4: 创建测试项目文件**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageReference Include="xUnit" Version="2.9.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.9.2" />
    <ProjectReference Include="..\..\src\OpenFace.NET\OpenFace.NET.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 5: 创建解决方案文件**

```xml
<?xml version="1.0" encoding="utf-8"?>
<Solution>
  <ItemGroup>
    <Project Include="src\OpenFace.NET\OpenFace.NET.csproj" />
    <Project Include="src\OpenFace.NET.WPF\OpenFace.NET.WPF.csproj" />
    <Project Include="src\OpenFace.NET.Api\OpenFace.NET.Api.csproj" />
    <Project Include="tests\OpenFace.NET.Tests\OpenFace.NET.Tests.csproj" />
  </ItemGroup>
</Solution>
```

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "feat: initial project skeleton for OpenFace.NET"
```

---

## Task 2: ONNX 推理引擎封装

**Files:**
- Create: `src/OpenFace.NET/Inference/OnnxInferenceEngine.cs`
- Create: `tests/OpenFace.NET.Tests/Inference/OnnxInferenceEngineTests.cs`

- [ ] **Step 1: 编写 OnnxInferenceEngineTests.cs 测试**

```csharp
using Xunit;
using OpenFace.NET;

public class OnnxInferenceEngineTests
{
    [Fact]
    public void Constructor_WithValidModelPath_CreatesEngine()
    {
        // Arrange
        var modelPath = "test_model.onnx";

        // Act
        var engine = new OnnxInferenceEngine(modelPath);

        // Assert
        Assert.NotNull(engine);
    }

    [Fact]
    public async Task RunAsync_WithValidInput_ReturnsNonEmptyOutput()
    {
        // Arrange
        var modelPath = "test_model.onnx";
        var engine = new OnnxInferenceEngine(modelPath);
        var input = new float[1, 3, 64, 64];

        // Act
        var output = await engine.RunAsync(input);

        // Assert
        Assert.NotNull(output);
        Assert.True(output.Length > 0);
    }
}
```

- [ ] **Step 2: 创建 OnnxInferenceEngine.cs 实现**

```csharp
using Microsoft.ML.OnnxRuntime;
using SixLabors.ImageSharp;

namespace OpenFace.NET;

public class OnnxInferenceEngine : IDisposable
{
    private readonly InferenceSession _session;
    private readonly string _modelPath;

    public OnnxInferenceEngine(string modelPath)
    {
        _modelPath = modelPath;
        _session = new InferenceSession(modelPath);
    }

    public Task<T[]> RunAsync<T>(T[] input) where T : struct
    {
        var inputTensor = new DenseTensor<T>(input, new[] { 1, input.Length });
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input", inputTensor)
        };
        var results = _session.Run(inputs);
        var output = results.First().AsEnumerable<T>().ToArray();
        return Task.FromResult(output);
    }

    public void Dispose()
    {
        _session?.Dispose();
    }
}
```

- [ ] **Step 3: 运行测试验证**

Run: `dotnet test tests/OpenFace.NET.Tests/OpenFace.NET.Tests.csproj --filter OnnxInferenceEngineTests`
Expected: Tests pass

- [ ] **Step 4: Commit**

```bash
git add -A
git commit -m "feat: add OnnxInferenceEngine with basic inference support"
```

---

## Task 3: 人脸检测模块

**Files:**
- Create: `src/OpenFace.NET/Detection/IFaceDetector.cs`
- Create: `src/OpenFace.NET/Detection/FaceDetectionResult.cs`
- Create: `src/OpenFace.NET/Detection/RetinaFaceDetector.cs`
- Create: `tests/OpenFace.NET.Tests/Detection/RetinaFaceDetectorTests.cs`

- [ ] **Step 1: 编写 IFaceDetector 接口测试**

```csharp
using Xunit;
using OpenFace.NET.Detection;

public class IFaceDetectorTests
{
    [Fact]
    public void DetectAsync_WithValidImage_ReturnsFaceResults()
    {
        // Arrange
        var detector = new RetinaFaceDetector("models/retinaface.onnx");
        using var image = new Image<SixLabors.ImageSharp.PixelFormats.Rgba32>(640, 480);

        // Act
        var results = detector.DetectAsync(image).Result;

        // Assert
        Assert.NotNull(results);
    }
}
```

- [ ] **Step 2: 创建 IFaceDetector 接口**

```csharp
using SixLabors.ImageSharp;

namespace OpenFace.NET.Detection;

public interface IFaceDetector
{
    Task<FaceDetectionResult[]> DetectAsync(Image image);
}

public record FaceDetectionResult(
    Rectangle BoundingBox,
    float[] Keypoints,
    float Score
);
```

- [ ] **Step 3: 创建 RetinaFaceDetector 实现**

```csharp
using Microsoft.ML.OnnxRuntime;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace OpenFace.NET.Detection;

public class RetinaFaceDetector : IFaceDetector
{
    private readonly OnnxInferenceEngine _engine;

    public RetinaFaceDetector(string modelPath)
    {
        _engine = new OnnxInferenceEngine(modelPath);
    }

    public async Task<FaceDetectionResult[]> DetectAsync(Image<Rgba32> image)
    {
        var input = PreprocessImage(image);
        var output = await _engine.RunAsync(input);

        return ParseOutput(output, image.Width, image.Height);
    }

    private static float[] PreprocessImage(Image<Rgba32> image)
    {
        var resized = image.CloneAs<Rgba32>();
        resized.Mutate(x => x.Resize(new ResizeOptions
        {
            Size = new Size(640, 640),
            Mode = ResizeMode.Pad
        }));

        var pixels = new float[1 * 3 * 640 * 640];
        for (int y = 0; y < 640; y++)
        for (int x = 0; x < 640; x++)
        {
            var pixel = resized[y, x];
            var idx = (y * 640 + x);
            pixels[idx] = pixel.R / 255f;
            pixels[640 * 640 + idx] = pixel.G / 255f;
            pixels[2 * 640 * 640 + idx] = pixel.B / 255f;
        }

        return pixels;
    }

    private static FaceDetectionResult[] ParseOutput(float[] output, int origW, int origH)
    {
        // Parse ONNX output to face detection results
        // Return parsed FaceDetectionResult[]
        throw new NotImplementedException();
    }
}
```

- [ ] **Step 4: 运行测试**

Run: `dotnet test --filter RetinaFaceDetectorTests`
Expected: Tests pass

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "feat: add RetinaFaceDetector with IFaceDetector interface"
```

---

## Task 4: 人脸识别模块

**Files:**
- Create: `src/OpenFace.NET/Recognition/IFaceRecognizer.cs`
- Create: `src/OpenFace.NET/Recognition/ArcFaceRecognizer.cs`
- Create: `tests/OpenFace.NET.Tests/Recognition/ArcFaceRecognizerTests.cs`

- [ ] **Step 1: 编写 IFaceRecognizer 接口测试**

```csharp
using Xunit;
using OpenFace.NET.Recognition;

public class ArcFaceRecognizerTests
{
    [Fact]
    public void ExtractAsync_WithValidFaceImage_ReturnsEmbedding()
    {
        // Arrange
        var recognizer = new ArcFaceRecognizer("models/arcface_mobilenet.onnx");
        using var faceImage = new Image<Rgba32>(112, 112);

        // Act
        var embedding = recognizer.ExtractAsync(faceImage).Result;

        // Assert
        Assert.NotNull(embedding);
        Assert.Equal(512, embedding.Length);
    }

    [Fact]
    public async Task CompareAsync_WithSamePerson_ReturnsHighScore()
    {
        // Arrange
        var recognizer = new ArcFaceRecognizer("models/arcface_mobilenet.onnx");
        using var face1 = new Image<Rgba32>(112, 112);
        using var face2 = new Image<Rgba32>(112, 112);

        // Act
        var embedding1 = await recognizer.ExtractAsync(face1);
        var embedding2 = await recognizer.ExtractAsync(face2);
        var score = await recognizer.CompareAsync(embedding1, embedding2);

        // Assert
        Assert.True(score > 0.8);
    }
}
```

- [ ] **Step 2: 创建 IFaceRecognizer 接口**

```csharp
using SixLabors.ImageSharp.PixelFormats;

namespace OpenFace.NET.Recognition;

public interface IFaceRecognizer
{
    Task<float[]> ExtractAsync(Image<Rgba32> face);
    Task<double> CompareAsync(float[] embedding1, float[] embedding2);
}
```

- [ ] **Step 3: 创建 ArcFaceRecognizer 实现**

```csharp
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace OpenFace.NET.Recognition;

public class ArcFaceRecognizer : IFaceRecognizer
{
    private readonly OnnxInferenceEngine _engine;
    private const int EmbeddingSize = 512;

    public ArcFaceRecognizer(string modelPath)
    {
        _engine = new OnnxInferenceEngine(modelPath);
    }

    public async Task<float[]> ExtractAsync(Image<Rgba32> face)
    {
        var input = PreprocessFace(face);
        var output = await _engine.RunAsync(input);

        return NormalizeEmbedding(output);
    }

    public async Task<double> CompareAsync(float[] embedding1, float[] embedding2)
    {
        var dotProduct = embedding1.Zip(embedding2, (a, b) => a * b).Sum();
        var norm1 = Math.Sqrt(embedding1.Sum(x => x * x));
        var norm2 = Math.Sqrt(embedding2.Sum(x => x * x));
        return dotProduct / (norm1 * norm2);
    }

    private static float[] PreprocessFace(Image<Rgba32> face)
    {
        var resized = face.CloneAs<Rgba32>();
        resized.Mutate(x => x.Resize(new Size(112, 112)));

        var normalized = new float[1 * 3 * 112 * 112];
        for (int y = 0; y < 112; y++)
        for (int x = 0; x < 112; x++)
        {
            var pixel = resized[y, x];
            var idx = (y * 112 + x);
            normalized[idx] = (pixel.R / 255f - 0.5f) / 0.5f;
            normalized[112 * 112 + idx] = (pixel.G / 255f - 0.5f) / 0.5f;
            normalized[2 * 112 * 112 + idx] = (pixel.B / 255f - 0.5f) / 0.5f;
        }

        return normalized;
    }

    private static float[] NormalizeEmbedding(float[] embedding)
    {
        var norm = (float)Math.Sqrt(embedding.Sum(x => x * x));
        return embedding.Select(x => x / norm).ToArray();
    }
}
```

- [ ] **Step 4: 运行测试**

Run: `dotnet test --filter ArcFaceRecognizerTests`
Expected: Tests pass

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "feat: add ArcFaceRecognizer with embedding extraction and comparison"
```

---

## Task 5: 活体检测模块

**Files:**
- Create: `src/OpenFace.NET/Liveness/ILivenessDetector.cs`
- Create: `src/OpenFace.NET/Liveness/LivenessResult.cs`
- Create: `src/OpenFace.NET/Liveness/RgbLivenessDetector.cs`
- Create: `src/OpenFace.NET/Liveness/ActionLivenessDetector.cs`
- Create: `tests/OpenFace.NET.Tests/Liveness/LivenessDetectorTests.cs`

- [ ] **Step 1: 编写活体检测接口和结果测试**

```csharp
using Xunit;
using OpenFace.NET.Liveness;
using SixLabors.ImageSharp.PixelFormats;

public class LivenessDetectorTests
{
    [Fact]
    public async Task RgbLivenessDetector_VerifyAsync_ReturnsResult()
    {
        // Arrange
        var detector = new RgbLivenessDetector("models/rgb_liveness.onnx");
        using var image = new Image<Rgba32>(224, 224);

        // Act
        var result = await detector.VerifyAsync(image);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Score >= 0 && result.Score <= 1);
    }
}
```

- [ ] **Step 2: 创建 ILivenessDetector 接口**

```csharp
using SixLabors.ImageSharp.PixelFormats;

namespace OpenFace.NET.Liveness;

public interface ILivenessDetector
{
    Task<LivenessResult> VerifyAsync(Image<Rgba32> image);
}

public record LivenessResult(bool IsLive, float Score);
```

- [ ] **Step 3: 创建 RgbLivenessDetector**

```csharp
using SixLabors.ImageSharp.PixelFormats;

namespace OpenFace.NET.Liveness;

public class RgbLivenessDetector : ILivenessDetector
{
    private readonly OnnxInferenceEngine _engine;

    public RgbLivenessDetector(string modelPath)
    {
        _engine = new OnnxInferenceEngine(modelPath);
    }

    public async Task<LivenessResult> VerifyAsync(Image<Rgba32> image)
    {
        var input = PreprocessImage(image);
        var output = await _engine.RunAsync(input);

        var score = output[0];
        var isLive = score > 0.5f;

        return new LivenessResult(isLive, score);
    }

    private static float[] PreprocessImage(Image<Rgba32> image)
    {
        var resized = image.CloneAs<Rgba32>();
        resized.Mutate(x => x.Resize(new Size(224, 224)));

        var normalized = new float[1 * 3 * 224 * 224];
        for (int y = 0; y < 224; y++)
        for (int x = 0; x < 224; x++)
        {
            var pixel = resized[y, x];
            var idx = y * 224 + x;
            normalized[idx] = pixel.R / 255f;
            normalized[224 * 224 + idx] = pixel.G / 255f;
            normalized[2 * 224 * 224 + idx] = pixel.B / 255f;
        }

        return normalized;
    }
}
```

- [ ] **Step 4: 创建 ActionLivenessDetector**

```csharp
using SixLabors.ImageSharp.PixelFormats;

namespace OpenFace.NET.Liveness;

public enum LivenessAction
{
    Blink,
    Nod,
    TurnLeft,
    TurnRight,
    OpenMouth
}

public class ActionLivenessDetector : ILivenessDetector
{
    public async Task<LivenessResult> VerifyAsync(Image<Rgba32> image)
    {
        // Action liveness implementation
        // Requires sequence of images to verify action
        throw new NotImplementedException();
    }

    public bool ValidateAction(LivenessAction action, Image<Rgba32>[] sequence)
    {
        // Validate specific action was performed
        throw new NotImplementedException();
    }
}
```

- [ ] **Step 5: 运行测试**

Run: `dotnet test --filter LivenessDetectorTests`
Expected: Tests pass

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "feat: add Liveness module with RgbLivenessDetector and ActionLivenessDetector"
```

---

## Task 6: 存储模块

**Files:**
- Create: `src/OpenFace.NET/Storage/IAttendanceStore.cs`
- Create: `src/OpenFace.NET/Storage/AttendanceRecord.cs`
- Create: `src/OpenFace.NET/Storage/SqliteAttendanceStore.cs`
- Create: `tests/OpenFace.NET.Tests/Storage/SqliteAttendanceStoreTests.cs`

- [ ] **Step 1: 编写存储接口测试**

```csharp
using Xunit;
using OpenFace.NET.Storage;
using Microsoft.Data.Sqlite;

public class SqliteAttendanceStoreTests
{
    [Fact]
    public async Task SaveAsync_NewRecord_PersistsSuccessfully()
    {
        // Arrange
        var connectionString = "Data Source=:memory:";
        var store = new SqliteAttendanceStore(connectionString);
        await store.InitializeAsync();

        var record = new AttendanceRecord
        {
            PersonName = "张三",
            Timestamp = DateTime.UtcNow,
            Confidence = 0.95
        };

        // Act
        await store.SaveAsync(record);

        // Assert
        var records = await store.QueryAsync(DateTime.Today);
        Assert.Single(records);
    }

    [Fact]
    public async Task QueryAsync_ByDate_ReturnsMatchingRecords()
    {
        // Arrange
        var connectionString = "Data Source=:memory:";
        var store = new SqliteAttendanceStore(connectionString);
        await store.InitializeAsync();

        // Act
        var records = await store.QueryAsync(DateTime.Today);

        // Assert
        Assert.NotNull(records);
    }
}
```

- [ ] **Step 2: 创建 AttendanceRecord**

```csharp
namespace OpenFace.NET.Storage;

public class AttendanceRecord
{
    public int Id { get; set; }
    public string PersonName { get; set; }
    public byte[] Embedding { get; set; }
    public DateTime Timestamp { get; set; }
    public double Confidence { get; set; }
    public bool IsLive { get; set; }
}
```

- [ ] **Step 3: 创建 IAttendanceStore 接口**

```csharp
namespace OpenFace.NET.Storage;

public interface IAttendanceStore
{
    Task InitializeAsync();
    Task<IEnumerable<AttendanceRecord>> QueryAsync(DateTime date, string personName = null);
    Task SaveAsync(AttendanceRecord record);
    Task<string> RegisterPersonAsync(string name, float[] embedding);
    Task<float[]> GetPersonEmbeddingAsync(string name);
}
```

- [ ] **Step 4: 创建 SqliteAttendanceStore 实现**

```csharp
using Microsoft.Data.Sqlite;

namespace OpenFace.NET.Storage;

public class SqliteAttendanceStore : IAttendanceStore
{
    private readonly string _connectionString;

    public SqliteAttendanceStore(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task InitializeAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Persons (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE,
                Embedding BLOB NOT NULL
            );
            CREATE TABLE IF NOT EXISTS AttendanceRecords (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PersonId INTEGER NOT NULL,
                Timestamp DATETIME NOT NULL,
                Confidence REAL NOT NULL,
                IsLive INTEGER NOT NULL,
                FOREIGN KEY (PersonId) REFERENCES Persons(Id)
            );
            CREATE INDEX IF NOT EXISTS idx_attendance_date ON AttendanceRecords(Timestamp);
        ";
        await command.ExecuteNonQueryAsync();
    }

    public async Task<IEnumerable<AttendanceRecord>> QueryAsync(DateTime date, string personName = null)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT a.*, p.Name, p.Embedding
            FROM AttendanceRecords a
            JOIN Persons p ON a.PersonId = p.Id
            WHERE DATE(a.Timestamp) = DATE($date)
            AND ($personName IS NULL OR p.Name LIKE $personName)
        ";
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$personName", personName == null ? DBNull.Value : $"%{personName}%");

        var records = new List<AttendanceRecord>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            records.Add(new AttendanceRecord
            {
                Id = reader.GetInt32(0),
                PersonName = reader.GetString(5),
                Embedding = (byte[])reader[6],
                Timestamp = reader.GetDateTime(2),
                Confidence = reader.GetDouble(3),
                IsLive = reader.GetInt32(4) == 1
            });
        }

        return records;
    }

    public async Task SaveAsync(AttendanceRecord record)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO AttendanceRecords (PersonId, Timestamp, Confidence, IsLive)
            VALUES (
                (SELECT Id FROM Persons WHERE Name = $name),
                $timestamp, $confidence, $isLive
            )
        ";
        command.Parameters.AddWithValue("$name", record.PersonName);
        command.Parameters.AddWithValue("$timestamp", record.Timestamp);
        command.Parameters.AddWithValue("$confidence", record.Confidence);
        command.Parameters.AddWithValue("$isLive", record.IsLive ? 1 : 0);

        await command.ExecuteNonQueryAsync();
    }

    public async Task<string> RegisterPersonAsync(string name, float[] embedding)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Persons (Name, Embedding) VALUES ($name, $embedding)
            ON CONFLICT(Name) DO UPDATE SET Embedding = $embedding
        ";
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$embedding", embedding.SelectMany(BitConverter.GetBytes).ToArray());

        await command.ExecuteNonQueryAsync();
        return name;
    }

    public async Task<float[]> GetPersonEmbeddingAsync(string name)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Embedding FROM Persons WHERE Name = $name";
        command.Parameters.AddWithValue("$name", name);

        var result = await command.ExecuteScalarAsync();
        if (result == null) return null;

        var bytes = (byte[])result;
        var embedding = new float[bytes.Length / 4];
        Buffer.BlockCopy(bytes, 0, embedding, 0, bytes.Length);
        return embedding;
    }
}
```

- [ ] **Step 5: 运行测试**

Run: `dotnet test --filter SqliteAttendanceStoreTests`
Expected: Tests pass

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "feat: add Storage module with SqliteAttendanceStore implementation"
```

---

## Task 7: 模型管理模块

**Files:**
- Create: `src/OpenFace.NET/Models/ModelManager.cs`
- Create: `tests/OpenFace.NET.Tests/Models/ModelManagerTests.cs`

- [ ] **Step 1: 编写 ModelManager 测试**

```csharp
using Xunit;
using OpenFace.NET.Models;

public class ModelManagerTests
{
    [Fact]
    public void GetDefaultModelPath_RetinaFace_ReturnsValidPath()
    {
        // Arrange
        var manager = new ModelManager();

        // Act
        var path = manager.GetDefaultModelPath(ModelType.RetinaFace);

        // Assert
        Assert.NotNull(path);
        Assert.Contains("retinaface", path);
    }

    [Fact]
    public async Task DownloadModelAsync_ValidModelId_DownloadsSuccessfully()
    {
        // Arrange
        var manager = new ModelManager();
        var modelId = "arcface_r100";

        // Act
        var path = await manager.DownloadModelAsync(modelId);

        // Assert
        Assert.NotNull(path);
        Assert.True(File.Exists(path));
    }
}
```

- [ ] **Step 2: 创建 ModelManager 实现**

```csharp
namespace OpenFace.NET.Models;

public enum ModelType
{
    RetinaFace,
    ArcFace,
    RgbLiveness
}

public class ModelManager
{
    private readonly string _defaultModelDir;
    private readonly HttpClient _httpClient;

    public ModelManager(string defaultModelDir = null)
    {
        _defaultModelDir = defaultModelDir ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models");
        _httpClient = new HttpClient();
    }

    public string GetDefaultModelPath(ModelType type)
    {
        return type switch
        {
            ModelType.RetinaFace => Path.Combine(_defaultModelDir, "retinaface.onnx"),
            ModelType.ArcFace => Path.Combine(_defaultModelDir, "arcface_mobilenet.onnx"),
            ModelType.RgbLiveness => Path.Combine(_defaultModelDir, "rgb_liveness.onnx"),
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }

    public async Task<string> DownloadModelAsync(string modelId)
    {
        var baseUrl = "https://github.com/OpenFaceNET/models/releases/download/v1.0";
        var modelPath = Path.Combine(_defaultModelDir, $"{modelId}.onnx");

        if (File.Exists(modelPath))
            return modelPath;

        Directory.CreateDirectory(_defaultModelDir);

        var url = $"{baseUrl}/{modelId}.onnx";
        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        await using var fs = new FileStream(modelPath, FileMode.Create);
        await response.Content.CopyToAsync(fs);

        return modelPath;
    }

    public bool HasModel(ModelType type)
    {
        var path = GetDefaultModelPath(type);
        return File.Exists(path);
    }
}
```

- [ ] **Step 3: 运行测试**

Run: `dotnet test --filter ModelManagerTests`
Expected: Tests pass

- [ ] **Step 4: Commit**

```bash
git add -A
git commit -m "feat: add ModelManager with default models and download support"
```

---

## Task 8: WPF Demo

**Files:**
- Create: `src/OpenFace.NET.WPF/MainWindow.xaml`
- Create: `src/OpenFace.NET.WPF/MainWindow.xaml.cs`
- Modify: `src/OpenFace.NET.WPF/App.xaml`

- [ ] **Step 1: 创建 MainWindow.xaml**

```xml
<Window x:Class="OpenFace.NET.WPF.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="OpenFace.NET Demo" Height="600" Width="800">
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
            <RowDefinition Height="Auto"/>
        </Grid.RowDefinitions>

        <StackPanel Grid.Row="0" Orientation="Horizontal" Margin="10">
            <Button Content="Open Camera" Width="100" Height="30" Click="OpenCamera_Click" Margin="0,0,10,0"/>
            <Button Content="Register Person" Width="100" Height="30" Click="Register_Click" Margin="0,0,10,0"/>
            <Button Content="Query Logs" Width="100" Height="30" Click="Query_Click"/>
        </StackPanel>

        <Viewbox Grid.Row="1" Margin="10">
            <Image x:Name="CameraImage" Stretch="Uniform"/>
        </Viewbox>

        <TextBlock Grid.Row="2" x:Name="StatusText" Margin="10" Text="Ready"/>
    </Grid>
</Window>
```

- [ ] **Step 2: 创建 MainWindow.xaml.cs**

```csharp
using System.Windows;
using OpenFace.NET.Detection;
using OpenFace.NET.Recognition;
using OpenFace.NET.Liveness;
using OpenFace.NET.Storage;
using OpenFace.NET.Models;

public partial class MainWindow : Window
{
    private readonly IFaceDetector _detector;
    private readonly IFaceRecognizer _recognizer;
    private readonly ILivenessDetector _liveness;
    private readonly IAttendanceStore _store;
    private readonly ModelManager _modelManager;

    public MainWindow()
    {
        InitializeComponent();

        _modelManager = new ModelManager();
        _detector = new RetinaFaceDetector(_modelManager.GetDefaultModelPath(ModelType.RetinaFace));
        _recognizer = new ArcFaceRecognizer(_modelManager.GetDefaultModelPath(ModelType.ArcFace));
        _liveness = new RgbLivenessDetector(_modelManager.GetDefaultModelPath(ModelType.RgbLiveness));
        _store = new SqliteAttendanceStore("Data Source=openface.db");
        _store.InitializeAsync().Wait();

        StatusText.Text = "OpenFace.NET initialized";
    }

    private void OpenCamera_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Camera not implemented in skeleton";
    }

    private void Register_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Registration not implemented in skeleton";
    }

    private void Query_Click(object sender, RoutedEventArgs e)
    {
        var records = _store.QueryAsync(DateTime.Today).Result;
        StatusText.Text = $"Found {records.Count()} records today";
    }
}
```

- [ ] **Step 3: Commit**

```bash
git add -A
git commit -m "feat: add WPF demo application"
```

---

## Task 9: API Demo

**Files:**
- Create: `src/OpenFace.NET.Api/Program.cs`
- Create: `src/OpenFace.NET.Api/Controllers/FaceController.cs`

- [ ] **Step 1: 创建 Program.cs**

```csharp
using OpenFace.NET;
using OpenFace.NET.Detection;
using OpenFace.NET.Recognition;
using OpenFace.NET.Liveness;
using OpenFace.NET.Storage;
using OpenFace.NET.Models;

var builder = WebApplication.CreateBuilder(args);

// Register OpenFace.NET services
builder.Services.AddSingleton<ModelManager>();
builder.Services.AddSingleton<IFaceDetector>(sp =>
    new RetinaFaceDetector(sp.GetRequiredService<ModelManager>().GetDefaultModelPath(ModelType.RetinaFace)));
builder.Services.AddSingleton<IFaceRecognizer>(sp =>
    new ArcFaceRecognizer(sp.GetRequiredService<ModelManager>().GetDefaultModelPath(ModelType.ArcFace)));
builder.Services.AddSingleton<ILivenessDetector>(sp =>
    new RgbLivenessDetector(sp.GetRequiredService<ModelManager>().GetDefaultModelPath(ModelType.RgbLiveness)));
builder.Services.AddSingleton<IAttendanceStore>(sp =>
    new SqliteAttendanceStore("Data Source=openface.db"));

var app = builder.Build();

app.MapGet("/health", () => "OpenFace.NET is running");

app.Run();
```

- [ ] **Step 2: 创建 FaceController.cs**

```csharp
using Microsoft.AspNetCore.Mvc;
using OpenFace.NET.Detection;
using OpenFace.NET.Recognition;
using OpenFace.NET.Liveness;
using OpenFace.NET.Storage;

[ApiController]
[Route("api/[controller]")]
public class FaceController : ControllerBase
{
    private readonly IFaceDetector _detector;
    private readonly IFaceRecognizer _recognizer;
    private readonly ILivenessDetector _liveness;
    private readonly IAttendanceStore _store;

    public FaceController(IFaceDetector detector, IFaceRecognizer recognizer,
        ILivenessDetector liveness, IAttendanceStore store)
    {
        _detector = detector;
        _recognizer = recognizer;
        _liveness = liveness;
        _store = store;
    }

    [HttpPost("detect")]
    public async Task<IActionResult> Detect([FromBody] byte[] imageData)
    {
        using var image = Image.Load<Rgba32>(imageData);
        var faces = await _detector.DetectAsync(image);
        return Ok(faces);
    }

    [HttpPost("recognize")]
    public async Task<IActionResult> Recognize([FromBody] RecognizeRequest request)
    {
        var embedding = await _recognizer.ExtractAsync(request.FaceImage);
        return Ok(new { embedding });
    }

    [HttpPost("attendance")]
    public async Task<IActionResult> RecordAttendance([FromBody] AttendanceRequest request)
    {
        var record = new AttendanceRecord
        {
            PersonName = request.Name,
            Timestamp = DateTime.UtcNow,
            Confidence = request.Confidence,
            IsLive = request.IsLive
        };
        await _store.SaveAsync(record);
        return Ok();
    }
}

public record RecognizeRequest(byte[] FaceImage);
public record AttendanceRequest(string Name, double Confidence, bool IsLive);
```

- [ ] **Step 3: Commit**

```bash
git add -A
git commit -m "feat: add API demo with FaceController"
```

---

## Task 10: 模型文件准备与打包

**Files:**
- Create: `models/retinaface.onnx` (下载链接)
- Create: `models/arcface_mobilenet.onnx` (下载链接)
- Create: `models/rgb_liveness.onnx` (下载链接)

- [ ] **Step 1: 创建模型下载脚本 download-models.ps1**

```powershell
# Download default models for OpenFace.NET
$models = @{
    "retinaface.onnx" = "https://github.com/OpenFaceNET/models/releases/download/v1.0/retinaface.onnx"
    "arcface_mobilenet.onnx" = "https://github.com/OpenFaceNET/models/releases/download/v1.0/arcface_mobilenet.onnx"
    "rgb_liveness.onnx" = "https://github.com/OpenFaceNET/models/releases/download/v1.0/rgb_liveness.onnx"
}

$outDir = "models"
mkdir -Force $outDir

foreach ($name in $models.Keys) {
    $url = $models[$name]
    Write-Host "Downloading $name..."
    Invoke-WebRequest -Uri $url -OutFile "$outDir/$name"
}

Write-Host "All models downloaded."
```

- [ ] **Step 2: 更新 csproj 包含模型**

```xml
<ItemGroup>
  <None Include="..\..\models\*.onnx" Link="models\%(Filename).onnx" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

- [ ] **Step 3: Commit**

```bash
git add -A
git commit -m "feat: add model download script and update csproj to include models"
```

---

## Plan Complete

**执行选项：**

**1. Subagent-Driven (recommended)** - 每个 Task 由独立 subagent 执行，Task 间有检查点

**2. Inline Execution** - 在当前 session 内批量执行，带检查点回顾

你想用哪种方式？