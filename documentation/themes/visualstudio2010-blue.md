---
title: Visual Studio 2010 Blue Theme
layout: default
parent: Themes
nav_order: 3
description: "Classic Visual Studio 2010 Blue theme (textured navy workspace, blue-grey frames, gold active tabs) with full tab icon support."
---

# Visual Studio 2010 Blue Theme (`Type1Legacy`)

`VisualStudio2010BlueTheme` (shipped in `Dirkster.AvalonDock.Themes.Type1Legacy`) reproduces the classic Visual Studio 2010 "Blue" docking appearance: a textured navy workspace, blue-grey pane frames, warm gold active document tabs and tool window captions, crisp square-cornered (`CornerRadius="0"`) chrome with generous `4px` tab and `5px` title-bar padding, and full `IconSource` rendering on document and tool window tabs.

{: .note }
This theme was named `VS2010Theme` before **NTLDR2 Fork v5.1.0**. It was renamed with no compatibility alias. See [Breaking Changes]({{ site.baseurl }}{% link migration/breaking-changes.md %}) for the old-to-new mapping of the class, theme name, pack URIs, and resource keys.

---

## Installation

```bash
dotnet add package Dirkster.AvalonDock.Themes.Type1Legacy
```

| Property | Value |
|:---------|:------|
| **NuGet Package** | `Dirkster.AvalonDock.Themes.Type1Legacy` |
| **Assembly** | `AvalonDock.Themes.Type1Legacy` |
| **CLR Namespace** | `AvalonDock.Themes.Type1Legacy` |
| **Theme Class** | `VisualStudio2010BlueTheme` |
| **Theme Name** (`Theme.Name`, used by `ThemeManager.ApplyTheme`) | `VisualStudio2010-Blue` |
| **Document Tab Icons** | Supported (`IconSource` displayed directly in tab headers) |

---

## Usage

### XAML

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:avalonDock="https://github.com/NTLDR2/AvalonDock">

    <avalonDock:DockingManager x:Name="dockManager">
        <avalonDock:DockingManager.Theme>
            <avalonDock:VisualStudio2010BlueTheme />
        </avalonDock:DockingManager.Theme>

        <!-- Layout -->
    </avalonDock:DockingManager>
</Window>
```

### Code-Behind

```csharp
using AvalonDock.Themes.Type1Legacy;

dockManager.Theme = new VisualStudio2010BlueTheme();

// Or by name through a ThemeManager:
themeManager.ApplyTheme("VisualStudio2010-Blue");
```

---

## Pack URIs & Brush Customization

`VisualStudio2010BlueTheme` is a URI-based `Theme` backed by compiled XAML dictionaries inside `AvalonDock.Themes.Type1Legacy`:

| Pack URI | Description |
|:---------|:------------|
| `/AvalonDock.Themes.Type1Legacy;component/Themes/VisualStudio2010-Blue/Theme.xaml` | Complete theme dictionary returned by `VisualStudio2010BlueTheme.GetResourceUri()` |
| `/AvalonDock.Themes.Type1Legacy;component/Themes/VisualStudio2010-Blue/Brushes.xaml` | Textured `DrawingBrush`, `LinearGradientBrush`, and `SolidColorBrush` resources (`AvalonDock_ThemeVisualStudio2010Blue_BaseColor1`, etc.) |

To customize specific brushes while keeping the Visual Studio 2010 Blue chrome and tab icons, merge `/AvalonDock.Themes.Type1Legacy;component/Themes/VisualStudio2010-Blue/Theme.xaml` into your own `ResourceDictionary` and redefine the desired `AvalonDock_ThemeVisualStudio2010Blue_BaseColor*` string keys.

All brushes in this theme are frozen. To change a color, define a new brush under the same key instead of modifying the existing one.

---

## See Also

- [VS2013 Theme]({{ site.baseurl }}{% link themes/vs2013.md %}) — Visual Studio 2013 Dark, Light, and Blue themes (`Type2Hybrid`).
- [Themes Gallery]({{ site.baseurl }}{% link themes/index.md %}) — Compare all three theme category packages.