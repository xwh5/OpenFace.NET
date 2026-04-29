# Contributing to OpenFace.NET

Thank you for your interest in contributing to OpenFace.NET!

## Getting Started

1. Fork the repository
2. Clone your fork: `git clone https://github.com/YOUR_USERNAME/OpenFace.NET.git`
3. Create a feature branch: `git checkout -b feature/my-feature`

## Development Workflow

### Prerequisites

- .NET 8.0 SDK or later
- Visual Studio 2022 / VS Code with C# extension

### Building

```bash
# Build the solution
dotnet build OpenFace.NET.sln

# Run tests
dotnet test

# Run WPF demo
dotnet run --project src/OpenFace.NET.WPF

# Run API demo
dotnet run --project src/OpenFace.NET.Api
```

## Code Style

- Follow C# coding conventions
- Add XML documentation for public APIs
- Ensure all public methods have proper null checks
- Write unit tests for new functionality

### Documentation Requirements

All public classes, methods, and properties must include XML documentation:

```csharp
/// <summary>
/// Detects faces in the provided image.
/// </summary>
/// <param name="imagePath">Path to the image file.</param>
/// <returns>Array of detected faces with bounding boxes and landmarks.</returns>
public async Task<FaceDetectionResult[]> DetectAsync(string imagePath)
```

## Pull Request Process

1. Ensure all tests pass: `dotnet test`
2. Update documentation if needed
3. Follow the commit message format
4. Submit a pull request with a clear description

### Commit Message Format

```
<type>(<scope>): <description>

Types: feat, fix, docs, style, refactor, test, chore
```

Example:
```
feat(detection): add support for batch processing
fix(storage): correct SQLite connection disposal
docs(readme): update API documentation
```

## Testing Guidelines

- Write unit tests for new features
- Ensure tests are deterministic
- Use FluentAssertions for readable assertions
- Follow AAA pattern (Arrange, Act, Assert)

## Reporting Issues

- Use GitHub Issues for bug reports and feature requests
- Include .NET version and OS information
- Provide minimal reproduction steps
- For face detection/recognition issues, include sample images (if possible)

## Code of Conduct

- Be respectful and inclusive
- Give constructive feedback
- Focus on the technical discussion

## License

By contributing, you agree that your contributions will be licensed under the MIT License.