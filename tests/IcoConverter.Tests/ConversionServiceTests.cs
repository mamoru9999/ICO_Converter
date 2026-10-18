using System.IO;
using ImageMagick;
using IcoConverter.App.Models;
using IcoConverter.App.Services;

namespace IcoConverter.Tests;

public class ConversionServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly MagickConversionService _service;

    public ConversionServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "IcoConverterTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _service = new MagickConversionService();
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, true);
            }
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    private string CreateTestImage(string filename, int width, int height, MagickFormat format)
    {
        string path = Path.Combine(_tempDir, filename);
        using var img = new MagickImage(MagickColors.DodgerBlue, (uint)width, (uint)height);
        img.Settings.ColorType = ColorType.TrueColorAlpha;
        img.Write(path, format);
        return path;
    }

    private string CreateTestSvg(string filename, int width, int height)
    {
        string path = Path.Combine(_tempDir, filename);
        string svg = $@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{width}"" height=""{height}"" viewBox=""0 0 {width} {height}"">
  <circle cx=""{width / 2}"" cy=""{height / 2}"" r=""{width / 4}"" fill=""#3B82F6""/>
</svg>";
        File.WriteAllText(path, svg);
        return path;
    }

    [Fact]
    public void IsSupported_RecognizesStandardFormats()
    {
        Assert.True(_service.IsSupported("test.png"));
        Assert.True(_service.IsSupported("test.jpg"));
        Assert.True(_service.IsSupported("test.jpeg"));
        Assert.True(_service.IsSupported("test.gif"));
        Assert.True(_service.IsSupported("test.webp"));
        Assert.True(_service.IsSupported("test.svg"));
        Assert.True(_service.IsSupported("test.bmp"));
        Assert.True(_service.IsSupported("test.tiff"));

        Assert.False(_service.IsSupported("test.txt"));
        Assert.False(_service.IsSupported("test.exe"));
        Assert.False(_service.IsSupported("test.pdf"));
    }

    [Fact]
    public async Task Convert_PngToMultiResolutionIco_ProducesValidIcoFileWith512()
    {
        // Arrange (Testing 24, 48, 256, 512)
        string pngPath = CreateTestImage("test_sample.png", 512, 512, MagickFormat.Png);
        var item = new ConversionItem(pngPath);
        var settings = new ConversionSettings
        {
            SelectedSizes = new List<int> { 24, 48, 256, 512 },
            AspectRatioMode = AspectRatioMode.FitPad,
            DestinationMode = OutputDestinationMode.SameAsSource,
            PackagingMode = PackagingMode.SingleMultiSizeIco
        };

        // Act
        var result = await _service.ConvertToIcoAsync(item, settings);

        // Assert
        Assert.True(result.Success, result.ErrorMessage);
        Assert.NotNull(result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));

        // Validate Windows ICO Binary Header
        using var stream = File.OpenRead(result.OutputPath);
        using var reader = new BinaryReader(stream);

        ushort reserved = reader.ReadUInt16();
        ushort type = reader.ReadUInt16();
        ushort count = reader.ReadUInt16();

        Assert.Equal(0, reserved); // Must be 0
        Assert.Equal(1, type);     // 1 for .ICO
        Assert.Equal(4, count);    // 4 resolutions (24, 48, 256, 512)

        // Read back with ImageMagick to verify all resolutions exist
        using var collection = new MagickImageCollection(result.OutputPath);
        var sizes = collection.Select(img => (int)img.Width).ToList();
        Assert.Contains(24, sizes);
        Assert.Contains(48, sizes);
        Assert.Contains(256, sizes);
        Assert.Contains(512, sizes);
    }

    [Fact]
    public async Task Convert_JpgToIco_Succeeds()
    {
        string jpgPath = CreateTestImage("photo.jpg", 400, 300, MagickFormat.Jpeg);
        var item = new ConversionItem(jpgPath);
        var settings = new ConversionSettings
        {
            SelectedSizes = new List<int> { 48, 64, 512 },
            AspectRatioMode = AspectRatioMode.FitPad,
            DestinationMode = OutputDestinationMode.SameAsSource
        };

        var result = await _service.ConvertToIcoAsync(item, settings);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.True(File.Exists(result.OutputPath));
    }

    [Fact]
    public async Task Convert_GifToIco_Succeeds()
    {
        string gifPath = CreateTestImage("animation.gif", 200, 200, MagickFormat.Gif);
        var item = new ConversionItem(gifPath);
        var settings = new ConversionSettings
        {
            SelectedSizes = new List<int> { 24, 48 },
            AspectRatioMode = AspectRatioMode.CenterCrop,
            DestinationMode = OutputDestinationMode.SameAsSource
        };

        var result = await _service.ConvertToIcoAsync(item, settings);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.True(File.Exists(result.OutputPath));
    }

    [Fact]
    public async Task Convert_SvgToIco_Succeeds()
    {
        string svgPath = CreateTestSvg("vector_logo.svg", 300, 300);
        var item = new ConversionItem(svgPath);
        var settings = new ConversionSettings
        {
            SelectedSizes = new List<int> { 24, 48, 64, 128, 256, 512 },
            AspectRatioMode = AspectRatioMode.FitPad,
            DestinationMode = OutputDestinationMode.SameAsSource
        };

        var result = await _service.ConvertToIcoAsync(item, settings);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.True(File.Exists(result.OutputPath));

        // Check transparency of the corner pixel in the output ICO
        using var collection = new MagickImageCollection(result.OutputPath);
        foreach (var img in collection)
        {
            using var pixels = img.GetPixels();
            var corner = pixels.GetPixel(0, 0);
            var color = corner.ToColor();
            // Corner should be transparent
            Assert.True(color != null && color.A == 0, $"Expected corner to be transparent (alpha 0) but got alpha {color?.A}, color: {color}");
        }
    }

    [Fact]
    public async Task Convert_WebpToIco_Succeeds()
    {
        string webpPath = CreateTestImage("graphic.webp", 256, 256, MagickFormat.WebP);
        var item = new ConversionItem(webpPath);
        var settings = new ConversionSettings
        {
            SelectedSizes = new List<int> { 48, 256, 512 },
            AspectRatioMode = AspectRatioMode.Stretch,
            DestinationMode = OutputDestinationMode.SameAsSource
        };

        var result = await _service.ConvertToIcoAsync(item, settings);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.True(File.Exists(result.OutputPath));
    }

    [Fact]
    public async Task Convert_SeparateIcoPerSize_CreatesIndividualFilesUnderFileSubfolder()
    {
        string pngPath = CreateTestImage("multi.png", 300, 300, MagickFormat.Png);
        var item = new ConversionItem(pngPath);
        var settings = new ConversionSettings
        {
            SelectedSizes = new List<int> { 48, 512 },
            PackagingMode = PackagingMode.SeparateIcoPerSize,
            DestinationMode = OutputDestinationMode.SameAsSource
        };

        var result = await _service.ConvertToIcoAsync(item, settings);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.NotNull(result.OutputPath);
        Assert.True(Directory.Exists(result.OutputPath));
        Assert.Equal(Path.Combine(_tempDir, "multi"), result.OutputPath);

        string file48 = Path.Combine(result.OutputPath, "multi_48x48.ico");
        string file512 = Path.Combine(result.OutputPath, "multi_512x512.ico");

        Assert.True(File.Exists(file48));
        Assert.True(File.Exists(file512));
    }

    [Fact]
    public async Task Convert_SeparateIcoPerSize_CustomFolder_CreatesFolderUnderCustomDestination()
    {
        string customDir = Path.Combine(_tempDir, "CustomDest");
        Directory.CreateDirectory(customDir);

        string pngPath = CreateTestImage("custom_icon.png", 200, 200, MagickFormat.Png);
        var item = new ConversionItem(pngPath);
        var settings = new ConversionSettings
        {
            SelectedSizes = new List<int> { 24, 48 },
            PackagingMode = PackagingMode.SeparateIcoPerSize,
            DestinationMode = OutputDestinationMode.CustomFolder,
            CustomOutputFolder = customDir
        };

        var result = await _service.ConvertToIcoAsync(item, settings);

        Assert.True(result.Success, result.ErrorMessage);
        string expectedSubfolder = Path.Combine(customDir, "custom_icon");
        Assert.Equal(expectedSubfolder, result.OutputPath);
        Assert.True(Directory.Exists(expectedSubfolder));

        string file24 = Path.Combine(expectedSubfolder, "custom_icon_24x24.ico");
        string file48 = Path.Combine(expectedSubfolder, "custom_icon_48x48.ico");
        Assert.True(File.Exists(file24));
        Assert.True(File.Exists(file48));
    }

    [Fact]
    public async Task InspectImage_LargeImage_ResizesPreviewToMax256()
    {
        string pngPath = CreateTestImage("inspect_large.png", 640, 480, MagickFormat.Png);

        var result = await _service.InspectImageAsync(pngPath);

        Assert.Equal(640, result.Width);
        Assert.Equal(480, result.Height);
        Assert.NotNull(result.Preview);
        // Preview bitmap should be bounded to 256x256 max while maintaining aspect ratio (256x192)
        Assert.True(result.Preview.PixelWidth <= 256, $"Expected PixelWidth <= 256 but got {result.Preview.PixelWidth}");
        Assert.True(result.Preview.PixelHeight <= 256, $"Expected PixelHeight <= 256 but got {result.Preview.PixelHeight}");
        Assert.Equal(256, result.Preview.PixelWidth);
        Assert.Equal(192, result.Preview.PixelHeight);
    }

    [Fact]
    public async Task InspectImage_SmallImage_PreservesNaturalDimensions()
    {
        string pngPath = CreateTestImage("inspect_small.png", 64, 64, MagickFormat.Png);

        var result = await _service.InspectImageAsync(pngPath);

        Assert.Equal(64, result.Width);
        Assert.Equal(64, result.Height);
        Assert.NotNull(result.Preview);
        // Small image should NOT be upscaled or resized
        Assert.Equal(64, result.Preview.PixelWidth);
        Assert.Equal(64, result.Preview.PixelHeight);
    }

    [Fact]
    public async Task InspectImage_CorruptOrNonImageFile_ReturnsZeroDimensions()
    {
        string corruptPath = Path.Combine(_tempDir, "corrupt.png");
        File.WriteAllText(corruptPath, "not an image content");

        var result = await _service.InspectImageAsync(corruptPath);

        Assert.Equal(0, result.Width);
        Assert.Equal(0, result.Height);
        Assert.Null(result.Preview);
    }

    [Fact]
    public async Task Convert_MissingSourceFile_ReturnsFailureResult()
    {
        var item = new ConversionItem(Path.Combine(_tempDir, "non_existent.png"));
        var settings = new ConversionSettings
        {
            SelectedSizes = new List<int> { 48 }
        };

        var result = await _service.ConvertToIcoAsync(item, settings);

        Assert.False(result.Success);
        Assert.Contains("not found", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Convert_UsingItemCalculatedSizes_MultipleAndSingle_GeneratesCorrectFrames()
    {
        // 300x200 image -> max preset is 256
        string pngPath = CreateTestImage("preset_test.png", 300, 200, MagickFormat.Png);

        // 1. Multiple Mode: should contain 8 frames (16, 24, 32, 48, 64, 96, 128, 256)
        var itemMultiple = new ConversionItem(pngPath)
        {
            OriginalWidth = 300,
            OriginalHeight = 200,
            IsAnalyzed = true,
            OutputMode = ItemOutputMode.Multiple
        };
        var settings = new ConversionSettings
        {
            SelectedSizes = Array.Empty<int>(), // Use item calculated sizes
            DestinationMode = OutputDestinationMode.SameAsSource
        };

        var resultMultiple = await _service.ConvertToIcoAsync(itemMultiple, settings);
        Assert.True(resultMultiple.Success, resultMultiple.ErrorMessage);
        Assert.NotNull(resultMultiple.OutputPath);

        using (var collection = new MagickImageCollection(resultMultiple.OutputPath))
        {
            Assert.Equal(8, collection.Count);
        }

        // 2. Single Mode: should contain exactly 1 frame (256x256)
        string pngPathSingle = CreateTestImage("preset_single.png", 300, 200, MagickFormat.Png);
        var itemSingle = new ConversionItem(pngPathSingle)
        {
            OriginalWidth = 300,
            OriginalHeight = 200,
            IsAnalyzed = true,
            OutputMode = ItemOutputMode.Single
        };

        var resultSingle = await _service.ConvertToIcoAsync(itemSingle, settings);
        Assert.True(resultSingle.Success, resultSingle.ErrorMessage);
        Assert.NotNull(resultSingle.OutputPath);

        using (var collection = new MagickImageCollection(resultSingle.OutputPath))
        {
            Assert.Single(collection);
            Assert.Equal(256u, collection[0].Width);
            Assert.Equal(256u, collection[0].Height);
        }
    }
}
