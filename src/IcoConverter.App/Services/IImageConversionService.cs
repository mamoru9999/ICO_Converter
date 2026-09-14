using System.Windows.Media.Imaging;
using IcoConverter.App.Models;

namespace IcoConverter.App.Services;

public record ImageInspectionResult(int Width, int Height, BitmapSource? Preview);

public record ConversionResult(bool Success, string? OutputPath, string? ErrorMessage);

public interface IImageConversionService
{
    IReadOnlyList<string> SupportedExtensions { get; }

    bool IsSupported(string filePath);

    Task<ImageInspectionResult> InspectImageAsync(string filePath, CancellationToken cancellationToken = default);

    Task<ConversionResult> ConvertToIcoAsync(
        ConversionItem item,
        ConversionSettings settings,
        CancellationToken cancellationToken = default);
}
