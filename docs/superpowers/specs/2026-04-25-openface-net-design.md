# OpenFace.NET 设计文档

> **日期:** 2026-04-25
> **状态:** 已确认

## 目标

开源轻量级人脸识别内核包，支持检测+识别+活体，可用于门禁/闸机/考勤场景。

## 技术栈

| 组件 | 版本 |
|------|------|
| 核心框架 | .NET 8 LTS |
| ONNX Runtime | 1.24.4 |
| NuGet 包 | Microsoft.ML.OnnxRuntime |

## 架构

```
OpenFace.NET/
├── src/
│   ├── OpenFace.NET/                    # 核心内核 NuGet 包 (net8.0)
│   ├── OpenFace.NET.WPF/                # WPF Demo (net8.0-windows)
│   └── OpenFace.NET.Api/                # API Demo (net8.0)
├── models/                              # 默认模型包
│   ├── retinaface.onnx
│   ├── arcface_mobilenet.onnx
│   └── rgb_liveness.onnx
└── docs/
```

## 核心模块设计

### 1. 检测模块 (Detection)

```csharp
public interface IFaceDetector
{
    Task<FaceDetectionResult[]> DetectAsync(Image image);
}

public class RetinaFaceDetector : IFaceDetector
{
    // 使用 ONNX Runtime 推理
    // 返回人脸框 + 关键点
}
```

### 2. 识别模块 (Recognition)

```csharp
public interface IFaceRecognizer
{
    Task<float[]> ExtractAsync(Bitmap face);
    Task<double> CompareAsync(float[] embedding1, float[] embedding2);
}

public class ArcFaceRecognizer : IFaceRecognizer
{
    // ArcFace MobileNet ONNX 模型
    // 输出 512 维 embedding
}
```

### 3. 活体检测模块 (Liveness)

```csharp
public interface ILivenessDetector
{
    Task<LivenessResult> VerifyAsync(Image image);
}

// RGB 静默活体
public class RgbLivenessDetector : ILivenessDetector { }

// 动作活体（眨眼/点头/摇头）
public class ActionLivenessDetector : ILivenessDetector { }
```

### 4. 存储模块 (Storage)

```csharp
public interface IAttendanceStore
{
    Task<IEnumerable<AttendanceRecord>> QueryAsync(DateTime date, string personName = null);
    Task SaveAsync(AttendanceRecord record);
    Task<string> RegisterPersonAsync(string name, float[] embedding);
}

public class SqliteAttendanceStore : IAttendanceStore
{
    // 内置 SQLite
    // 预留扩展接口
}
```

### 5. 模型管理 (ModelManager)

```csharp
public class ModelManager
{
    // 内置默认模型（打包进 NuGet）
    // 模型下载（可选，额外模型）
    Task<string> DownloadModelAsync(string modelId);
}
```

## 版本规划

| 组件 | 版本 |
|------|------|
| OpenFace.NET | 1.0.0 |
| OpenFace.NET.WPF | 1.0.0 |
| OpenFace.NET.Api | 1.0.0 |
| ONNX Runtime | 1.24.4 |
| .NET | 8.0 LTS |

## 使用方式

### WPF 场景
```csharp
var detector = new RetinaFaceDetector();
var recognizer = new ArcFaceRecognizer();
var liveness = new RgbLivenessDetector();
var store = new SqliteAttendanceStore();
```

### API 场景
```csharp
services.AddOpenFace();
// Use IFaceDetector, IFaceRecognizer, ILivenessDetector via DI
```

## 待实现功能

- [ ] ONNX Runtime 封装层
- [ ] RetinaFace 检测模型推理
- [ ] ArcFace 识别模型推理
- [ ] RGB 活体检测
- [ ] 动作活体检测
- [ ] SQLite 存储实现
- [ ] 模型管理（内置+下载）
- [ ] WPF Demo
- [ ] API Demo
- [ ] NuGet 包发布