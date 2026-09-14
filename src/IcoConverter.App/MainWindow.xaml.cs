using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using IcoConverter.App.Services;
using IcoConverter.App.ViewModels;

namespace IcoConverter.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly Brush _defaultDropZoneBorderBrush;
    private readonly Brush _highlightDropZoneBorderBrush;
    private readonly Brush _defaultDropZoneBg;
    private readonly Brush _highlightDropZoneBg;

    public MainWindow()
    {
        InitializeComponent();

        var conversionService = new MagickConversionService();
        _viewModel = new MainViewModel(conversionService);
        DataContext = _viewModel;

        _defaultDropZoneBorderBrush = (Brush)FindResource("BrushBorder");
        _highlightDropZoneBorderBrush = (Brush)FindResource("BrushAccent");
        _defaultDropZoneBg = (Brush)FindResource("BrushBgDropZone");
        _highlightDropZoneBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#172033"));
        _highlightDropZoneBg.Freeze();
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        if (_viewModel.IsConverting)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            DropZoneBorder.BorderBrush = _highlightDropZoneBorderBrush;
            DropZoneBorder.Background = _highlightDropZoneBg;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void Window_DragLeave(object sender, DragEventArgs e)
    {
        ResetDropZoneVisuals();
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        ResetDropZoneVisuals();

        if (_viewModel.IsConverting) return;

        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[]?)e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0)
            {
                _viewModel.AddFilesFromPaths(files);
            }
        }
    }

    private void DropZone_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_viewModel.IsConverting) return;

        if (e.ChangedButton == MouseButton.Left)
        {
            _viewModel.AddFilesCommand.Execute(null);
        }
    }

    private void ResetDropZoneVisuals()
    {
        DropZoneBorder.BorderBrush = _defaultDropZoneBorderBrush;
        DropZoneBorder.Background = _defaultDropZoneBg;
    }
}