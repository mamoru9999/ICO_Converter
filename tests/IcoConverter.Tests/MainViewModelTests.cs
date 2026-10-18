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

    [Fact]
    public void Algorithm_ExampleA_300x200_Selects256AsMaxPreset()
    {
        var item = new ConversionItem("test.png");
        item.OriginalWidth = 300;
        item.OriginalHeight = 200;
        item.IsAnalyzed = true;

        Assert.Equal(300, item.ReferenceNumber);
        Assert.Equal(256, item.MaxPresetSize);
        Assert.Equal(ItemOutputMode.Multiple, item.OutputMode);
        Assert.Equal(new[] { 16, 24, 32, 48, 64, 96, 128, 256 }, item.CalculatedSizes);
        Assert.Equal("Multiple size: 16 × 16 ~ 256 × 256", item.BriefInfoText);

        // Switch to single mode
        item.ToggleOutputMode();
        Assert.Equal(ItemOutputMode.Single, item.OutputMode);
        Assert.Equal(new[] { 256 }, item.CalculatedSizes);
        Assert.Equal("Single size: 256 × 256", item.BriefInfoText);
    }

    [Fact]
    public void Algorithm_ExampleB_150x200_Selects128AsMaxPreset()
    {
        var item = new ConversionItem("test.png");
        item.OriginalWidth = 150;
        item.OriginalHeight = 200;
        item.IsAnalyzed = true;

        Assert.Equal(200, item.ReferenceNumber);
        Assert.Equal(128, item.MaxPresetSize);
        Assert.Equal(ItemOutputMode.Multiple, item.OutputMode);
        Assert.Equal(new[] { 16, 24, 32, 48, 64, 96, 128 }, item.CalculatedSizes);
        Assert.Equal("Multiple size: 16 × 16 ~ 128 × 128", item.BriefInfoText);

        // Switch to single mode
        item.ToggleOutputMode();
        Assert.Equal(ItemOutputMode.Single, item.OutputMode);
        Assert.Equal(new[] { 128 }, item.CalculatedSizes);
        Assert.Equal("Single size: 128 × 128", item.BriefInfoText);
    }

    [Fact]
    public void Algorithm_EdgeCases_Under16AndOver1024()
    {
        var smallItem = new ConversionItem("small.png") { OriginalWidth = 12, OriginalHeight = 12, IsAnalyzed = true };
        Assert.Equal(16, smallItem.MaxPresetSize);
        Assert.Equal(new[] { 16 }, smallItem.CalculatedSizes);

        var largeItem = new ConversionItem("large.png") { OriginalWidth = 1920, OriginalHeight = 1080, IsAnalyzed = true };
        Assert.Equal(1024, largeItem.MaxPresetSize);
        Assert.Equal(10, largeItem.CalculatedSizes.Count);
        Assert.Equal(1024, largeItem.CalculatedSizes.Last());
    }

    [Fact]
    public void Information_Reaction_FollowsRules()
    {
        var mockService = new MockConversionService();
        var vm = new MainViewModel(mockService);

        // First launch: no items, Information shows nothing
        Assert.Null(vm.SelectedItem);
        Assert.False(vm.HasActiveItem);

        // 1. One item added: display that item
        var item1 = new ConversionItem("item1.png") { OriginalWidth = 300, OriginalHeight = 200, IsAnalyzed = true };
        vm.Items.Add(item1);
        vm.SelectedItem = item1;
        Assert.Equal(item1, vm.SelectedItem);
        Assert.True(vm.HasActiveItem);
        Assert.True(item1.IsActive);

        // 2. Multiple items added: display the latest added item
        var item2 = new ConversionItem("item2.png") { OriginalWidth = 500, OriginalHeight = 500, IsAnalyzed = true };
        vm.Items.Add(item2);
        vm.SelectedItem = item2;
        Assert.Equal(item2, vm.SelectedItem);
        Assert.True(item2.IsActive);
        Assert.False(item1.IsActive);

        // 3. User clicks item1 or switches mode: displays active item
        vm.ToggleOutputModeCommand.Execute(item1);
        Assert.Equal(item1, vm.SelectedItem);
        Assert.True(item1.IsActive);
        Assert.False(item2.IsActive);
        Assert.Equal(ItemOutputMode.Single, item1.OutputMode);

        // 4. Remove all / cleared: Information shows nothing
        vm.ClearAllCommand.Execute(null);
        Assert.Null(vm.SelectedItem);
        Assert.False(vm.HasActiveItem);
        Assert.Empty(vm.Items);
    }
}
