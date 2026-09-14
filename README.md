# Windows ICO Converter

A high-performance Windows desktop application built with **C# (.NET 9) and WPF** to convert images into high-quality, multi-resolution Windows `.ico` files.

---

## ✨ Features

- **Multi-Format Input:**
  - **Core Formats:** PNG, JPG/JPEG, GIF (animated or single-frame)
  - **Extended Formats:** WebP, SVG (crisp vector rasterization), BMP, TIFF
- **Full Transparency Support:** 32-bit RGBA alpha channel is preserved across all output resolutions.
- **Multi-Resolution Windows Icons:**
  - Standard sizes: 24×24, 48×48, 64×64, 128×128, 256×256 (PNG-compressed), and 512×512 (Ultra High-Res).
  - Quick presets: "Win Standard", "Web Favicon", "All Sizes", "Minimal".
  - Packaging options: Single multi-resolution `.ico` or separate `.ico` files grouped in a dedicated subfolder per image.
- **Aspect Ratio Control:**
  - **Fit & Pad (Transparent):** Keeps original graphic ratio without stretching, centered on a transparent square canvas.
  - **Center Crop:** Fills the square frame by cropping excess edges.
  - **Stretch:** Rescales image to fit the square.
- **Batch Processing & Drag-and-Drop:**
  - Drop individual files or entire folders.
  - Interactive hover preview overlay on image thumbnails.
  - Asynchronous background conversion with live progress bar and status pills.
  - Post-conversion queue cleanup displaying only failed items.
- **Modern Fluent Dark Design:**
  - Windows 11 Fluent dark styling, transparency checkerboard preview, responsive cards, and clean typography.

---

## 🚀 How to Run

### Development Mode
```powershell
dotnet run --project src/IcoConverter.App
```

### Run Tests
```powershell
dotnet test
```

### Publish Single Standalone Executable (No Runtime Needed)
```powershell
dotnet publish src/IcoConverter.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ./publish
```

---

## 📁 Project Structure

```
z:\Repos\ICO_Converter\
├── IcoConverter.slnx
├── src\
│   └── IcoConverter.App\
│       ├── IcoConverter.App.csproj
│       ├── App.xaml / App.xaml.cs
│       ├── MainWindow.xaml / MainWindow.xaml.cs
│       ├── Models\
│       │   ├── ConversionItem.cs
│       │   ├── ConversionSettings.cs
│       │   ├── Enums.cs
│       │   └── IconSizeOption.cs
│       ├── Services\
│       │   ├── IImageConversionService.cs
│       │   └── MagickConversionService.cs
│       ├── ViewModels\
│       │   ├── MainViewModel.cs
│       │   └── RelayCommand.cs
│       ├── Converters\
│       │   ├── ValueConverters.cs
│       │   └── EnumToBoolConverter.cs
│       └── Styles\
│           └── ModernTheme.xaml
└── tests\
    └── IcoConverter.Tests\
        ├── IcoConverter.Tests.csproj
        ├── ConversionServiceTests.cs
        └── MainViewModelTests.cs
```
