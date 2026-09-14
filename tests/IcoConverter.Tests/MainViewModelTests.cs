using System.Windows.Media.Imaging;
using IcoConverter.App.Models;
using IcoConverter.App.Services;
using IcoConverter.App.ViewModels;

namespace IcoConverter.Tests;

public class MainViewModelTests
{
    private class MockConversionService : IImageConversionService
    {
        public IReadOnlyList<string> SupportedExtensions => new[] { ".png" };

        public Func<ConversionItem, ConversionResult>? OnConvert { get; set; }

        public bool IsSupported(string filePath) => filePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase);

        public Task<ImageInspectionResult> InspectImageAsync(string filePath, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ImageInspectionResult(100, 100, null));
        }

        public Task<ConversionResult> ConvertToIcoAsync(
            ConversionItem item,
            ConversionSettings settings,
            CancellationToken cancellationToken = default)
        {
            var result = OnConvert?.Invoke(item) ?? new ConversionResult(true, "output.ico", null);
            return Task.FromResult(result);
        }
    }

    [Fact]
    public async Task ConvertAll_WhenAllSucceed_CleansUpAllItemsFromQueue()
    {
        var mockService = new MockConversionService
        {
            OnConvert = item => new ConversionResult(true, item.InputPath + ".ico", null)
        };

        var vm = new MainViewModel(mockService);
        var item1 = new ConversionItem("file1.png");
        var item2 = new ConversionItem("file2.png");
        vm.Items.Add(item1);
        vm.Items.Add(item2);

        // Execute conversion command
        vm.ConvertAllCommand.Execute(null);

        // Wait for async command execution
        while (vm.IsConverting)
        {
            await Task.Delay(10);
        }

        // All successful items should be cleaned up
        Assert.Empty(vm.Items);
        Assert.Equal(0, vm.ItemCount);
        Assert.Contains("Queue cleared", vm.StatusMessage);
    }

    [Fact]
    public async Task ConvertAll_WhenSomeFail_KeepsOnlyFailedItemsInQueue()
    {
        var mockService = new MockConversionService
        {
            OnConvert = item =>
            {
                if (item.FileName == "fail.png")
                {
                    return new ConversionResult(false, null, "Corrupt file header");
                }
                return new ConversionResult(true, item.InputPath + ".ico", null);
            }
        };

        var vm = new MainViewModel(mockService);
        var successItem = new ConversionItem("success.png");
        var failedItem = new ConversionItem("fail.png");
        vm.Items.Add(successItem);
        vm.Items.Add(failedItem);

        // Execute conversion command
        vm.ConvertAllCommand.Execute(null);

        while (vm.IsConverting)
        {
            await Task.Delay(10);
        }

        // Only the failed item should remain in the queue
        Assert.Single(vm.Items);
        Assert.Equal("fail.png", vm.Items[0].FileName);
        Assert.Equal(ConversionStatus.Failed, vm.Items[0].Status);
        Assert.Equal("Corrupt file header", vm.Items[0].ErrorMessage);
        Assert.Contains("1 failed", vm.StatusMessage);
    }

    [Fact]
    public async Task ConvertAll_WhenSuccessful_SetsHasLastOutputFolderTrue()
    {
        var mockService = new MockConversionService
        {
            OnConvert = item => new ConversionResult(true, @"C:\Test\Out\icon.ico", null)
        };

        var vm = new MainViewModel(mockService);
        var item = new ConversionItem(@"C:\Test\In\file.png");
        vm.Items.Add(item);

        vm.ConvertAllCommand.Execute(null);
        while (vm.IsConverting)
        {
            await Task.Delay(10);
        }

        Assert.True(vm.HasLastOutputFolder);
        Assert.Equal(@"C:\Test\In", vm.LastOutputFolder);
    }

    [Fact]
    public void Commands_WhenConverting_AreDisabled()
    {
        var mockService = new MockConversionService();
        var vm = new MainViewModel(mockService);
        var item = new ConversionItem(@"C:\Test\file.png");
        vm.Items.Add(item);

        vm.IsConverting = true;

        Assert.False(vm.AddFilesCommand.CanExecute(null));
        Assert.False(vm.AddFolderCommand.CanExecute(null));
        Assert.False(vm.SelectCustomFolderCommand.CanExecute(null));
        Assert.False(vm.RemoveItemCommand.CanExecute(item));
        Assert.False(vm.ClearAllCommand.CanExecute(null));
        Assert.False(vm.CanConvert);
    }

    [Fact]
    public void ConversionItem_DimensionsText_WhenAnalyzedWithZero_ShowsUnknown()
    {
        var item = new ConversionItem(@"C:\Test\corrupt.png");
        Assert.Equal("Analyzing...", item.DimensionsText);

        item.IsAnalyzed = true;
        Assert.Equal("Unknown dimensions", item.DimensionsText);

        item.OriginalWidth = 128;
        item.OriginalHeight = 128;
        Assert.Equal("128 × 128 px", item.DimensionsText);
    }
}
