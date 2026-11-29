---
title: MVVM Integration
layout: default
parent: Guides
nav_order: 1
description: "How to build decoupled MVVM docking applications with Caliburn.Micro, AvalonDock.Mvvm, and IDockLayoutService."
---

# MVVM Integration

AvalonDock v5 provides first-class MVVM support through two `netstandard2.0` packages—`Dirkster.AvalonDock.Core` and `Dirkster.AvalonDock.Mvvm` (zero external dependencies)—so your view-model project never needs a reference to WPF, alongside first-class **Caliburn.Micro** integration in this fork.

This guide covers:
1. **Recommended v5 Architecture (`DockLayout` + `IDockLayoutService`):** Works identically with both `ToggleDockingManager` and classic `DockingManager`—either via **Caliburn.Micro `6.0.15-beta`** (see [Caliburn.Micro Integration]({{ site.baseurl }}{% link guides/caliburn-micro.md %})) or zero-dependency **`AvalonDock.Mvvm`**.
2. **Classic v4/v5 Architecture:** `DocumentsSource` + `AnchorablesSource` collection bindings.

{: .tip }
For a complete step-by-step IDE walkthrough using `Caliburn.Micro 6.0.15-beta` + `ToggleDockingManager`, follow [Tutorial: Build an MVVM IDE Application]({{ site.baseurl }}{% link tutorials/mvvm-ide.md %}) (`source/AvalonDockCodeApp`), or inspect `source/ExperimentalTestApp` and `source/ThemeSuperTestApp` for classic `DockingManager` hosting.

---

## Install

For zero external dependencies (`DockableBase`, `ToolboxBase`, `Document`, `Tool`, `DockLayoutService`, `SideToggleManager`):

```bash
dotnet add package Dirkster.AvalonDock.Mvvm
```

If your application uses **Caliburn.Micro** (`Screen`, `Conductor<T>`, `SimpleContainer`, action conventions), pair `Dirkster.AvalonDock.Mvvm` with `Caliburn.Micro` (`6.0.15-beta` — zero `System.Text.Json` and zero Microsoft OOB BCL dependencies on `net48`):

```bash
dotnet add package Dirkster.AvalonDock.Mvvm
dotnet add package Caliburn.Micro --version 6.0.15-beta
```

If your application uses `Microsoft.Extensions.DependencyInjection`, also add `Dirkster.AvalonDock.DependencyInjection` (targets `Microsoft.Extensions.DependencyInjection.Abstractions` `2.1.1+`, adding zero OOB BCL dependencies on `net48`):

```bash
dotnet add package Dirkster.AvalonDock.DependencyInjection
dotnet add package Microsoft.Extensions.DependencyInjection --version 2.1.1
```

### Choosing Your MVVM Layer in This Fork

All MVVM approaches implement the exact same `AvalonDock.Core` interfaces (`IDockable`, `IToolbox`, `IDock`) and work seamlessly with `IDockLayoutService`:

| Role | `Caliburn.Micro` *(First-Class Fork Citizen)* | `AvalonDock.Mvvm` *(Zero External Deps)* | Core Interface |
|:-----|:----------------------------------------------|:-----------------------------------------|:---------------|
| Abstract dockable base | `Screen` + `IDockable` *(see [Caliburn.Micro Guide]({{ site.baseurl }}{% link guides/caliburn-micro.md %}))* | `DockableBase` | `IDockable` |
| Abstract toolbox base | `Screen` + `IToolbox` | `ToolboxBase` | `IToolbox` |
| Abstract dock container | `Conductor<IDockable>.Collection.OneActive` + `IDock` | `DockBase` | `IDock` |
| Concrete leaf document | `DocumentScreen` (`: Screen, IDockable`) | `Document` | `IDockable` |
| Concrete leaf tool | `ToolboxScreen` (`: Screen, IToolbox`) | `Tool` | `IDockable` |
| Layout container VMs | `RootDock`, `DocumentDock`, `ToolDock` *(via `DockLayoutService`)* | `RootDock`, `DocumentDock`, `ToolDock` | `IRootDock`, `IDocumentDock`, `IToolDock` |

---

## Recommended v5 Pattern: `IDockLayoutService` + `DockLayout`

In the v5 service pattern, `DockLayoutService` automatically constructs and maintains an `IRootDock` tree from all registered `IToolbox` instances. Your shell ViewModel injects `IDockLayoutService` to open/close documents and query toolboxes without touching UI controls.

### 1. Define a Toolbox View Model

Inherit from `ToolboxBase` (or a Caliburn.Micro `Screen` implementing `IToolbox`) and configure its `Id`, `Title`, `Zone`, and optional keyboard `Shortcut`:

