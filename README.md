# Windows ICO Converter

A high-performance Windows desktop application.
Using **ImageMagick** as main image convertion library.
Provides high-quality, multi-resolution Windows `.ico` files.

---

## ✨ Features

- **Multi-Format Input:**
  - **Core Formats:** PNG, JPG/JPEG, GIF
  - **Extended Formats:** WebP, SVG (crisp vector rasterization), BMP, TIFF
  - **Full Transparency Support:** 32-bit RGBA alpha channel is preserved across all output resolutions.


- **Multi-Resolution Windows Icons:**
  - Standard sizes:  24×24, 48×48, 64×64, 128×128, 256×256 and 512×512 (PNG-compressed Win10/Win11 standard).
  - Quick presets: "Windows Standard", "Web Favicon", "Minimal".
  - Quick presets: "All Sizes", "Windows Standard", "Web Favicon", "Minimal".


- **Aspect Ratio Control:**
  - **Fit & Pad (Transparent):** Keeps original graphic ratio without stretching, centered on a transparent square canvas.
  - **Center Crop:** Fills the square frame by cropping excess edges.
  - **Stretch:** Rescales image to fit the square.


- **Batch Processing & Drag-and-Drop:**
  - Drop individual files or entire folders.
  - Interactive hover preview overlay on image thumbnails.
  - Asynchronous background conversion with live progress bar and status pills.
  - "Open in Explorer" shortcut for completed files.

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

```
