using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using IcoConverter.App.Models;
using IcoConverter.App.Services;
using Microsoft.Win32;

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
    private string _statusMessage = "Ready for conversion";
    private int _completedCount;
    private int _successCount;
    private int _failedCount;

    public ObservableCollection<ConversionItem> Items { get; } = new();
    public ObservableCollection<IconSizeOption> AvailableSizes { get; } = new();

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

    private string? _lastOutputFolder;
    public string? LastOutputFolder
    {
        get => _lastOutputFolder;
        set
        {
            if (_lastOutputFolder != value)
            {
                _lastOutputFolder = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasLastOutputFolder));
            }
        }
    }

    public bool HasLastOutputFolder => !string.IsNullOrEmpty(LastOutputFolder) && !IsConverting;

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
                OnPropertyChanged(nameof(HasLastOutputFolder));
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
    public ICommand OpenLastOutputFolderCommand { get; }
    public ICommand ApplyPresetCommand { get; }

    public MainViewModel(IImageConversionService conversionService)
    {
        _conversionService = conversionService;

        // Initialize standard icon resolutions (16 and 32 removed, 512 added)
        AvailableSizes.Add(new IconSizeOption(24, "Windows Explorer Small", isSelected: true));
        AvailableSizes.Add(new IconSizeOption(48, "Windows Medium Icon", isSelected: true));
        AvailableSizes.Add(new IconSizeOption(64, "High DPI / Large Icon", isSelected: true));
        AvailableSizes.Add(new IconSizeOption(128, "Extra Large Icon", isSelected: true));
        AvailableSizes.Add(new IconSizeOption(256, "Jumbo Icon (PNG Compressed)", isSelected: true));
        AvailableSizes.Add(new IconSizeOption(512, "Ultra High-Res / Modern Icon", isSelected: true));

        // Initialize commands
        AddFilesCommand = new RelayCommand(BrowseFiles, () => !IsConverting);
        AddFolderCommand = new RelayCommand(BrowseFolder, () => !IsConverting);
        SelectCustomFolderCommand = new RelayCommand(SelectCustomFolder, () => !IsConverting);
        RemoveItemCommand = new RelayCommand(param =>
        {
            if (param is ConversionItem item)
            {
                Items.Remove(item);
                UpdateCounts();
            }
        }, param => !IsConverting && param is ConversionItem);
        ClearAllCommand = new RelayCommand(() =>
        {
            Items.Clear();
            UpdateCounts();
            StatusMessage = "Queue cleared";
        }, () => !IsConverting && Items.Count > 0);

        ClearCompletedCommand = new RelayCommand(() =>
        {
            var completed = Items.Where(i => i.Status == ConversionStatus.Success).ToList();
            foreach (var item in completed)
            {
                Items.Remove(item);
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
        OpenLastOutputFolderCommand = new RelayCommand(() =>
        {
            if (!string.IsNullOrEmpty(LastOutputFolder))
            {
                OpenInExplorer(LastOutputFolder);
            }
        }, () => HasLastOutputFolder);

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
            UpdateCounts();
        };
    }

    public void ApplyPreset(string preset)
    {
        var targetSizes = preset switch
        {
            "WindowsStandard" => new HashSet<int> { 24, 48, 256, 512 },
            "WebFavicon" => new HashSet<int> { 48, 64 },
            "AllSizes" => new HashSet<int> { 24, 48, 64, 128, 256, 512 },
            "Minimal" => new HashSet<int> { 48, 256 },
            _ => new HashSet<int> { 24, 48, 256, 512 }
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

        foreach (var file in validFiles)
        {
            if (!existingPaths.Contains(file))
            {
                var item = new ConversionItem(file);
                Items.Add(item);
                existingPaths.Add(file);

                // Asynchronously inspect dimensions and preview image
                _ = Task.Run(async () =>
                {
                    var inspection = await _conversionService.InspectImageAsync(file);
                    if (Application.Current?.Dispatcher != null)
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            item.OriginalWidth = inspection.Width;
                            item.OriginalHeight = inspection.Height;
                            item.PreviewImage = inspection.Preview;
                            item.IsAnalyzed = true;
                        });
                    }
                    else
                    {
                        item.OriginalWidth = inspection.Width;
                        item.OriginalHeight = inspection.Height;
                        item.PreviewImage = inspection.Preview;
                        item.IsAnalyzed = true;
                    }
                });
            }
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
        var selectedSizes = AvailableSizes.Where(s => s.IsSelected).Select(s => s.Size).ToList();
        if (selectedSizes.Count == 0)
        {
            MessageBox.Show(
                "Please select at least one icon resolution (e.g. 32×32, 256×256) before converting.",
                "No Sizes Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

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
            SelectedSizes = selectedSizes,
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

            if (success > 0)
            {
                LastOutputFolder = settings.DestinationMode == OutputDestinationMode.CustomFolder && !string.IsNullOrWhiteSpace(settings.CustomOutputFolder)
                    ? settings.CustomOutputFolder
                    : (itemsToConvert.FirstOrDefault() != null ? Path.GetDirectoryName(itemsToConvert[0].InputPath) : null);
            }

            if (!token.IsCancellationRequested)
            {
                // Clean up the list, removing successful items so only failed items remain
                var successfulItems = Items.Where(i => i.Status == ConversionStatus.Success).ToList();
                foreach (var item in successfulItems)
                {
                    Items.Remove(item);
                }

                StatusMessage = failed > 0
                    ? $"Conversion complete: {success} succeeded, {failed} failed (retained in queue)."
                    : $"All {success} image(s) converted successfully. Queue cleared.";
            }
            else
            {
                // If cancelled, clean up items that already succeeded
                var successfulItems = Items.Where(i => i.Status == ConversionStatus.Success).ToList();
                foreach (var item in successfulItems)
                {
                    Items.Remove(item);
                }

                StatusMessage = $"Conversion cancelled. {success} succeeded, {failed} failed.";
            }
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Conversion cancelled.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Conversion error: {ex.Message}";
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
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
