using IcoConverter.App.Models;
using IcoConverter.App.Services;
using IcoConverter.App.ViewModels;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace IcoConverter.App;

public partial class MainWindow : Window
{
  private readonly MainViewModel _viewModel;
  private readonly Brush _defaultBorderBrush;
  private readonly Brush _highlightBorderBrush;

  public MainWindow()
  {
    InitializeComponent();

    // Adjust window height to fit comfortably within screen work area while showing settings fully
    var workArea = SystemParameters.WorkArea;
    if (workArea.Height > 0)
    {
      Height = Math.Min(840, Math.Max(660, workArea.Height - 60));
      Width = Math.Min(1200, Math.Max(960, workArea.Width - 60));
    }

    var conversionService = new MagickConversionService();
    _viewModel = new MainViewModel(conversionService);
    _viewModel.ConversionCompleted += OnConversionCompleted;
    DataContext = _viewModel;

    _defaultBorderBrush = (Brush)FindResource("BrushBorder");
    _highlightBorderBrush = (Brush)FindResource("BrushAccent");
  }

  private void OnConversionCompleted(object? sender, ConversionSummary summary)
  {
    if (Dispatcher.CheckAccess())
    {
      ShowNotificationDialog(summary);
    }
    else
    {
      Dispatcher.Invoke(() => ShowNotificationDialog(summary));
    }
  }

  private void ShowNotificationDialog(ConversionSummary summary)
  {
    var dialog = new NotificationDialog(summary)
    {
      Owner = this
    };
    dialog.ShowDialog();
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
      QueueBorder.BorderBrush = _highlightBorderBrush;
    }
    else
    {
      e.Effects = DragDropEffects.None;
    }
    e.Handled = true;
  }

  private void Window_DragLeave(object sender, DragEventArgs e)
  {
    QueueBorder.BorderBrush = _defaultBorderBrush;
  }

  private void Window_Drop(object sender, DragEventArgs e)
  {
    QueueBorder.BorderBrush = _defaultBorderBrush;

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

  private void EmptyState_MouseDown(object sender, MouseButtonEventArgs e)
  {
    if (_viewModel.IsConverting) return;

    if (e.ChangedButton == MouseButton.Left)
    {
      _viewModel.AddFilesCommand.Execute(null);
    }
  }

  private void QueueItem_MouseDown(object sender, MouseButtonEventArgs e)
  {
    if (sender is FrameworkElement fe && fe.DataContext is ConversionItem item)
    {
      _viewModel.SelectedItem = item;
    }
  }
}