namespace IcoConverter.App.Models;

public class ConversionSettings
{
    public IReadOnlyList<int> SelectedSizes { get; init; } = Array.Empty<int>();
    public AspectRatioMode AspectRatioMode { get; init; } = AspectRatioMode.FitPad;
    public OutputDestinationMode DestinationMode { get; init; } = OutputDestinationMode.SameAsSource;
    public PackagingMode PackagingMode { get; init; } = PackagingMode.SingleMultiSizeIco;
    public string? CustomOutputFolder { get; init; }
    public bool OverwriteExisting { get; init; } = true;
}