```csharp
using AvalonDock.Core;
using AvalonDock.Mvvm;

public class ExplorerToolbox : ToolboxBase
{
    public ExplorerToolbox()
    {
        Id = "Explorer";
        Title = "Explorer";
        Zone = DockZone.LeftTop;
        Shortcut = "Ctrl+Shift+E";   // Registers KeyBinding & appends "(Ctrl+Shift+E)" to tooltip
        ToolTipText = "Solution Explorer";
        IsOpenByDefault = true;
    }
}
```

### 2. Define a Document View Model

Using `AvalonDock.Mvvm` (`Document` / `DockableBase`, zero external dependencies):

```csharp
using System.IO;
using AvalonDock.Mvvm;

public class EditorTabViewModel : Document
{
    private string _content = string.Empty;
    private string _filePath = string.Empty;
    private string _toolTip = string.Empty;

    public string Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }

    public string FilePath
    {
        get => _filePath;
        set => SetProperty(ref _filePath, value);
    }

    public string ToolTip
    {
        get => _toolTip;
        set => SetProperty(ref _toolTip, value);
    }

    public void LoadFile(string path)
    {
        FilePath = path;
        Id = path;
        Title = Path.GetFileName(path);
        ToolTip = path;
        Content = File.ReadAllText(path);
        IsModified = false;
    }
}
```

### 3. Drive the Layout from Your Shell ViewModel

Both `IDockLayoutService` and `SideToggleManager` are pure UI-agnostic services that can be injected via Caliburn.Micro's `SimpleContainer`, `AvalonDock.DependencyInjection` (`AddDockLayoutService`), or constructor wiring:

```csharp
using System.ComponentModel;
using System.Runtime.CompilerServices;
using AvalonDock.Core;
using AvalonDock.Mvvm;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly IDockLayoutService _dockService;
    private readonly SideToggleManager _sideToggle;

    public event PropertyChangedEventHandler? PropertyChanged;

    // Bind this property to ToggleDockingManager.DockLayout or DockingManager.DockLayout
    public IRootDock DockLayout => _dockService.Layout;

    // Typed lookup of any registered toolbox
    public ExplorerToolbox? Explorer => _dockService.GetAnchorable<ExplorerToolbox>();

    public MainViewModel(IDockLayoutService dockService, SideToggleManager sideToggle)
    {
        _dockService = dockService;
        _sideToggle = sideToggle;
    }

    public void OpenFile(string path)
    {
        _dockService.OpenOrActivateDocument(
            existing => existing.FilePath == path,
            () =>
            {
                var tab = new EditorTabViewModel();
                tab.LoadFile(path);
                return tab;
            });
    }

    public void TogglePrimarySideBar() => _sideToggle.Toggle(ToolboxSide.Left);

    public void ToggleBottomPanel() => _sideToggle.Toggle(ToolboxSide.Bottom);

    public void ToggleSecondarySideBar() => _sideToggle.Toggle(ToolboxSide.Right);

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
```

*(In Caliburn.Micro applications, `TogglePrimarySideBar`, `ToggleBottomPanel`, and `ToggleSecondarySideBar` bind directly via `cal:Message.Attach` or `x:Name` conventions with zero `ICommand` boilerplate — see [Caliburn.Micro Integration]({{ site.baseurl }}{% link guides/caliburn-micro.md %}).)*

### 4. Bind `DockLayout` in XAML

For the VS Code / Rider-style **`ToggleDockingManager`**:

```xml
<avalonDock:ToggleDockingManager x:Name="dockManager"
    DockLayout="{Binding DockLayout}"
    LayoutItemContainerStyleSelector="{StaticResource PanesStyleSelector}">
    <avalonDock:LayoutRoot>
        <avalonDock:LayoutPanel Orientation="Horizontal">
            <avalonDock:LayoutDocumentPaneGroup>
                <avalonDock:LayoutDocumentPane />
            </avalonDock:LayoutDocumentPaneGroup>
        </avalonDock:LayoutPanel>
    </avalonDock:LayoutRoot>
</avalonDock:ToggleDockingManager>
```

For the classic Visual Studio-style **`DockingManager`**, bind the **same** `DockLayout` property (not `Layout`, which holds the WPF `LayoutRoot`):

```xml
<avalonDock:DockingManager x:Name="dockManager"
    DockLayout="{Binding DockLayout}"
    LayoutItemContainerStyleSelector="{StaticResource PanesStyleSelector}">
    <avalonDock:LayoutRoot>
        <avalonDock:LayoutPanel Orientation="Horizontal">
            <avalonDock:LayoutAnchorablePane DockWidth="220" />
            <avalonDock:LayoutDocumentPane />
        </avalonDock:LayoutPanel>
    </avalonDock:LayoutRoot>
</avalonDock:DockingManager>
```

