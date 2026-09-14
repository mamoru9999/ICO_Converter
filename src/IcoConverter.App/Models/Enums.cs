namespace IcoConverter.App.Models;

public enum ConversionStatus
{
    Pending,
    Processing,
    Success,
    Failed
}

public enum AspectRatioMode
{
    /// <summary>
    /// Keep aspect ratio and center in a square frame with transparent padding.
    /// Recommended for icons to prevent distortion.
    /// </summary>
    FitPad,

    /// <summary>
    /// Crop excess edges to fill the square frame.
    /// </summary>
    CenterCrop,

    /// <summary>
    /// Force resize to square, stretching if necessary.
    /// </summary>
    Stretch
}

public enum OutputDestinationMode
{
    /// <summary>
    /// Save .ico in the same directory as the source image.
    /// </summary>
    SameAsSource,

    /// <summary>
    /// Save all .ico files to a user-specified folder.
    /// </summary>
    CustomFolder
}

public enum PackagingMode
{
    /// <summary>
    /// A single .ico file containing all selected resolutions (Standard Windows ICO).
    /// </summary>
    SingleMultiSizeIco,

    /// <summary>
    /// Multiple .ico files, one for each selected resolution (e.g. image_32x32.ico).
    /// </summary>
    SeparateIcoPerSize
}
