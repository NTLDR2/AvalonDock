---
title: "Tutorial: Styling & Theming"
layout: default
parent: Tutorials
nav_order: 3
description: "Build a WPF docking application with live switching across AvalonDock theme packages, persisted user theme preferences, and custom corporate themes."
---

# Tutorial: Styling & Theming

In this tutorial you will build a WPF application that switches live across AvalonDock theme packages (plus `GenericTheme`), synchronizes the host window chrome with light and dark themes, persists the user's selected theme across restarts, and adds both a XAML-based corporate theme and a runtime C# `DictionaryTheme` accent override.

---

## Prerequisites

Create a new WPF application and install `Dirkster.AvalonDock` along with the theme packages you want to offer:

```bash
dotnet new wpf -n AvalonDockThemeDemo
cd AvalonDockThemeDemo
# In AvalonDockThemeDemo.csproj, set <TargetFramework>net48</TargetFramework> and <LangVersion>12</LangVersion>

dotnet add package Dirkster.AvalonDock
dotnet add package Dirkster.AvalonDock.Themes.Type3New
dotnet add package Dirkster.AvalonDock.Themes.Type1Legacy
```

---

## Step 1: Review All Built-in Theme Classes

Across the three theme category packages (`Type3New`, `Type2Hybrid`, `Type1Legacy`) and `Dirkster.AvalonDock`, 18 ready-to-use `Theme` classes are available (this tutorial wires `VS2026DarkTheme`/`VS2026LightTheme` from `Themes.Type3New` plus the classic URI-based themes in `Themes.Type1Legacy` below; `Themes.Type3New` also includes `VS2026BlueTheme`, `VS2022*Theme`, and `VS2015*Theme`, and `Dirkster.AvalonDock.Themes.Type2Hybrid` provides `Vs2013*Theme`):

| Theme Class | CLR Namespace | NuGet Package | Palette |
|:------------|:--------------|:--------------|:--------|
| `VS2026DarkTheme` | `AvalonDock.Themes.Type3New` | `Dirkster.AvalonDock.Themes.Type3New` | Dark |
| `VS2026LightTheme` | `AvalonDock.Themes.Type3New` | `Dirkster.AvalonDock.Themes.Type3New` | Light |
| `VisualStudio2010BlueTheme` | `AvalonDock.Themes.Type1Legacy` | `Dirkster.AvalonDock.Themes.Type1Legacy` | Blue-Gray |
| `ExpressionDarkTheme` | `AvalonDock.Themes.Type1Legacy` | `Dirkster.AvalonDock.Themes.Type1Legacy` | Dark |
| `ExpressionLightTheme` | `AvalonDock.Themes.Type1Legacy` | `Dirkster.AvalonDock.Themes.Type1Legacy` | Light |
| `MetroTheme` | `AvalonDock.Themes.Type1Legacy` | `Dirkster.AvalonDock.Themes.Type1Legacy` | Light |
| `AeroTheme` | `AvalonDock.Themes.Type1Legacy` | `Dirkster.AvalonDock.Themes.Type1Legacy` | Light |
| `GenericTheme` | `AvalonDock.Themes.Type1Legacy` | `Dirkster.AvalonDock` *(built-in)* | System |

---

## Step 2: Create a Custom Corporate XAML Theme

Before building the theme selector, let's add a custom corporate theme (`CorporateTheme`) built on top of `Dirkster.AvalonDock.Themes.Type3New` VS 2022 templates using verified `AvalonDock.Themes.Type3New.Themes.ResourceKeys` overrides.

### `Themes/BrandOverrides.xaml`

