namespace IcoConverter.App.Models;

public record FailedFileInfo(string FileName, string FilePath, string Reason);

public record ConversionSummary(
    int TotalCount,
    int SuccessCount,
    int FailedCount,
    IReadOnlyList<FailedFileInfo> FailedFiles,
    string? DestinationFolder = null
)
{
    public bool HasFailures => FailedCount > 0;
    public bool AllSucceeded => FailedCount == 0 && SuccessCount > 0;
    public bool AllFailed => SuccessCount == 0 && FailedCount > 0;
}
