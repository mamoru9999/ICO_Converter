using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using IcoConverter.App.Models;

namespace IcoConverter.App;

public partial class NotificationDialog : Window
{
  private readonly string? _destinationFolder;

  public NotificationDialog(ConversionSummary summary)
  {
    InitializeComponent();

    _destinationFolder = summary.DestinationFolder;

    SuccessCountText.Text = $"{summary.SuccessCount} Succeeded";
    FailedCountText.Text = $"{summary.FailedCount} Failed";

    if (summary.FailedCount == 0)
    {
      // 100% Success
      Title = "Conversion Complete";
      TitleTextBlock.Text = "Conversion Successful!";
      MessageTextBlock.Text = summary.SuccessCount == 1
          ? "The image was converted to ICO format successfully."
          : $"All {summary.SuccessCount} images were converted to ICO format successfully.";

      IconBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
      IconBadgePath.Data = Geometry.Parse("M9 16.2L4.8 12l-1.4 1.4L9 19 21 7l-1.4-1.4L9 16.2z");

      FailedPill.Visibility = Visibility.Collapsed;
      FailedFilesSection.Visibility = Visibility.Collapsed;
      QueueRetentionNote.Visibility = Visibility.Collapsed;
    }
    else if (summary.SuccessCount == 0)
    {
      // 100% Failed
      Title = "Conversion Failed";
      TitleTextBlock.Text = "Conversion Failed";
      MessageTextBlock.Text = summary.FailedCount == 1
          ? "The image failed to convert. Check the error details below."
          : $"All {summary.FailedCount} images failed to convert. Check the error details below.";

      IconBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));
      IconBadgePath.Data = Geometry.Parse("M19 6.41L17.59 5 12 10.59 6.41 5 5 6.41 10.59 12 5 17.59 6.41 19 12 13.41 17.59 19 19 17.59 13.41 12 19 6.41z");

      SuccessPill.Visibility = Visibility.Collapsed;
      FailedFilesSection.Visibility = Visibility.Visible;
      FailedItemsList.ItemsSource = summary.FailedFiles;
      QueueRetentionNote.Visibility = Visibility.Visible;
    }
    else
    {
      // Partial Failure
      Title = "Conversion Finished with Issues";
      TitleTextBlock.Text = "Conversion Completed with Errors";
      MessageTextBlock.Text = $"{summary.SuccessCount} succeeded, but {summary.FailedCount} file(s) encountered errors.";

      IconBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B"));
      IconBadgePath.Data = Geometry.Parse("M1 21h22L12 2 1 21zm12-3h-2v-2h2v2zm0-4h-2v-4h2v4z");

      SuccessPill.Visibility = Visibility.Visible;
      FailedPill.Visibility = Visibility.Visible;
      FailedFilesSection.Visibility = Visibility.Visible;
      FailedItemsList.ItemsSource = summary.FailedFiles;
      QueueRetentionNote.Visibility = Visibility.Visible;
    }

    if (!string.IsNullOrWhiteSpace(_destinationFolder) && Directory.Exists(_destinationFolder))
    {
      OpenFolderButton.Visibility = Visibility.Visible;
    }
  }

  private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
  {
    if (!string.IsNullOrWhiteSpace(_destinationFolder) && Directory.Exists(_destinationFolder))
    {
      try
      {
        Process.Start("explorer.exe", $"\"{_destinationFolder}\"");
      }
      catch (Exception ex)
      {
        MessageBox.Show($"Could not open folder: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
      }
    }
  }

  private void OkButton_Click(object sender, RoutedEventArgs e)
  {
    DialogResult = true;
    Close();
  }
}