Create a `Themes` folder and add `Themes/BrandOverrides.xaml` containing just your brand's colors and brushes:

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:options="http://schemas.microsoft.com/winfx/2006/xaml/presentation/options"
                    xmlns:avalonDockControls="clr-namespace:AvalonDock.Controls;assembly=AvalonDock"
                    xmlns:vsKeys="clr-namespace:AvalonDock.Themes.Type3New.Themes;assembly=AvalonDock.Themes.Type3New">

    <!-- Corporate Teal Accent -->
    <Color x:Key="{x:Static vsKeys:ResourceKeys.ControlAccentColorKey}">#FF009688</Color>
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.ControlAccentBrushKey}"
                     options:Freeze="True" Color="#FF009688" />

    <!-- Deep Slate Surfaces -->
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.Background}"
                     options:Freeze="True" Color="#FF141B22" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.TabBackground}"
                     options:Freeze="True" Color="#FF1B242E" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.PanelBorderBrush}"
                     options:Freeze="True" Color="#FF293645" />

    <!-- Active Document Tab & Tool Window Caption -->
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.DocumentWellTabSelectedActiveBackground}"
                     options:Freeze="True" Color="#FF009688" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.DocumentWellTabSelectedActiveText}"
                     options:Freeze="True" Color="#FFFFFFFF" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.ToolWindowCaptionActiveBackground}"
                     options:Freeze="True" Color="#FF009688" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.ToolWindowCaptionActiveText}"
                     options:Freeze="True" Color="#FFFFFFFF" />

    <!-- Hover & Drop Indicators -->
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.AutoHideTabHoveredBorder}"
                     options:Freeze="True" Color="#FF26A69A" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.AutoHideTabHoveredText}"
                     options:Freeze="True" Color="#FF26A69A" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.DockingButtonForegroundBrushKey}"
                     options:Freeze="True" Color="#FF009688" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.PreviewBoxBorderBrushKey}"
                     options:Freeze="True" Color="#FF009688" />
    <SolidColorBrush x:Key="{x:Static vsKeys:ResourceKeys.PreviewBoxBackgroundBrushKey}"
                     options:Freeze="True" Color="#44009688" />

    <!-- ToggleDockingManager Sidebar Button Foreground -->
    <SolidColorBrush x:Key="{x:Static avalonDockControls:ToggleDockButton.ForegroundBrushKey}"
                     options:Freeze="True" Color="#FFB0BEC5" />
</ResourceDictionary>
```

### `Themes/CorporateTheme.xaml`

Create `Themes/CorporateTheme.xaml` merging the VS 2022 `Generic.xaml` templates first and `BrandOverrides.xaml` last (in `MergedDictionaries`, later dictionaries override keys from earlier ones):

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <ResourceDictionary.MergedDictionaries>
        <ResourceDictionary Source="/AvalonDock.Themes.Type3New;component/Themes/VS2022/Generic.xaml" />
        <ResourceDictionary Source="/AvalonDockThemeDemo;component/Themes/BrandOverrides.xaml" />
    </ResourceDictionary.MergedDictionaries>
</ResourceDictionary>
```

### `Themes/CorporateTheme.cs`

```csharp
using System;
using AvalonDock.Themes;

namespace AvalonDockThemeDemo.Themes;

public sealed class CorporateTheme : Theme
{
    protected override string DefaultName => "Corporate Teal";

    public override Uri GetResourceUri()
    {
        return new Uri(
            "/AvalonDockThemeDemo;component/Themes/CorporateTheme.xaml",
            UriKind.Relative);
    }
}
```

---

## Step 3: Add a Dynamic C# Palette Theme (`DictionaryTheme`)

You can also create a custom accent theme purely in C# without writing an extra XAML file by subclassing `DictionaryTheme` on top of `VS2022DarkTheme`:

