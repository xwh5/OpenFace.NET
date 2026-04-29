using OpenFace.NET.Api;
using OpenFace.NET.Api.Services;
using OpenFace.NET.Detection;
using OpenFace.NET.Liveness;
using OpenFace.NET.Models;
using OpenFace.NET.Recognition;
using OpenFace.NET.Storage;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register OpenFace services
var modelsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models");
builder.Services.AddSingleton(sp =>
{
    var logger = sp.GetService<ILogger<ModelManager>>();
    return new ModelManager(modelsDir, logger);
});

builder.Services.AddSingleton<IFaceDetector>(sp =>
{
    var modelManager = sp.GetRequiredService<ModelManager>();
    var logger = sp.GetService<ILogger<RetinaFaceDetector>>();
    var modelPath = modelManager.GetModelPath(DefaultModels.RetinaFace.Id);
    return new RetinaFaceDetector(modelPath, logger);
});

builder.Services.AddSingleton<IFaceRecognizer>(sp =>
{
    var modelManager = sp.GetRequiredService<ModelManager>();
    var logger = sp.GetService<ILogger<ArcFaceRecognizer>>();
    var modelPath = modelManager.GetModelPath(DefaultModels.ArcFace.Id);
    return new ArcFaceRecognizer(modelPath, logger);
});

builder.Services.AddSingleton<IRgbLivenessDetector>(sp =>
{
    var modelManager = sp.GetRequiredService<ModelManager>();
    var logger = sp.GetService<ILogger<RgbLivenessDetector>>();
    var modelPath = modelManager.GetModelPath(DefaultModels.RgbLiveness.Id);
    return new RgbLivenessDetector(modelPath, logger);
});

builder.Services.AddSingleton<IAttendanceStore>(sp =>
{
    var dbPath = Path.Combine(modelsDir, "attendance.db");
    var logger = sp.GetService<ILogger<SqliteAttendanceStore>>();
    return new SqliteAttendanceStore(dbPath, logger);
});

builder.Services.AddSingleton<IFaceService, FaceService>();

var app = builder.Build();

// Initialize models
using (var scope = app.Services.CreateScope())
{
    var modelManager = scope.ServiceProvider.GetRequiredService<ModelManager>();
    await modelManager.EnsureDefaultModelsAsync();
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Map endpoints
app.MapFaceEndpoints();

app.Run();