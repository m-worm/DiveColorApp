# DiveColorApp — Underwater Photo Color Correction

A cross-platform desktop and WebAssembly application for correcting the color balance of underwater photographs. Built with Avalonia 12 and FluentAvaloniaUI 3 on the AppTemplate base.

**Author:** Matthew Wormington  
**Version:** 1.0.0 — 13 May 2026  
**License:** MIT — see [LICENSE](LICENSE)

---

## AI Disclosure

This project was developed using **vibe coding** with [Claude Code](https://claude.ai/claude-code) (Anthropic, claude-sonnet-4-6). AI assistance was used throughout: project architecture, all source code, compatibility research and debugging, and this documentation.

All code was verified to build without errors and all 14 unit tests confirmed passing by the author. The author takes full responsibility for the published content.

> This disclosure follows the transparency recommendations of the Nature Methods editorial *"Using AI responsibly in scientific publishing"* (Nature Methods 23, 271, 2026; https://doi.org/10.1038/s41592-026-03020-1), which requires disclosure of AI tools used, the model/version, the scope of use, and confirmation that all AI-assisted content has been validated by the author.

---

## Features

### Editor Page

- **Before / After split-view slider** — drag a divider to compare original and processed images side by side
- **Auto-analyze** — one-click analysis suggests starting parameters based on image color statistics
- **Manual tone controls** — Exposure, Contrast, Highlights, Shadows
- **Manual color controls** — Temperature, Tint, Saturation, Vibrance
- **Manual detail controls** — Sharpness, Noise Reduction
- **Underwater-specific controls** — Red Recovery, Blue Reduction, Green Reduction, Depth, Dehaze
- **DiveColor algorithm** — hue-shift + histogram normalization (Bech / Wortmann); apply with a configurable strength slider, clear at any time
- **Preset system** — save and load `.dcpreset` JSON files to share settings between images or sessions
- **Export** — save processed images as JPEG, PNG, or BMP
- **Processing time** displayed in the status bar

### Batch Page

- **Multi-file selection** — add any number of JPEG / PNG / BMP files
- **Per-file status** — Queued, Processing, Done, Error, Skipped shown with color-coded icons
- **Load preset** — apply Editor presets to all batch files
- **Output folder** — configurable destination with file prefix / suffix naming
- **Output format** — JPEG (with quality slider), PNG, or BMP
- **Multi-core processing** — configurable parallelism (1 – CPU count)
- **Stop button** — graceful cancellation mid-batch

### Shared Processing Library

- Pure C# with `Parallel.For` for multi-core throughput on all per-pixel operations
- Multi-targets `net10.0` (Desktop) and `net10.0-browser` (WASM) — same library, no platform guards needed
- 14 unit tests covering `ImageProcessor` and `DiveColorProcessor`
- Sliders are debounced (250 ms) so processing only fires after the user stops dragging, keeping the UI fully responsive

---

## Technology Stack

| Layer | Package | Version |
|---|---|---|
| Runtime | .NET 10, C# 13 | 10.x |
| UI Framework | Avalonia | **12.0.0** (pinned — see [version notes](#version-compatibility)) |
| Fluent Controls | FluentAvaloniaUI | **3.0.0-preview2** |
| Icons | FluentIcons.Avalonia.Fluent | 2.0.325 |
| MVVM | CommunityToolkit.Mvvm | 8.4.0 |
| DI Container | Microsoft.Extensions.DependencyInjection | 10.0.7 |
| Logging | Microsoft.Extensions.Logging + NLog + NLog.Extensions.Logging | 10.0.7 / 6.1.3 |
| Image Processing | SkiaSharp | **3.119.3-preview.1.1** (must match Avalonia.Skia 12.0.0) |
| Settings Storage | System.IO.IsolatedStorage + System.Text.Json | built-in |
| Unit Tests | xunit + xunit.runner.visualstudio + Microsoft.NET.Test.Sdk | 2.9.2 / 2.8.2 / 17.11.1 |

---

## Getting Started

**Prerequisites:** .NET 10 SDK, Git

```bash
# Clone the repository
git clone https://github.com/mwormington/DiveColorApp.git
cd DiveColorApp

# Run on Desktop (Windows / macOS / Linux)
dotnet run --project DiveColorApp.Desktop/DiveColorApp.Desktop.csproj

# Run in browser (WASM)
dotnet run --project DiveColorApp.Browser/DiveColorApp.Browser.csproj
# Open http://localhost:5235/

# Run unit tests
dotnet test DiveColorApp.Tests/DiveColorApp.Tests.csproj
```

---

## Project Structure

```
DiveColorApp/
├── DiveColorApp.slnx
├── Directory.Packages.props              ← Central NuGet version management
├── DiveColorApp.Processing/              ← Shared library (net10.0 + net10.0-browser)
│   ├── Models/
│   │   ├── ProcessingParameters.cs       ← 15 adjustable properties + Clone/Reset
│   │   └── ProcessingPreset.cs           ← .dcpreset JSON model + DTOs
│   └── Services/
│       ├── ImageProcessor.cs             ← Core pipeline: tone/color/detail, preview, auto-analyze
│       ├── DiveColorProcessor.cs         ← Hue-shift + histogram normalization
│       └── PresetSerializer.cs           ← System.Text.Json load/save for .dcpreset files
├── DiveColorApp/                         ← Shared UI project
│   ├── Assets/
│   │   ├── dive-color-app.ico
│   │   └── nlog.config                  ← File logging, 30-day rolling archive
│   ├── Controls/
│   │   └── ImageComparisonView.cs        ← Draggable before/after split control
│   ├── Models/
│   │   ├── AppSettings.cs
│   │   └── SavedWindowState.cs
│   ├── ViewModels/
│   │   ├── Base/ViewModelBase.cs
│   │   ├── Base/PageViewModelBase.cs
│   │   ├── MainViewModel.cs
│   │   ├── EditorViewModel.cs            ← Full processing pipeline + timing
│   │   ├── BatchViewModel.cs             ← Parallel.ForEachAsync + CancellationToken
│   │   ├── BatchFileItem.cs              ← Per-file status model
│   │   ├── BatchConverters.cs            ← Status icon/color/visibility converters
│   │   └── SettingsViewModel.cs
│   ├── Views/
│   │   ├── MainWindow.axaml
│   │   ├── MainView.axaml                ← FANavigationView shell
│   │   ├── EditorView.axaml              ← Split-view + control panels
│   │   ├── BatchView.axaml               ← File list + settings panel
│   │   └── SettingsView.axaml
│   ├── Services/                         ← Navigation, Settings, Theme, WindowState
│   ├── App.axaml
│   ├── App.axaml.cs                      ← DI host + NLog + exception handlers
│   └── ViewLocator.cs
├── DiveColorApp.Desktop/                 ← WinExe, net10.0
├── DiveColorApp.Browser/                 ← WASM, net10.0-browser
│   ├── wwwroot/                          ← Static web assets (index.html, main.js, app.css)
│   └── Properties/launchSettings.json
└── DiveColorApp.Tests/                   ← xUnit, 14 tests
    ├── ImageProcessorTests.cs
    └── DiveColorProcessorTests.cs
```

---

## Architecture

### Processing Pipeline

The `DiveColorApp.Processing` library is the core of the application. Each processor is a static class with a `Process` method:

```
Load image (SKBitmap)
    │
    ▼
DiveColorProcessor.Process()    ← optional; hue-shift + histogram normalization
    │
    ▼
ImageProcessor.Process()        ← always runs; tone/color/detail adjustments
    │
    ▼
Save / display result
```

All per-pixel loops use `Parallel.For`. Batch jobs use `Parallel.ForEachAsync` with a user-configurable `MaxDegreeOfParallelism`. Slider changes in the Editor are debounced (250 ms `DispatcherTimer`) so processing only starts after the user stops dragging.

### Algorithm

**DiveColor** (hue-shift + histogram normalization)  
Based on the JavaScript implementation by Nikolaj Bech, itself derived from the algorithm described by Per-Erik Forssén (Linköping University). The approach applies a rotation in RGB color space to shift the dominant blue-green hue, followed by per-channel histogram stretching to restore full tonal range. The strength of the correction is user-adjustable (0–100 %).

### MVVM Navigation

Navigation is ViewModel-switching — the recommended pattern for Avalonia MVVM apps:

```csharp
public interface INavigationService
{
    event Action<PageViewModelBase>? Navigated;
    void Navigate<TPage>() where TPage : PageViewModelBase;
}

nav.Navigated += vm => CurrentPage = vm;

// ContentControl in MainView.axaml resolves the view via DataTemplates
<ContentControl Content="{Binding CurrentPage}" />
```

`ViewLocator` maps `EditorViewModel` → `EditorView` by naming convention. All page ViewModels are singletons — state is preserved across navigation.

### Preset Format

Presets are saved as `.dcpreset` JSON files containing two sections: `ImageProcessing` and `DiveColor`. Each section carries the full parameter snapshot so the same preset file can be loaded in both the Editor and the Batch page.

---

## Version Compatibility

> **Critical:** Do not upgrade Avalonia or FluentAvaloniaUI without reading this section.

### FA Version Chain

| FluentAvaloniaUI | Targets Avalonia | Notes |
|---|---|---|
| 2.5.x | 11.3.12 | FA 2.x — control names without prefix |
| 3.0.0-preview2 | **12.0.0 only** | FA 3.x — all controls renamed with `FA` prefix |

### Why Avalonia is pinned to 12.0.0

FA 3.0-preview2 internally references `Avalonia.Controls.Chrome.TitleBar`, which was reorganized between Avalonia 12.0.0 and 12.0.2. Running FA 3.0-preview2 against Avalonia 12.0.2 causes a runtime `MissingMemberException` at startup. Do not change this line in `Directory.Packages.props`:

```xml
<PackageVersion Include="Avalonia" Version="12.0.0" />
```

### SkiaSharp version constraint

Avalonia.Skia 12.0.0 requires SkiaSharp `>= 3.119.3-preview.1.1`. Specifying an older version triggers NuGet error `NU1605` (detected package downgrade). The `Directory.Packages.props` pins to `3.119.3-preview.1.1` to satisfy this constraint.

### FA 3.0 API Changes (from 2.x)

All FluentAvalonia controls gained the `FA` prefix in v3:

| v2 (Avalonia 11) | v3 (Avalonia 12) |
|---|---|
| `NavigationView` | `FANavigationView` |
| `NavigationViewItem` | `FANavigationViewItem` |
| `SymbolIconSource` | `FASymbolIconSource` |
| `Symbol` | `FASymbol` |
| `ContentDialog` | `FAContentDialog` |

XAML namespace: `xmlns:ui="using:FluentAvalonia.UI.Controls"`

---

## Known XAML Workarounds

### FluentAvaloniaTheme — class instance, not StyleInclude

`StyleInclude` URIs do not work for this package. Instantiate the class directly:

```xml
<Application.Styles>
    <fav:FluentAvaloniaTheme xmlns:fav="using:FluentAvalonia.Styling" />
</Application.Styles>
```

### Icons set in code-behind, not XAML

The XAML compiler cannot resolve `FASymbolIconSource` as a property value inside `FANavigationViewItem`. Set icons in the `Loaded` handler:

```csharp
private void OnLoaded(object? sender, RoutedEventArgs e)
{
    NavEditor.IconSource   = new FASymbolIconSource { Symbol = FASymbol.ImageEdit };
    NavBatch.IconSource    = new FASymbolIconSource { Symbol = FASymbol.BulletList };
    NavSettings.IconSource = new FASymbolIconSource { Symbol = FASymbol.Settings };
}
```

### SelectionChanged subscribed in code-behind

Avalonia's compiled XAML treats `SelectionChanged="Handler"` as a property assignment, not event wiring. Subscribe in code-behind.

---

## References

### Underwater Color Correction Algorithm

- **Hue-shift + histogram normalization (JavaScript)** — Nikolaj Bech  
  https://github.com/nikolajbech/underwater-image-color-correction  
  Practical real-time color correction using hue rotation and per-channel histogram stretching; the algorithm implemented by the Dive Color Corrector project:  
  https://github.com/bornfree/dive-color-corrector

### Avalonia

- **Official Docs** — https://docs.avaloniaui.net/
- **Avalonia GitHub** — https://github.com/AvaloniaUI/Avalonia
- **IsolatedStorage on WASM** — supported via the browser's IndexedDB backend; same API as Desktop

### FluentAvalonia

- **FluentAvaloniaUI GitHub** — https://github.com/amwx/FluentAvalonia
- **FA v3 Migration Notes** — See the GitHub releases page; v3 targets Avalonia 12 and renames all controls with the `FA` prefix
- **FA NuGet** — https://www.nuget.org/packages/FluentAvaloniaUI

### Image Processing Library

- **SkiaSharp** — https://github.com/mono/SkiaSharp

### Learning Resources

- **The Avalonia Book** (Wiesław Soltes) — https://wieslawsoltes.github.io/AvaloniaBook/  
  Comprehensive free online book covering Avalonia architecture, controls, MVVM patterns, styling, and cross-platform considerations.
- **CommunityToolkit.Mvvm Docs** — https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/
- **NLog Configuration Reference** — https://nlog-project.org/config/

---

## Suggestions for Further Improvements

### Image Processing

1. **Histogram equalisation per-channel** — extend `ImageProcessor` with a CLAHE (Contrast-Limited Adaptive Histogram Equalisation) pass using SkiaSharp's color matrix API; especially effective for hazy green-water images.
2. **White-balance picker** — let the user click a neutral grey area on the before image; the RGB ratios at that point seed the Temperature and Tint sliders automatically.
3. **Crop and straighten** — add an interactive crop overlay to `ImageComparisonView` and a straighten slider (image rotation with auto-crop to avoid black edges).
4. **RAW file support** — integrate `LibRaw` (via P/Invoke or a NuGet wrapper) to open `.CR3`, `.ARW`, `.DNG` etc. directly, preserving the full bit-depth before any tone curve is applied.

### Batch Page

5. **Recursive folder input** — add an "Add Folder…" button that enqueues all JPEG/PNG/BMP files in a chosen directory tree, optionally replicating the subfolder structure in the output.
6. **Per-file preview thumbnails** — render a small 64×64 thumbnail in the list after processing completes so the user can spot colour-cast outliers without opening each file.
7. **CSV / JSON export report** — after a batch run, write a summary file (file name, status, elapsed time, error message) to the output folder for archival records.

### Editor UX

8. **Undo / redo stack** — maintain a bounded `Stack<ProcessingParameters>` and wire `Ctrl+Z` / `Ctrl+Y`; the current Reset only goes back to defaults, not to previous slider positions.
9. **Zoom and pan** — add scroll-to-zoom and middle-click-drag to `ImageComparisonView` so users can inspect fine detail (sharpness, noise) at pixel level before exporting.
10. **Comparison modes** — complement the vertical split slider with a "toggle" (instant before/after) and an "overlay blend" mode where opacity varies with the slider position.

### Preset System

11. **Recent presets list** — persist the last five `.dcpreset` paths in `AppSettings` and show them as a submenu under _Presets_, eliminating the file dialog for frequently used setups.
12. **Preset thumbnails** — store a base64-encoded 128×128 PNG inside the `.dcpreset` JSON when saving, so a future file-picker dialog can show visual previews.

### Infrastructure

13. **Upgrade to FluentAvaloniaUI stable** — track the FA 3.x stable release once it drops; the current `3.0.0-preview2` pin will need `Directory.Packages.props` updated and any renamed APIs resolved.
14. **Additional unit tests** — cover `PresetSerializer` round-trip (save → load → compare), the debounce timer in `EditorViewModel` (mock `DispatcherTimer`), and batch cancellation mid-run.
15. **macOS / Linux CI** — add a GitHub Actions workflow that builds and tests on `ubuntu-latest` and `macos-latest` to catch platform-specific SkiaSharp or file-path issues early.