```csharp
using System.Windows;
using System.Windows.Media;
using AvalonDock.Themes;
using AvalonDock.Themes.Type3New;
using VsKeys = AvalonDock.Themes.Type3New.Themes.ResourceKeys;

namespace AvalonDockThemeDemo.Themes;

public sealed class NordFrostTheme : DictionaryTheme
{
    protected override string DefaultName => "Nord Frost";

    protected override ResourceDictionary CreateResourceDictionary()
    {
        var dict = new VS2022DarkTheme().ThemeResourceDictionary;

        var accent = Color.FromRgb(0x88, 0xC0, 0xD0);
        var accentBrush = Frozen(accent);
        var darkText = Frozen(Color.FromRgb(0x2E, 0x34, 0x40));

        dict[VsKeys.ControlAccentColorKey] = accent;
        dict[VsKeys.ControlAccentBrushKey] = accentBrush;
        dict[VsKeys.Background] = Frozen(Color.FromRgb(0x2E, 0x34, 0x40));
        dict[VsKeys.TabBackground] = Frozen(Color.FromRgb(0x3B, 0x42, 0x52));
        dict[VsKeys.PanelBorderBrush] = Frozen(Color.FromRgb(0x43, 0x4C, 0x5E));
        dict[VsKeys.DocumentWellTabSelectedActiveBackground] = accentBrush;
        dict[VsKeys.DocumentWellTabSelectedActiveText] = darkText;
        dict[VsKeys.ToolWindowCaptionActiveBackground] = accentBrush;
        dict[VsKeys.ToolWindowCaptionActiveText] = darkText;
        dict[VsKeys.DockingButtonForegroundBrushKey] = accentBrush;
        dict[VsKeys.PreviewBoxBorderBrushKey] = accentBrush;

        return dict;
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
```

---

## Step 4: Build the Theme Catalog and Persistence Model

Create `Models/ThemeOption.cs` to describe each selectable theme along with whether the surrounding application chrome should use dark or light colors:

```csharp
using System;
using System.Collections.Generic;
using AvalonDock.Themes;
using AvalonDock.Themes.Type1Legacy;
using AvalonDock.Themes.Type3New;
using AvalonDockThemeDemo.Themes;

namespace AvalonDockThemeDemo.Models;

public sealed record ThemeOption(
    string Id,
    string DisplayName,
    bool IsDark,
    Func<Theme> Factory)
{
    public static IReadOnlyList<ThemeOption> All { get; } = new ThemeOption[]
    {
        new("vs2026-dark",    "Visual Studio 2026 Dark",  IsDark: true,  () => new VS2026DarkTheme()),
        new("vs2026-light",   "Visual Studio 2026 Light", IsDark: false, () => new VS2026LightTheme()),
        new("vs2010-blue",    "Visual Studio 2010 Blue",  IsDark: false, () => new VisualStudio2010BlueTheme()),
        new("expr-dark",      "Expression Dark",          IsDark: true,  () => new ExpressionDarkTheme()),
        new("expr-light",     "Expression Light",         IsDark: false, () => new ExpressionLightTheme()),
        new("metro",          "Metro",                    IsDark: false, () => new MetroTheme()),
        new("aero",           "Aero",                     IsDark: false, () => new AeroTheme()),
        new("generic",        "Generic (System)",         IsDark: false, () => new GenericTheme()),
        new("corporate-teal", "Corporate Teal (XAML)",    IsDark: true,  () => new CorporateTheme()),
        new("nord-frost",     "Nord Frost (C#)",          IsDark: true,  () => new NordFrostTheme())
    };

    public override string ToString() => DisplayName;
}
```

Create `Services/UserSettingsService.cs` to persist the user's choice in `%LOCALAPPDATA%` using standard XML (`System.Xml.Linq`):

```csharp
using System;
using System.IO;
using System.Xml.Linq;

namespace AvalonDockThemeDemo.Services;

public sealed class UserSettings
{
    public string ThemeId { get; set; } = "vs2026-dark";
}

public static class UserSettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AvalonDockThemeDemo",
        "settings.xml");

    public static UserSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var doc = XDocument.Load(SettingsPath);
                var themeId = doc.Root?.Attribute("ThemeId")?.Value;
                if (!string.IsNullOrWhiteSpace(themeId))
                {
                    return new UserSettings { ThemeId = themeId };
                }
            }
        }
        catch
        {
            // Fall back to default settings if settings.xml is unreadable
        }

        return new UserSettings();
    }

    public static void Save(UserSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        var doc = new XDocument(
            new XElement("UserSettings", new XAttribute("ThemeId", settings.ThemeId)));
        doc.Save(SettingsPath);
    }
}
```

---

## Step 5: Build the ViewModel and Synchronize Host Chrome

Create `ViewModels/MainViewModel.cs`:

