using System.IO;
using OpenFace.NET.Api.Services;
using OpenFace.NET.Storage;

namespace OpenFace.NET.Api;

public static class EndpointExtensions
{
    public static void MapFaceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/face").WithTags("Face");

        group.MapPost("/detect", async (HttpContext context, IFaceService faceService) =>
        {
            var file = context.Request.Form.Files.FirstOrDefault();
            if (file == null)
            {
                return Results.BadRequest("No image file provided.");
            }

            var tempPath = Path.GetTempFileName() + Path.GetExtension(file.FileName);
            await using (var stream = File.Create(tempPath))
            {
                await file.CopyToAsync(stream);
            }

            try
            {
                var results = await faceService.DetectFacesAsync(tempPath);
                return Results.Ok(new
                {
                    count = results.Length,
                    faces = results.Select(f => new
                    {
                        confidence = f.Confidence,
                        box = new { x = f.Rect.X, f.Rect.Y, f.Rect.Width, f.Rect.Height },
                        landmarks = new
                        {
                            leftEye = new { f.Landmarks.LeftEye.X, f.Landmarks.LeftEye.Y },
                            rightEye = new { f.Landmarks.RightEye.X, f.Landmarks.RightEye.Y },
                            nose = new { f.Landmarks.Nose.X, f.Landmarks.Nose.Y },
                            leftMouth = new { f.Landmarks.LeftMouth.X, f.Landmarks.LeftMouth.Y },
                            rightMouth = new { f.Landmarks.RightMouth.X, f.Landmarks.RightMouth.Y }
                        }
                    })
                });
            }
            finally
            {
                File.Delete(tempPath);
            }
        })
        .WithName("DetectFaces")
        .WithOpenApi()
        .DisableAntiforgery();

        group.MapPost("/recognize", async (HttpContext context, IFaceService faceService, float threshold = 0.7f) =>
        {
            var file = context.Request.Form.Files.FirstOrDefault();
            if (file == null)
            {
                return Results.BadRequest("No image file provided.");
            }

            var tempPath = Path.GetTempFileName() + Path.GetExtension(file.FileName);
            await using (var stream = File.Create(tempPath))
            {
                await file.CopyToAsync(stream);
            }

            try
            {
                var person = await faceService.RecognizeAsync(tempPath, threshold);
                if (person == null)
                {
                    return Results.NotFound("No matching person found.");
                }

                return Results.Ok(new
                {
                    personId = person.Id,
                    name = person.Name,
                    metadata = person.Metadata,
                    registeredAt = person.RegisteredAt
                });
            }
            finally
            {
                File.Delete(tempPath);
            }
        })
        .WithName("RecognizeFace")
        .WithOpenApi()
        .DisableAntiforgery();

        group.MapPost("/register", async (HttpContext context, IFaceService faceService) =>
        {
            var file = context.Request.Form.Files.FirstOrDefault();
            var name = context.Request.Form["name"].FirstOrDefault();
            var metadata = context.Request.Form["metadata"].FirstOrDefault();

            if (file == null || string.IsNullOrEmpty(name))
            {
                return Results.BadRequest("Name and image file are required.");
            }

            var tempPath = Path.GetTempFileName() + Path.GetExtension(file.FileName);
            await using (var stream = File.Create(tempPath))
            {
                await file.CopyToAsync(stream);
            }

            try
            {
                var personId = await faceService.RegisterPersonAsync(name, tempPath, metadata);
                return Results.Ok(new { personId, name });
            }
            finally
            {
                File.Delete(tempPath);
            }
        })
        .WithName("RegisterPerson")
        .WithOpenApi()
        .DisableAntiforgery();

        group.MapPost("/liveness", async (HttpContext context, IFaceService faceService) =>
        {
            var file = context.Request.Form.Files.FirstOrDefault();
            if (file == null)
            {
                return Results.BadRequest("No image file provided.");
            }

            var tempPath = Path.GetTempFileName() + Path.GetExtension(file.FileName);
            await using (var stream = File.Create(tempPath))
            {
                await file.CopyToAsync(stream);
            }

            try
            {
                var result = await faceService.VerifyLivenessAsync(tempPath);
                return Results.Ok(new
                {
                    isLive = result.IsLive,
                    confidence = result.Confidence,
                    details = result.Details != null ? new
                    {
                        brightness = result.Details.Value.Brightness,
                        sharpness = result.Details.Value.Sharpness,
                        colorConsistency = result.Details.Value.ColorConsistency
                    } : null
                });
            }
            finally
            {
                File.Delete(tempPath);
            }
        })
        .WithName("VerifyLiveness")
        .WithOpenApi()
        .DisableAntiforgery();

        group.MapGet("/attendance", async (DateTime date, string? personName, IFaceService faceService) =>
        {
            var records = await faceService.GetAttendanceAsync(date, personName);
            return Results.Ok(records.Select(r => new
            {
                r.Id,
                r.PersonName,
                r.PersonId,
                r.Timestamp,
                r.Confidence,
                r.LivenessVerified,
                r.Remarks
            }));
        })
        .WithName("GetAttendance")
        .WithOpenApi();
    }
}