When `DockLayout` is bound on the classic `DockingManager`, `LayoutSyncBridge` and `DockAlignmentStrategy` map each `IToolDock.Alignment` (`Left`, `Right`, `Top`, `Bottom`) to any visible `LayoutAnchorablePane` docked on that side, or auto-hide it onto that side's `LayoutAnchorGroup` if no pane is docked there yet.

### 5. Controlling Window Policy from View Models

{: .new }
> New in v5

`IRootDock` exposes manager-wide window policy properties so view models can disable tear-off floating windows or standalone top-level tool windows ("Window" view mode) without referencing the view:

```csharp
dockService.Layout.AllowFloatingWindows = false;   // Disables tear-off floating windows
dockService.Layout.AllowDetachedWindows = false;   // Disables standalone "Window" view mode
```

You can also configure these once at DI registration via `dock.ConfigureDocking(...)` — see [Dependency Injection]({{ site.baseurl }}{% link guides/dependency-injection.md %}) and [Floating Windows]({{ site.baseurl }}{% link concepts/floating-windows.md %}).

---

## Bridging ViewModel Properties with `LayoutItemContainerStyleSelector`

WPF `LayoutAnchorableItem` and `LayoutDocumentItem` containers wrap your view models (`LayoutItem.Model`). Use a `StyleSelector` to bind layout metadata (`Title`, `ContentId`, `CanClose`, `IconSource`) from your view model to the WPF container:

```csharp
using System.Windows;
using System.Windows.Controls;
using AvalonDock.Core;

public class PanesStyleSelector : StyleSelector
{
    public Style? ToolboxStyle { get; set; }
    public Style? DocumentStyle { get; set; }

    public override Style? SelectStyle(object item, DependencyObject container)
    {
        if (item is IToolbox) return ToolboxStyle;
        if (item is IDockable) return DocumentStyle;
        return base.SelectStyle(item, container);
    }
}
```

```xml
<local:PanesStyleSelector x:Key="PanesStyleSelector">
    <local:PanesStyleSelector.ToolboxStyle>
        <Style TargetType="{x:Type avalonDockControls:LayoutAnchorableItem}">
            <Setter Property="Title" Value="{Binding Model.Title}" />
            <Setter Property="ContentId" Value="{Binding Model.Id}" />
            <Setter Property="CanClose" Value="{Binding Model.CanClose}" />
            <Setter Property="CanFloat" Value="{Binding Model.CanFloat}" />
        </Style>
    </local:PanesStyleSelector.ToolboxStyle>
    <local:PanesStyleSelector.DocumentStyle>
        <Style TargetType="{x:Type avalonDockControls:LayoutDocumentItem}">
            <Setter Property="Title" Value="{Binding Model.Title}" />
            <Setter Property="ContentId" Value="{Binding Model.Id}" />
            <Setter Property="ToolTip" Value="{Binding Model.ToolTip}" />
            <Setter Property="CanClose" Value="{Binding Model.CanClose}" />
            <Setter Property="CanFloat" Value="{Binding Model.CanFloat}" />
        </Style>
    </local:PanesStyleSelector.DocumentStyle>
</local:PanesStyleSelector>
```

{: .important }
**Bind `ContentId` to `Model.Id`:** `IDockable`, `DockableBase`, and `ToolboxBase` name their unique identifier property **`Id`**, whereas WPF `LayoutItem` names its dependency property **`ContentId`**. Always write `<Setter Property="ContentId" Value="{Binding Model.Id}" />` (unless you define a custom `ContentId` property on your own view model) so layout serialization can match items accurately.

---

## Classic Approach: `DocumentsSource` + `AnchorablesSource`

Applications that manage raw `ObservableCollection<T>` properties without `IDockLayoutService` can continue binding `DocumentsSource` and `AnchorablesSource` directly on `DockingManager` (for a Caliburn.Micro Mode-B reference, see `source/CaliburnDockTestApp`):

{: .warning }
**Going 100% FrameWorkless (`source/FrameWorklessMVVMTestApp`):** If you intentionally forgo `AvalonDock.Mvvm` and `Caliburn.Micro` altogether (strictly for bold engineers going frameworkless on raw `INotifyPropertyChanged` + `ICommand`, or when circumventing `Caliburn.Micro` for a low-level edge case), inspect `source/FrameWorklessMVVMTestApp/README.md` for the five required Mode-B synchronization seams: filtering `ActiveContent` (`ActiveDocumentConverter`), three-way active tab / `Open Documents` / dynamic `0..N` `_Window` single-checkmark menu sync (`DocumentActivationSynchronizer`), leaving `LayoutDocumentItem.CloseCommand` unset (`DocumentCloseSynchronizer`), setting `CanClose = false` on singleton tools, and syncing `ToolViewModel.IsVisible` in code (`AnchorableVisibilitySynchronizer`) rather than a local-value-shadowed `Visibility` style setter.

