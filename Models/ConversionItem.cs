using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace IcoConverter.App.Models;

public class ConversionItem : INotifyPropertyChanged
{
  public static readonly int[] Presets = [16, 24, 32, 48, 64, 96, 128, 256, 512, 1024];

  private ConversionStatus _status = ConversionStatus.Pending;
  private ItemOutputMode _outputMode = ItemOutputMode.Multiple;
  private string? _outputPath;
  private string? _errorMessage;
  private BitmapSource? _previewImage;
  private int _originalWidth;
  private int _originalHeight;
  private bool _isAnalyzed;
  private bool _isSelectedForConversion = true;
  private bool _isActive;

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
        OnPropertyChanged(nameof(SourceResolutionText));
        OnPropertyChanged(nameof(ReferenceNumber));
        OnPropertyChanged(nameof(MaxPresetSize));
        OnPropertyChanged(nameof(CalculatedSizes));
        OnPropertyChanged(nameof(BriefInfoText));
        OnPropertyChanged(nameof(IncludedResolutionsText));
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
        OnPropertyChanged(nameof(SourceResolutionText));
        OnPropertyChanged(nameof(ReferenceNumber));
        OnPropertyChanged(nameof(MaxPresetSize));
        OnPropertyChanged(nameof(CalculatedSizes));
        OnPropertyChanged(nameof(BriefInfoText));
        OnPropertyChanged(nameof(IncludedResolutionsText));
      }
    }
  }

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
        OnPropertyChanged(nameof(SourceResolutionText));
        OnPropertyChanged(nameof(BriefInfoText));
      }
    }
  }

  public string DimensionsText => OriginalWidth > 0 && OriginalHeight > 0
      ? $"{OriginalWidth} × {OriginalHeight} px"
      : (IsAnalyzed ? "Unknown dimensions" : "Analyzing...");

  public string SourceResolutionText => OriginalWidth > 0 && OriginalHeight > 0
      ? $"{OriginalWidth} Width X {OriginalHeight} Height"
      : (IsAnalyzed ? "Unknown" : "Analyzing...");

  public ItemOutputMode OutputMode
  {
    get => _outputMode;
    set
    {
      if (_outputMode != value)
      {
        _outputMode = value;
        OnPropertyChanged();
        OnPropertyChanged(nameof(OutputModeText));
        OnPropertyChanged(nameof(IsMultiple));
        OnPropertyChanged(nameof(IsSingle));
        OnPropertyChanged(nameof(BriefInfoText));
        OnPropertyChanged(nameof(IcoTypeDescription));
        OnPropertyChanged(nameof(CalculatedSizes));
        OnPropertyChanged(nameof(IncludedResolutionsText));
      }
    }
  }

  public bool IsMultiple => OutputMode == ItemOutputMode.Multiple;
  public bool IsSingle => OutputMode == ItemOutputMode.Single;
  public string OutputModeText => OutputMode == ItemOutputMode.Multiple ? "Multiple" : "Single";

  public void ToggleOutputMode()
  {
    OutputMode = OutputMode == ItemOutputMode.Multiple ? ItemOutputMode.Single : ItemOutputMode.Multiple;
  }

  public int ReferenceNumber => Math.Max(OriginalWidth, OriginalHeight);

  public int MaxPresetSize
  {
    get
    {
      int refNum = ReferenceNumber;
      if (refNum <= 0) return 256;
      if (refNum < 16) return 16;
      if (refNum >= 1024) return 1024;

      for (int i = Presets.Length - 1; i >= 0; i--)
      {
        if (Presets[i] <= refNum)
        {
          return Presets[i];
        }
      }
      return 16;
    }
  }

  public IReadOnlyList<int> CalculatedSizes
  {
    get
    {
      int maxPreset = MaxPresetSize;
      if (OutputMode == ItemOutputMode.Single)
      {
        return new List<int> { maxPreset };
      }

      return Presets.Where(p => p <= maxPreset).ToList();
    }
  }

  public string BriefInfoText
  {
    get
    {
      if (!IsAnalyzed && OriginalWidth <= 0 && OriginalHeight <= 0)
      {
        return "Analyzing sizes...";
      }

      int maxPreset = MaxPresetSize;
      if (OutputMode == ItemOutputMode.Single)
      {
        return $"Single size: {maxPreset} × {maxPreset}";
      }

      return $"Multiple size: 16 × 16 ~ {maxPreset} × {maxPreset}";
    }
  }

  public string IcoTypeDescription => OutputMode == ItemOutputMode.Multiple
      ? "Multiple images Container"
      : "Single image Container";

  public string IncludedResolutionsText
  {
    get
    {
      var sizes = CalculatedSizes;
      if (sizes == null || sizes.Count == 0) return string.Empty;
      return string.Join(", ", sizes.Select(s => $"{s} x {s}"));
    }
  }

  public bool IsActive
  {
    get => _isActive;
    set
    {
      if (_isActive != value)
      {
        _isActive = value;
        OnPropertyChanged();
      }
    }
  }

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