```csharp
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using AvalonDock.Themes;
using AvalonDockThemeDemo.Models;
using AvalonDockThemeDemo.Services;

namespace AvalonDockThemeDemo.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private ThemeOption _selectedThemeOption;
    private Theme _currentTheme;

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<ThemeOption> Themes => ThemeOption.All;

    public ThemeOption SelectedThemeOption
    {
        get => _selectedThemeOption;
        set
        {
            if (value is not null && !ReferenceEquals(_selectedThemeOption, value))
            {
                _selectedThemeOption = value;
                OnPropertyChanged();
                CurrentTheme = value.Factory();
                ApplyAppChromeResources(value.IsDark);
                UserSettingsService.Save(new UserSettings { ThemeId = value.Id });
            }
        }
    }

    public Theme CurrentTheme
    {
        get => _currentTheme;
        private set
        {
            if (!ReferenceEquals(_currentTheme, value))
            {
                _currentTheme = value;
                OnPropertyChanged();
            }
        }
    }

    public MainViewModel()
    {
        var saved = UserSettingsService.Load();
        var initial = Themes.FirstOrDefault(t =>
            string.Equals(t.Id, saved.ThemeId, StringComparison.OrdinalIgnoreCase))
            ?? Themes[0];

        _selectedThemeOption = initial;
        _currentTheme = initial.Factory();
        ApplyAppChromeResources(initial.IsDark);
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private static void ApplyAppChromeResources(bool isDark)
    {
        var resources = Application.Current?.Resources;
        if (resources is null)
        {
            return;
        }

        resources["AppToolbarBackground"] = new SolidColorBrush(
            isDark ? Color.FromRgb(0x25, 0x27, 0x29) : Color.FromRgb(0xF3, 0xF3, 0xF3));
        resources["AppEditorBackground"] = new SolidColorBrush(
            isDark ? Color.FromRgb(0x1E, 0x1E, 0x1E) : Colors.White);
        resources["AppForeground"] = new SolidColorBrush(
            isDark ? Color.FromRgb(0xD4, 0xD4, 0xD4) : Color.FromRgb(0x1E, 0x1E, 0x1E));
    }
}
```

---

## Step 6: Wire Up `App.xaml` and `MainWindow.xaml`

Add default application brushes in `App.xaml` so `{DynamicResource}` bindings update live whenever `SelectedThemeOption` changes:

```xml
<Application x:Class="AvalonDockThemeDemo.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml">
    <Application.Resources>
        <SolidColorBrush x:Key="AppToolbarBackground" Color="#252729" />
        <SolidColorBrush x:Key="AppEditorBackground" Color="#1E1E1E" />
        <SolidColorBrush x:Key="AppForeground" Color="#D4D4D4" />
    </Application.Resources>
</Application>
```

Replace `MainWindow.xaml` with a complete docking layout bound to `MainViewModel`:

