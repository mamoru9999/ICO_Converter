using IcoConverter.App.Models;
using IcoConverter.App.Services;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace IcoConverter.App.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
  private readonly IImageConversionService _conversionService;
  private CancellationTokenSource? _cts;

  private AspectRatioMode _aspectRatioMode = AspectRatioMode.FitPad;
  private OutputDestinationMode _destinationMode = OutputDestinationMode.SameAsSource;
  private PackagingMode _packagingMode = PackagingMode.SingleMultiSizeIco;
  private string _customOutputFolder = string.Empty;
  private bool _isConverting;
  private double _progressPercentage;
  private string _statusMessage = "0 item(s) in queue";
  private int _completedCount;
  private int _successCount;
  private int _failedCount;
  private ConversionItem? _selectedItem;

  public ObservableCollection<ConversionItem> Items { get; } = new();
  public ObservableCollection<IconSizeOption> AvailableSizes { get; } = new();

  public ConversionItem? SelectedItem
  {
    get => _selectedItem;
    set
    {
      if (_selectedItem != value)
      {
        if (_selectedItem != null)
        {
          _selectedItem.IsActive = false;
        }
        _selectedItem = value;
        if (_selectedItem != null)
        {
          _selectedItem.IsActive = true;
        }
        OnPropertyChanged();
        OnPropertyChanged(nameof(HasActiveItem));
      }
    }
  }

  public bool HasActiveItem => SelectedItem != null && Items.Count > 0;

  public AspectRatioMode AspectRatioMode
  {
    get => _aspectRatioMode;
    set
    {
      if (_aspectRatioMode != value)
      {
        _aspectRatioMode = value;
        OnPropertyChanged();
      }
    }
  }

  public OutputDestinationMode DestinationMode
  {
    get => _destinationMode;
    set
    {
      if (_destinationMode != value)
      {
        _destinationMode = value;
        OnPropertyChanged();
        OnPropertyChanged(nameof(IsCustomFolderEnabled));
      }
    }
  }

  public bool IsCustomFolderEnabled => DestinationMode == OutputDestinationMode.CustomFolder;

  public PackagingMode PackagingMode
  {
    get => _packagingMode;
    set
    {
      if (_packagingMode != value)
      {
        _packagingMode = value;
        OnPropertyChanged();
      }
    }
  }

  public string CustomOutputFolder
  {
    get => _customOutputFolder;
    set
    {
      if (_customOutputFolder != value)
      {
        _customOutputFolder = value;
        OnPropertyChanged();
      }
    }
  }

  public bool IsConverting
  {
    get => _isConverting;
    set
    {
      if (_isConverting != value)
      {
        _isConverting = value;
        OnPropertyChanged();
        OnPropertyChanged(nameof(CanConvert));
        CommandManager.InvalidateRequerySuggested();
      }
    }
  }

  public double ProgressPercentage
  {
    get => _progressPercentage;
    set
    {
      if (Math.Abs(_progressPercentage - value) > 0.001)
      {
        _progressPercentage = value;
        OnPropertyChanged();
      }
    }
  }

  public string StatusMessage
  {
    get => _statusMessage;
    set
    {
      if (_statusMessage != value)
      {
        _statusMessage = value;
        OnPropertyChanged();
      }
    }
  }

  public int ItemCount => Items.Count;

  public int CompletedCount
  {
    get => _completedCount;
    set
    {
      if (_completedCount != value)
      {
        _completedCount = value;
        OnPropertyChanged();
      }
    }
  }

  public int SuccessCount
  {
    get => _successCount;
    set
    {
      if (_successCount != value)
      {
        _successCount = value;
        OnPropertyChanged();
      }
    }
  }

  public int FailedCount
  {
    get => _failedCount;
    set
    {
      if (_failedCount != value)
      {
        _failedCount = value;
        OnPropertyChanged();
      }
    }
  }

  public bool CanConvert => !IsConverting && Items.Count > 0;

  // Events
  public event EventHandler<ConversionSummary>? ConversionCompleted;

  // Commands
  public ICommand AddFilesCommand { get; }
  public ICommand AddFolderCommand { get; }
  public ICommand SelectCustomFolderCommand { get; }
  public ICommand RemoveItemCommand { get; }
  public ICommand ClearAllCommand { get; }
  public ICommand ClearCompletedCommand { get; }
  public ICommand ConvertAllCommand { get; }
  public ICommand CancelCommand { get; }
  public ICommand OpenItemFolderCommand { get; }
  public ICommand ApplyPresetCommand { get; }
  public ICommand ToggleOutputModeCommand { get; }
  public ICommand SelectItemCommand { get; }

  public MainViewModel(IImageConversionService conversionService)
  {
    _conversionService = conversionService;

    // Initialize standard icon resolutions
    AvailableSizes.Add(new IconSizeOption(16, "Standard Favicon", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(24, "Windows Explorer Small", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(32, "Standard Icon", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(48, "Windows Medium Icon", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(64, "High DPI / Large Icon", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(96, "Taskbar Icon", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(128, "Extra Large Icon", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(256, "Jumbo Icon (PNG Compressed)", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(512, "Ultra High-Res / Modern Icon", isSelected: true));
    AvailableSizes.Add(new IconSizeOption(1024, "Maximum Resolution Icon", isSelected: true));

    // Initialize commands
    AddFilesCommand = new RelayCommand(BrowseFiles, () => !IsConverting);
    AddFolderCommand = new RelayCommand(BrowseFolder, () => !IsConverting);
    SelectCustomFolderCommand = new RelayCommand(SelectCustomFolder, () => !IsConverting);

    ToggleOutputModeCommand = new RelayCommand(param =>
    {
      if (param is ConversionItem item)
      {
        item.ToggleOutputMode();
        SelectedItem = item;
      }
    }, param => !IsConverting && param is ConversionItem);

    SelectItemCommand = new RelayCommand(param =>
    {
      if (param is ConversionItem item)
      {
        SelectedItem = item;
      }
    });

    RemoveItemCommand = new RelayCommand(param =>
    {
      if (param is ConversionItem item)
      {
        Items.Remove(item);
        if (SelectedItem == item)
        {
          SelectedItem = Items.LastOrDefault();
        }
        UpdateCounts();
        if (Items.Count == 0)
        {
          StatusMessage = "0 item(s) in queue";
        }
        else
        {
          StatusMessage = $"{Items.Count} item(s) in queue";
        }
      }
    }, param => !IsConverting && param is ConversionItem);

    ClearAllCommand = new RelayCommand(() =>
    {
      Items.Clear();
      SelectedItem = null;
      UpdateCounts();
      StatusMessage = "0 item(s) in queue";
    }, () => !IsConverting && Items.Count > 0);

    ClearCompletedCommand = new RelayCommand(() =>
    {
      var completed = Items.Where(i => i.Status == ConversionStatus.Success).ToList();
      foreach (var item in completed)
      {
        Items.Remove(item);
      }
      if (SelectedItem != null && !Items.Contains(SelectedItem))
      {
        SelectedItem = Items.LastOrDefault();
      }
      UpdateCounts();
    }, () => !IsConverting && Items.Any(i => i.Status == ConversionStatus.Success));

    ConvertAllCommand = new AsyncRelayCommand(ConvertAllAsync, () => CanConvert);
    CancelCommand = new RelayCommand(CancelConversion, () => IsConverting);
    OpenItemFolderCommand = new RelayCommand(param =>
    {
      if (param is ConversionItem item)
      {
        OpenInExplorer(item.OutputPath ?? item.InputPath);
      }
    });

    ApplyPresetCommand = new RelayCommand(param =>
    {
      if (param is string preset)
      {
        ApplyPreset(preset);
      }
    });

    Items.CollectionChanged += (_, _) =>
    {
      OnPropertyChanged(nameof(ItemCount));
      OnPropertyChanged(nameof(CanConvert));
      OnPropertyChanged(nameof(HasActiveItem));
      UpdateCounts();
    };
  }

  public void ApplyPreset(string preset)
  {
    var targetSizes = preset switch
    {
      "WindowsStandard" => new HashSet<int> { 24, 48, 256, 512 },
      "WebFavicon" => new HashSet<int> { 16, 32, 48, 64 },
      "AllSizes" => new HashSet<int> { 16, 24, 32, 48, 64, 96, 128, 256, 512, 1024 },
      "Minimal" => new HashSet<int> { 48, 256 },
      _ => new HashSet<int> { 16, 24, 32, 48, 64, 96, 128, 256, 512 }
    };

    foreach (var opt in AvailableSizes)
    {
      opt.IsSelected = targetSizes.Contains(opt.Size);
    }
  }

  public void AddFilesFromPaths(IEnumerable<string> paths)
  {
    if (IsConverting) return;

    var validFiles = new List<string>();

    foreach (var path in paths)
    {
      if (File.Exists(path))
      {
        if (_conversionService.IsSupported(path))
        {
          validFiles.Add(path);
        }
      }
      else if (Directory.Exists(path))
      {
        try
        {
          var files = Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories)
              .Where(_conversionService.IsSupported);
          validFiles.AddRange(files);
        }
        catch
        {
          // Ignore inaccessible subdirectories
        }
      }
    }

    if (validFiles.Count == 0)
    {
      if (Items.Count == 0)
      {
        StatusMessage = "No supported image files found.";
      }
      return;
    }

    var existingPaths = new HashSet<string>(Items.Select(i => i.InputPath), StringComparer.OrdinalIgnoreCase);
    ConversionItem? latestAdded = null;

    foreach (var file in validFiles)
    {
      if (!existingPaths.Contains(file))
      {
        var item = new ConversionItem(file);
        Items.Add(item);
        existingPaths.Add(file);
        latestAdded = item;

        // Asynchronously inspect dimensions and preview image
        _ = Task.Run(async () =>
        {
          var inspection = await _conversionService.InspectImageAsync(file);
          void Apply()
          {
            item.OriginalWidth = inspection.Width;
            item.OriginalHeight = inspection.Height;
            item.PreviewImage = inspection.Preview;
            item.IsAnalyzed = true;
          }

          if (Application.Current?.Dispatcher != null)
          {
            Application.Current.Dispatcher.Invoke(Apply);
          }
          else
          {
            Apply();
          }
        });
      }
    }

    // Reaction rule:
    // 1. Display the info if there was only one queue
    // 2. Display the latest added item info if there were multiple queue
    if (latestAdded != null)
    {
      SelectedItem = latestAdded;
    }
    else if (SelectedItem == null && Items.Count > 0)
    {
      SelectedItem = Items.Last();
    }

    StatusMessage = $"{Items.Count} item(s) in queue";
    UpdateCounts();
  }

  private void BrowseFiles()
  {
    var dlg = new OpenFileDialog
    {
      Title = "Select Image Files to Convert",
      Multiselect = true,
      Filter = "All Supported Images|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.svg;*.bmp;*.tiff|" +
                 "PNG Images (*.png)|*.png|" +
                 "JPEG Images (*.jpg;*.jpeg)|*.jpg;*.jpeg|" +
                 "GIF Images (*.gif)|*.gif|" +
                 "WebP Images (*.webp)|*.webp|" +
                 "SVG Vector Images (*.svg)|*.svg|" +
                 "All Files (*.*)|*.*"
    };

    if (dlg.ShowDialog() == true)
    {
      AddFilesFromPaths(dlg.FileNames);
    }
  }

  private void BrowseFolder()
  {
    var dlg = new OpenFolderDialog
    {
      Title = "Select Folder Containing Images"
    };

    if (dlg.ShowDialog() == true)
    {
      AddFilesFromPaths(new[] { dlg.FolderName });
    }
  }

  private void SelectCustomFolder()
  {
    var dlg = new OpenFolderDialog
    {
      Title = "Select Destination Folder for .ICO Files"
    };

    if (dlg.ShowDialog() == true)
    {
      CustomOutputFolder = dlg.FolderName;
      DestinationMode = OutputDestinationMode.CustomFolder;
    }
  }

  private async Task ConvertAllAsync()
  {
    var itemsToConvert = Items.Where(i => i.Status != ConversionStatus.Success).ToList();
    if (itemsToConvert.Count == 0)
    {
      itemsToConvert = Items.ToList();
    }

    if (itemsToConvert.Count == 0) return;

    IsConverting = true;
    _cts = new CancellationTokenSource();
    var token = _cts.Token;

    var settings = new ConversionSettings
    {
      SelectedSizes = Array.Empty<int>(), // Use item-specific CalculatedSizes based on algorithm
      AspectRatioMode = AspectRatioMode,
      DestinationMode = DestinationMode,
      PackagingMode = PackagingMode,
      CustomOutputFolder = CustomOutputFolder,
      OverwriteExisting = true
    };

    int total = itemsToConvert.Count;
    int current = 0;
    int success = 0;
    int failed = 0;

    StatusMessage = $"Starting conversion of {total} image(s)...";
    ProgressPercentage = 0;

    try
    {
      foreach (var item in itemsToConvert)
      {
        if (token.IsCancellationRequested) break;

        item.Status = ConversionStatus.Processing;
        item.ErrorMessage = null;

        var result = await _conversionService.ConvertToIcoAsync(item, settings, token);

        if (result.Success)
        {
          item.Status = ConversionStatus.Success;
          item.OutputPath = result.OutputPath;
          success++;
        }
        else
        {
          item.Status = ConversionStatus.Failed;
          item.ErrorMessage = result.ErrorMessage;
          failed++;
        }

        current++;
        ProgressPercentage = (double)current / total * 100.0;
        CompletedCount = current;
        SuccessCount = success;
        FailedCount = failed;
        StatusMessage = $"Processed {current} of {total} images ({success} succeeded, {failed} failed)";
      }

      if (!token.IsCancellationRequested)
      {
        var failedList = itemsToConvert
            .Where(i => i.Status == ConversionStatus.Failed)
            .Select(i => new FailedFileInfo(
                Path.GetFileName(i.InputPath),
                i.InputPath,
                string.IsNullOrWhiteSpace(i.ErrorMessage) ? "Conversion failed" : i.ErrorMessage))
            .ToList();

        // Remove only the items that succeeded from the queue.
        // Files that failed to convert are retained in the queue so the user can easily try again.
        var successfulItems = Items.Where(i => i.Status == ConversionStatus.Success).ToList();
        foreach (var item in successfulItems)
        {
          Items.Remove(item);
        }

        if (SelectedItem != null && !Items.Contains(SelectedItem))
        {
          SelectedItem = Items.LastOrDefault();
        }

        StatusMessage = failed > 0
            ? $"Conversion complete: {success} succeeded, {failed} failed (retained in queue)."
            : $"All {success} image(s) converted successfully. Queue cleared.";

        string? destFolder = null;
        if (DestinationMode == OutputDestinationMode.CustomFolder && !string.IsNullOrWhiteSpace(CustomOutputFolder))
        {
          destFolder = CustomOutputFolder;
        }
        else if (itemsToConvert.FirstOrDefault(i => !string.IsNullOrEmpty(i.OutputPath)) is { } itemWithOut)
        {
          destFolder = Path.GetDirectoryName(itemWithOut.OutputPath);
        }

        var summary = new ConversionSummary(total, success, failed, failedList, destFolder);
        ConversionCompleted?.Invoke(this, summary);
      }
      else
      {
        var successfulItems = Items.Where(i => i.Status == ConversionStatus.Success).ToList();
        foreach (var item in successfulItems)
        {
          Items.Remove(item);
        }

        if (SelectedItem != null && !Items.Contains(SelectedItem))
        {
          SelectedItem = Items.LastOrDefault();
        }

        StatusMessage = $"Conversion cancelled. {success} succeeded, {failed} failed.";
      }
    }
    catch (OperationCanceledException)
    {
      StatusMessage = "Conversion cancelled.";
    }
    finally
    {
      IsConverting = false;
      _cts?.Dispose();
      _cts = null;
      UpdateCounts();
    }
  }

  private void CancelConversion()
  {
    _cts?.Cancel();
    StatusMessage = "Cancelling conversion...";
  }

  private static void OpenInExplorer(string path)
  {
    try
    {
      if (File.Exists(path))
      {
        Process.Start("explorer.exe", $"/select,\"{path}\"");
      }
      else if (Directory.Exists(path))
      {
        Process.Start("explorer.exe", $"\"{path}\"");
      }
    }
    catch (Exception ex)
    {
      MessageBox.Show($"Could not open Explorer: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
    }
  }

  private void UpdateCounts()
  {
    CompletedCount = Items.Count(i => i.Status == ConversionStatus.Success || i.Status == ConversionStatus.Failed);
    SuccessCount = Items.Count(i => i.Status == ConversionStatus.Success);
    FailedCount = Items.Count(i => i.Status == ConversionStatus.Failed);
    OnPropertyChanged(nameof(ItemCount));
    OnPropertyChanged(nameof(CanConvert));
    OnPropertyChanged(nameof(HasActiveItem));
  }

  public event PropertyChangedEventHandler? PropertyChanged;
  protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
  {
    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
  }
}
