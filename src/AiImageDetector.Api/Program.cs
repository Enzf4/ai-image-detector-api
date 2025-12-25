using Microsoft.AspNetCore.Mvc;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

AppContext.SetSwitch("System.Drawing.EnableUnixSupport", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<IImageAnalyzer, ImageAnalyzer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHealthChecks("/health");

app.MapGet("/", () => new {
    service = "AI Image Detector API",
    version = "1.0.0",
    status = "running"
}).WithOpenApi();

app.MapGet("/api/status", () => Results.Ok(new {
    timestamp = DateTime.UtcNow,
    status = "healthy",
    uptime = Environment.TickCount64 / 1000.0
})).WithOpenApi();

app.MapPost("/api/detect", async (
    [FromForm] IFormFile image,
    [FromServices] IImageAnalyzer analyzer) =>
{
    if (image == null || image.Length == 0)
        return Results.BadRequest(new { error = "No image provided" });

    if (!IsValidImageType(image.ContentType))
        return Results.BadRequest(new { error = "Invalid image type" });

    using var stream = image.OpenReadStream();
    var result = await analyzer.AnalyzeImageAsync(stream);

    return Results.Ok(result);
}).DisableAntiforgery().WithOpenApi();

app.Run();

bool IsValidImageType(string contentType) =>
    contentType == "image/jpeg" ||
    contentType == "image/png" ||
    contentType == "image/bmp";

public interface IImageAnalyzer
{
    Task<DetectionResult> AnalyzeImageAsync(Stream imageStream);
}

public class DetectionResult
{
    public bool IsAiGenerated { get; set; }
    public double Confidence { get; set; }
    public double GradientScore { get; set; }
    public double PcaScore { get; set; }
    public double LuminanceScore { get; set; }
}

public class ImageAnalyzer : IImageAnalyzer
{
    public Task<DetectionResult> AnalyzeImageAsync(Stream imageStream)
    {
        return Task.FromResult(new DetectionResult
        {
            IsAiGenerated = false,
            Confidence = 0.5,
            GradientScore = 0.5,
            PcaScore = 0.5,
            LuminanceScore = 0.5
        });
    }
}