```xml
<Window x:Class="AvalonDockThemeDemo.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:avalonDock="https://github.com/NTLDR2/AvalonDock"
        xmlns:vm="clr-namespace:AvalonDockThemeDemo.ViewModels"
        Title="AvalonDock Theme Studio"
        Width="1050" Height="680"
        Background="{Binding Background, ElementName=dockManager}"
        UseLayoutRounding="True">

    <Window.DataContext>
        <vm:MainViewModel />
    </Window.DataContext>

    <DockPanel>
        <!-- Top Theme Selector Bar -->
        <Border DockPanel.Dock="Top"
                Background="{DynamicResource AppToolbarBackground}"
                Padding="10,6">
            <StackPanel Orientation="Horizontal">
                <TextBlock Text="Active Theme:"
                           Foreground="{DynamicResource AppForeground}"
                           VerticalAlignment="Center"
                           Margin="0,0,8,0" />
                <ComboBox ItemsSource="{Binding Themes}"
                          SelectedItem="{Binding SelectedThemeOption}"
                          DisplayMemberPath="DisplayName"
                          Width="240" />
            </StackPanel>
        </Border>

        <!-- Docking Workspace -->
        <avalonDock:DockingManager x:Name="dockManager"
                                   Theme="{Binding CurrentTheme}">
            <avalonDock:LayoutRoot>
                <avalonDock:LayoutPanel Orientation="Horizontal">

                    <!-- Left Tool Window -->
                    <avalonDock:LayoutAnchorablePane DockWidth="230">
                        <avalonDock:LayoutAnchorable Title="Solution Explorer"
                                                     ContentId="explorer">
                            <TreeView Background="{DynamicResource AppEditorBackground}"
                                      Foreground="{DynamicResource AppForeground}"
                                      BorderThickness="0">
                                <TreeViewItem Header="AvalonDockThemeDemo" IsExpanded="True"
                                              Foreground="{DynamicResource AppForeground}">
                                    <TreeViewItem Header="Themes/CorporateTheme.xaml"
                                                  Foreground="{DynamicResource AppForeground}" />
                                    <TreeViewItem Header="MainWindow.xaml"
                                                  Foreground="{DynamicResource AppForeground}" />
                                </TreeViewItem>
                            </TreeView>
                        </avalonDock:LayoutAnchorable>
                    </avalonDock:LayoutAnchorablePane>

                    <!-- Center Document Well + Bottom Output -->
                    <avalonDock:LayoutPanel Orientation="Vertical">
                        <avalonDock:LayoutDocumentPane>
                            <avalonDock:LayoutDocument Title="Program.cs" ContentId="doc-program">
                                <TextBox Background="{DynamicResource AppEditorBackground}"
                                         Foreground="{DynamicResource AppForeground}"
                                         BorderThickness="0"
                                         FontFamily="Consolas"
                                         FontSize="13"
                                         AcceptsReturn="True"
                                         Text="// Switch themes in the toolbar above, float a pane, or press Ctrl+Tab!" />
                            </avalonDock:LayoutDocument>
                            <avalonDock:LayoutDocument Title="README.md" ContentId="doc-readme">
                                <TextBox Background="{DynamicResource AppEditorBackground}"
                                         Foreground="{DynamicResource AppForeground}"
                                         BorderThickness="0"
                                         FontFamily="Consolas"
                                         FontSize="13"
                                         AcceptsReturn="True"
                                         Text="# Theme Demo&#x0a;Selected theme persists automatically across restarts." />
                            </avalonDock:LayoutDocument>
                        </avalonDock:LayoutDocumentPane>

                        <avalonDock:LayoutAnchorablePane DockHeight="150">
                            <avalonDock:LayoutAnchorable Title="Output" ContentId="output">
                                <TextBox Background="{DynamicResource AppEditorBackground}"
                                         Foreground="{DynamicResource AppForeground}"
                                         BorderThickness="0"
                                         IsReadOnly="True"
                                         FontFamily="Consolas"
                                         Text="Build succeeded — 0 warnings, 0 errors." />
                            </avalonDock:LayoutAnchorable>
                        </avalonDock:LayoutAnchorablePane>
                    </avalonDock:LayoutPanel>

                </avalonDock:LayoutPanel>
            </avalonDock:LayoutRoot>
        </avalonDock:DockingManager>
    </DockPanel>
</Window>
```

---

## Step 7: Run and Verify

Run the application:

```bash
dotnet run
```

1. Switch between **Visual Studio 2026 Dark**, **Visual Studio 2026 Light**, **Visual Studio 2010**, **Expression Dark**, **Corporate Teal (XAML)**, and **Nord Frost (C#)**—notice how tabs, headers, splitters, and host surfaces update immediately without losing open documents or docking positions.
2. Drag **Solution Explorer** out into a floating window and switch themes again—floating windows receive the new theme dictionary automatically.
3. Close and relaunch the app—your last chosen theme is restored from `%LOCALAPPDATA%\AvalonDockThemeDemo\settings.xml`.

---

## Next Steps

- [Themes Gallery]({{ site.baseurl }}{% link themes/index.md %}) — Explore visual details and tab-icon behavior across all three theme category packages.
- [Custom Themes]({{ site.baseurl }}{% link guides/custom-themes.md %}) — Full `ResourceKeys` reference and `DictionaryTheme` customization patterns.
- [Tutorial: Layout Persistence]({{ site.baseurl }}{% link tutorials/layout-persistence.md %}) — Combine persisted theme settings with XML docking layout save/restore.
