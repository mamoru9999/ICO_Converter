using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace IcoConverter.App.Models;

public class ConversionItem : INotifyPropertyChanged
{
    private ConversionStatus _status = ConversionStatus.Pending;
    private string? _outputPath;
    private string? _errorMessage;
    private BitmapSource? _previewImage;
    private int _originalWidth;
    private int _originalHeight;
    private bool _isSelectedForConversion = true;

    public Guid Id { get; } = Guid.NewGuid();
    public string InputPath { get; }
    public string FileName { get; }
    public string Extension { get; }
    public long FileSizeBytes { get; }
    public string FileSizeFormatted => FormatBytes(FileSizeBytes);

    public int OriginalWidth
    {
        get => _originalWidth;
        set
        {
            if (_originalWidth != value)
            {
                _originalWidth = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DimensionsText));
            }
        }
    }

    public int OriginalHeight
    {
        get => _originalHeight;
        set
        {
            if (_originalHeight != value)
            {
                _originalHeight = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DimensionsText));
            }
        }
    }

    private bool _isAnalyzed;

    public bool IsAnalyzed
    {
        get => _isAnalyzed;
        set
        {
            if (_isAnalyzed != value)
            {
                _isAnalyzed = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DimensionsText));
            }
        }
    }

    public string DimensionsText => OriginalWidth > 0 && OriginalHeight > 0
        ? $"{OriginalWidth} × {OriginalHeight} px"
        : (IsAnalyzed ? "Unknown dimensions" : "Analyzing...");

    public BitmapSource? PreviewImage
    {
        get => _previewImage;
        set
        {
            if (_previewImage != value)
            {
                _previewImage = value;
                OnPropertyChanged();
            }
        }
    }

    public ConversionStatus Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsPending));
                OnPropertyChanged(nameof(IsProcessing));
                OnPropertyChanged(nameof(IsSuccess));
                OnPropertyChanged(nameof(IsFailed));
            }
        }
    }

    public bool IsPending => Status == ConversionStatus.Pending;
    public bool IsProcessing => Status == ConversionStatus.Processing;
    public bool IsSuccess => Status == ConversionStatus.Success;
    public bool IsFailed => Status == ConversionStatus.Failed;

    public string? OutputPath
    {
        get => _outputPath;
        set
        {
            if (_outputPath != value)
            {
                _outputPath = value;
                OnPropertyChanged();
            }
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (_errorMessage != value)
            {
                _errorMessage = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsSelectedForConversion
    {
        get => _isSelectedForConversion;
        set
        {
            if (_isSelectedForConversion != value)
            {
                _isSelectedForConversion = value;
                OnPropertyChanged();
            }
        }
    }

    public ConversionItem(string inputPath)
    {
        InputPath = inputPath;
        FileName = Path.GetFileName(inputPath);
        Extension = Path.GetExtension(inputPath).TrimStart('.').ToUpperInvariant();

        try
        {
            if (File.Exists(inputPath))
            {
                var fi = new FileInfo(inputPath);
                FileSizeBytes = fi.Length;
            }
        }
        catch
        {
            FileSizeBytes = 0;
        }
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{(bytes / 1024.0):F1} KB";
        return $"{(bytes / (1024.0 * 1024.0)):F2} MB";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
