using System.IO;
using System.Windows.Media.Imaging;
using ImageMagick;
using IcoConverter.App.Models;

namespace IcoConverter.App.Services;

public class MagickConversionService : IImageConversionService
{
    private static readonly HashSet<string> s_supportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".jpe",
        ".gif",
        ".webp",
        ".svg", ".svgz",
        ".bmp", ".dib",
        ".tif", ".tiff",
        ".ico"
    };

    public IReadOnlyList<string> SupportedExtensions => s_supportedExtensions.ToList();

    public bool IsSupported(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return false;
        var ext = Path.GetExtension(filePath);
        return !string.IsNullOrEmpty(ext) && s_supportedExtensions.Contains(ext);
    }

    public async Task<ImageInspectionResult> InspectImageAsync(string filePath, CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var ext = Path.GetExtension(filePath).ToLowerInvariant();
                using var sourceImage = LoadSourceMagickImage(filePath, ext);

                int width = (int)sourceImage.Width;
                int height = (int)sourceImage.Height;

                if (width <= 0 || height <= 0)
                {
                    return new ImageInspectionResult(0, 0, null);
                }

                // Create a preview image: if length or width exceeds 256px, resize it to fit within 256x256
                using var previewClone = sourceImage.Clone();
                if (previewClone.Width > 256 || previewClone.Height > 256)
                {
                    previewClone.Resize(new MagickGeometry(256, 256)
                    {
                        IgnoreAspectRatio = false
                    });
                }

                var previewBitmap = ConvertToBitmapSource(previewClone);
                return new ImageInspectionResult(width, height, previewBitmap);
            }
            catch
            {
                return new ImageInspectionResult(0, 0, null);
            }
        }, cancellationToken);
    }

    public async Task<ConversionResult> ConvertToIcoAsync(
        ConversionItem item,
        ConversionSettings settings,
        CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!File.Exists(item.InputPath))
                {
                    return new ConversionResult(false, null, $"Source file not found: {item.InputPath}");
                }

                var ext = Path.GetExtension(item.InputPath).ToLowerInvariant();
                using var baseImage = LoadSourceMagickImage(item.InputPath, ext);

                // Determine target resolutions (fallback to 48, 256, 512 if empty)
                var sizes = settings.SelectedSizes.Count > 0
                    ? settings.SelectedSizes.OrderBy(s => s).ToList()
                    : new List<int> { 48, 256, 512 };

                // Determine target directory
                string targetDir = settings.DestinationMode == OutputDestinationMode.CustomFolder && !string.IsNullOrWhiteSpace(settings.CustomOutputFolder)
                    ? settings.CustomOutputFolder
                    : Path.GetDirectoryName(item.InputPath) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

                if (!Directory.Exists(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                }

                string baseName = Path.GetFileNameWithoutExtension(item.InputPath);

                if (settings.PackagingMode == PackagingMode.SingleMultiSizeIco)
                {
                    // Single .ico file containing all chosen resolutions
                    string outPath = Path.Combine(targetDir, $"{baseName}.ico");
                    if (!settings.OverwriteExisting && File.Exists(outPath))
                    {
                        outPath = GetUniqueFilePath(targetDir, baseName, ".ico");
                    }

                    using var collection = new MagickImageCollection();

                    foreach (var size in sizes)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var frame = ProcessFrame(baseImage, size, settings.AspectRatioMode);
                        collection.Add(frame);
                    }

                    collection.Write(outPath, MagickFormat.Ico);
                    return new ConversionResult(true, outPath, null);
                }
                else
                {
                    // Separate .ico file for each resolution
                    // Create a dedicated folder named by the file name under the target destination
                    string outputDir = Path.Combine(targetDir, baseName);
                    if (!Directory.Exists(outputDir))
                    {
                        Directory.CreateDirectory(outputDir);
                    }

                    var outputPaths = new List<string>();

                    foreach (var size in sizes)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        string outPath = Path.Combine(outputDir, $"{baseName}_{size}x{size}.ico");
                        if (!settings.OverwriteExisting && File.Exists(outPath))
                        {
                            outPath = GetUniqueFilePath(outputDir, $"{baseName}_{size}x{size}", ".ico");
                        }

                        using var singleCollection = new MagickImageCollection();
                        var frame = ProcessFrame(baseImage, size, settings.AspectRatioMode);
                        singleCollection.Add(frame);
                        singleCollection.Write(outPath, MagickFormat.Ico);
                        outputPaths.Add(outPath);
                    }

                    return new ConversionResult(true, outputDir, null);
                }
            }
            catch (OperationCanceledException)
            {
                return new ConversionResult(false, null, "Conversion cancelled by user.");
            }
            catch (Exception ex)
            {
                return new ConversionResult(false, null, ex.Message);
            }
        }, cancellationToken);
    }

    private static IMagickImage<ushort> LoadSourceMagickImage(string filePath, string ext)
    {
        if (ext == ".svg" || ext == ".svgz")
        {
            // Set higher density for crisp SVG rendering and ensure transparent background
            var readSettings = new MagickReadSettings
            {
                BackgroundColor = MagickColors.Transparent,
                Format = MagickFormat.Svg,
                Density = new Density(300, 300)
            };
            var img = new MagickImage(filePath, readSettings);
            img.BackgroundColor = MagickColors.Transparent;
            return img;
        }
        else if (ext == ".gif")
        {
            // For animated or multi-frame GIFs, coalesce and use first frame
            using var collection = new MagickImageCollection(filePath);
            if (collection.Count > 0)
            {
                collection.Coalesce();
                var first = collection[0].Clone();
                first.ResetPage();
                return first;
            }
        }

        return new MagickImage(filePath);
    }

    private static IMagickImage<ushort> ProcessFrame(IMagickImage<ushort> source, int targetSize, AspectRatioMode mode)
    {
        if (source.Width == 0 || source.Height == 0)
        {
            throw new InvalidOperationException("Source image has invalid dimensions (0×0).");
        }

        var frame = source.Clone();

        // Ensure 32-bit RGBA color with alpha transparency
        if (!frame.HasAlpha)
        {
            frame.Alpha(AlphaOption.Set);
        }

        switch (mode)
        {
            case AspectRatioMode.FitPad:
            {
                // Fit inside targetSize x targetSize, centered on transparent square canvas
                double scale = Math.Min((double)targetSize / frame.Width, (double)targetSize / frame.Height);
                uint fitW = Math.Max(1u, (uint)Math.Round(frame.Width * scale));
                uint fitH = Math.Max(1u, (uint)Math.Round(frame.Height * scale));

                frame.FilterType = FilterType.Lanczos;
                frame.Resize(fitW, fitH);

                var canvas = new MagickImage(MagickColors.Transparent, (uint)targetSize, (uint)targetSize);
                int posX = ((int)targetSize - (int)fitW) / 2;
                int posY = ((int)targetSize - (int)fitH) / 2;

                canvas.Composite(frame, posX, posY, CompositeOperator.Over);
                frame.Dispose();
                frame = canvas;
                break;
            }

            case AspectRatioMode.CenterCrop:
            {
                // Crop excess to fill targetSize x targetSize square
                double scale = Math.Max((double)targetSize / frame.Width, (double)targetSize / frame.Height);
                uint cropW = Math.Max((uint)targetSize, (uint)Math.Round(frame.Width * scale));
                uint cropH = Math.Max((uint)targetSize, (uint)Math.Round(frame.Height * scale));

                frame.FilterType = FilterType.Lanczos;
                frame.Resize(cropW, cropH);

                int xOffset = ((int)cropW - (int)targetSize) / 2;
                int yOffset = ((int)cropH - (int)targetSize) / 2;
                frame.Crop(new MagickGeometry(xOffset, yOffset, (uint)targetSize, (uint)targetSize));
                frame.ResetPage();
                break;
            }

            case AspectRatioMode.Stretch:
            {
                // Directly stretch to targetSize x targetSize
                frame.FilterType = FilterType.Lanczos;
                frame.Resize(new MagickGeometry((uint)targetSize, (uint)targetSize)
                {
                    IgnoreAspectRatio = true
                });
                break;
            }
        }

        frame.Format = MagickFormat.Ico;
        return frame;
    }

    private static BitmapSource ConvertToBitmapSource(IMagickImage<ushort> image)
    {
        using var memStream = new MemoryStream();
        image.Write(memStream, MagickFormat.Png);
        memStream.Position = 0;

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = memStream;
        bitmap.EndInit();
        bitmap.Freeze(); // Crucial for cross-thread access in WPF
        return bitmap;
    }

    private static string GetUniqueFilePath(string folder, string baseName, string extension)
    {
        int counter = 1;
        string path;
        do
        {
            path = Path.Combine(folder, $"{baseName} ({counter}){extension}");
            counter++;
        } while (File.Exists(path));

        return path;
    }
}