```csharp
using AvalonDock.Mvvm;

public class DocumentViewModel : Document
{
    private string _text = string.Empty;

    public DocumentViewModel(string id, string title)
    {
        Id = id;
        Title = title;
    }

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }
}

public class ToolViewModel : Tool
{
    public ToolViewModel(string id, string title)
    {
        Id = id;
        Title = title;
        CanClose = false;
    }
}
```

Render view models using implicit `DataTemplate` resources (matched automatically by `DataType`), `LayoutItemTemplate`, or `LayoutItemTemplateSelector`:

```xml
<avalonDock:DockingManager DocumentsSource="{Binding Documents}"
                           AnchorablesSource="{Binding Tools}"
                           ActiveContent="{Binding ActiveDocument, Mode=TwoWay}"
                           LayoutItemContainerStyleSelector="{StaticResource PanesStyleSelector}">

    <avalonDock:DockingManager.Resources>
        <DataTemplate DataType="{x:Type local:DocumentViewModel}">
            <TextBox Text="{Binding Text, UpdateSourceTrigger=PropertyChanged}"
                     AcceptsReturn="True" />
        </DataTemplate>
        <DataTemplate DataType="{x:Type local:ToolViewModel}">
            <TextBlock Text="{Binding Title}" Margin="8" />
        </DataTemplate>
    </avalonDock:DockingManager.Resources>

    <avalonDock:LayoutRoot>
        <avalonDock:LayoutPanel Orientation="Horizontal">
            <avalonDock:LayoutAnchorablePane DockWidth="200" />
            <avalonDock:LayoutDocumentPane />
        </avalonDock:LayoutPanel>
    </avalonDock:LayoutRoot>
</avalonDock:DockingManager>
```

---

## Selecting Content Templates (`LayoutItemTemplateSelector`)

If you prefer explicit template selection over implicit `DataType` templates, assign `DockingManager.LayoutItemTemplateSelector`:

```csharp
using System.Windows;
using System.Windows.Controls;

public class DockTemplateSelector : DataTemplateSelector
{
    public DataTemplate? DocumentTemplate { get; set; }
    public DataTemplate? ExplorerTemplate { get; set; }
    public DataTemplate? PropertiesTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        return item switch
        {
            DocumentViewModel => DocumentTemplate,
            ExplorerToolbox => ExplorerTemplate,
            _ => base.SelectTemplate(item, container)
        };
    }
}
```

---

## `IDockLayoutService` & Extension Methods Summary

Core members on `IDockLayoutService` and extension methods in `AvalonDock.Core.DockLayoutServiceExtensions`:

| Member | Kind | Description |
|:-------|:-----|:------------|
| `Layout` | Property (`IRootDock`) | Root MVVM layout tree — bind to `DockLayout` on `DockingManager` or `ToggleDockingManager`. |
| `ActiveDockable` | Property (`IDockable?`) | Gets or sets the currently active dockable. |
| `Documents` | Property (`IEnumerable<IDockable>`) | Currently open document view models. |
| `Anchorables` | Property (`IEnumerable<IDockable>`) | Registered toolbox / anchorable view models. |
| `AnchorableStateChanged` | Event (`EventHandler?`) | Raised whenever any registered toolbox's `IsOpen` property changes. |
| `OpenDocument(IDockable)` | Method | Adds a document (if not already open) and makes it active. |
| `CloseDocument(IDockable)` | Method | Removes a document and activates the last remaining document. |
| `FindDocument<T>(Func<T, bool>)` | Extension | Returns the first open document of type `T` matching the predicate, or `null`. |
| `OpenOrActivateDocument<T>(predicate, factory)` | Extension | Activates an existing matching document of type `T`, or creates and opens a new one via `factory`. |
| `GetAnchorable<T>()` | Extension | Returns the registered `IToolbox` instance of type `T`, or `null`. |
| `ShowAnchorable(IDockable)` | Extension | Docks/shows a toolbox by setting `IToolbox.IsOpen = true`. |
| `HideAnchorable(IDockable)` | Extension | Collapses/auto-hides a toolbox by setting `IToolbox.IsOpen = false`. |
| `IsAnchorableOpen(IDockable)` | Extension | Returns `true` when the dockable is an `IToolbox` with `IsOpen == true`. |
| `IsSideOpen(ToolboxSide)` | Extension | Returns `true` when any `IToolbox` on `Left`, `Right`, or `Bottom` is currently open. |

See [Core, MVVM & DI Reference]({{ site.baseurl }}{% link api-reference/core-and-mvvm.md %}) for complete member tables of all interfaces and classes.