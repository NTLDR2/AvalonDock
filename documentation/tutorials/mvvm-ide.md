---
title: "Tutorial: MVVM IDE Application"
layout: default
parent: Tutorials
nav_order: 1
description: "Build a VS Code / Rider-style multi-document IDE using AvalonDock v5 ToggleDockingManager, AvalonDock.Mvvm, and Caliburn.Micro 6.0.15-beta."
---

# Tutorial: Build an MVVM IDE Application (v5)

In this tutorial you will build a Visual Studio Code / JetBrains Rider-style IDE from scratch on `.NET Framework 4.8` (`net48`) using AvalonDock v5's `ToggleDockingManager`, `AvalonDock.Mvvm` (`IDockLayoutService` + `SideToggleManager`), and **Caliburn.Micro `6.0.15-beta`** (`SimpleContainer`, `Screen`, and action conventions — zero `ICommand` boilerplate and zero Microsoft OOB BCL dependencies).

![MVVM IDE Application Reference Preview]({{ site.baseurl }}/images/AvalonDockCodeApp_Dark_Welcome.png)

{: .tip }
This tutorial mirrors the exact architecture of `source/AvalonDockCodeApp` in the AvalonDock repository. If you prefer `Microsoft.Extensions.DependencyInjection` (`AddDockLayoutService`) with pure `AvalonDock.Mvvm` base classes instead of Caliburn.Micro, see [Tutorial: Dependency Injection App]({{ site.baseurl }}{% link tutorials/dependency-injection-app.md %}).

---

## What You'll Build

- **6-zone sidebar toggle bars** with keyboard shortcuts (`Ctrl+Shift+E`, `Ctrl+Shift+F`, `Ctrl+Shift+U`)
- **Explorer panel** (`LeftTop`) — open or activate editor tabs for workspace files
- **Search panel** (`LeftTop`) — shares the upper-left zone exclusively with Explorer
- **Output panel** (`BottomLeft`, open on startup) — logs workspace activity
- **Workspace sidebar toggles** — top-right buttons using `SideToggleManager` and Caliburn actions to collapse/restore entire sides at once
- **Single-instance view hosting** — one implicit `<ContentControl cal:View.Model="{Binding}" IsTabStop="False" />` `DataTemplate` supporting docked panes, tear-off floating windows, and standalone `DetachedAnchorableWindow`s
- **XML layout save & restore** — preserves panel zones, sizes, and open state across sessions

---

## Prerequisites

- Windows with the **.NET 8.0 SDK** and the **.NET Framework 4.8 Developer Pack**

```bash
dotnet new wpf -n MvvmIdeApp
cd MvvmIdeApp
# In MvvmIdeApp.csproj, set <TargetFramework>net48</TargetFramework>, <LangVersion>12</LangVersion>,
# and ensure <RootNamespace>MvvmIdeApp</RootNamespace> matches <AssemblyName>MvvmIdeApp</AssemblyName>.

dotnet add package Dirkster.AvalonDock
dotnet add package Dirkster.AvalonDock.Mvvm
dotnet add package Dirkster.AvalonDock.Serializer.Xml
dotnet add package Dirkster.AvalonDock.Themes.Type3New
dotnet add package Caliburn.Micro --version 6.0.15-beta
```

---

## How the Pieces Fit Together

```text
Bootstrapper.cs (Caliburn.Micro SimpleContainer)
├── RegisterToolbox<ExplorerViewModel>()    ← singleton under both T and IToolbox
├── RegisterToolbox<SearchViewModel>()
├── RegisterToolbox<OutputViewModel>()
├── new DockLayoutService(toolboxes)        ← builds IRootDock tree & registers IDockLayoutService
├── new SideToggleManager(layoutService)    ← registers SideToggleManager
└── DisplayRootViewForAsync<ShellViewModel>()

ShellViewModel (: Screen)
├── DisplayName                             ← automatically bound to Window.Title
├── DockLayout (IRootDock)                  ← bound to ToggleDockingManager.DockLayout
├── OpenFile()                              ← _dockService.OpenOrActivateDocument(...)
└── TogglePrimarySideBar / ToggleBottomPanel← bound via cal:Message.Attach (0 ICommand code)

Views/ShellView.xaml (ToggleDockingManager)
├── DockLayout="{Binding DockLayout}"       ← synchronizes ViewModel tree ↔ WPF layout
├── Implicit DataTemplate (DockableScreen)  ← resolves Views/*View via cal:View.Model="{Binding}"
└── PanesStyleSelector                      ← binds LayoutItem.ContentId ← Model.Id & Title ← Model.Title
```

---

## Step 1: Add the Caliburn `Screen` ↔ `IDockable` Base Classes

Bridge Caliburn.Micro's `Screen` (`DisplayName` + `Set(...)`) with `AvalonDock.Core`'s `IDockable` and `IToolbox` contracts:

**File: `Boilerplate/DockableScreen.cs`**

```csharp
using AvalonDock.Core;
using Caliburn.Micro;

namespace MvvmIdeApp.Boilerplate;

public abstract class DockableScreen : Screen, IDockable
{
    private string _id = string.Empty;
    private string _title = string.Empty;
    private object? _context;
    private IDockable? _owner;
    private IFactory? _factory;
    private bool _canClose = true;
    private bool _canPin = true;
    private bool _canFloat = true;
    private bool _canDrag = true;
    private bool _canDrop = true;
    private bool _isModified;
    private bool _isDockActive;
    private DockState _dockState = DockState.Docked;

    public string Id
    {
        get => _id;
        set => Set(ref _id, value ?? string.Empty);
    }

    public override string DisplayName
    {
        get => _title;
        set
        {
            if (Set(ref _title, value ?? string.Empty))
                NotifyOfPropertyChange(nameof(Title));
        }
    }

    public string Title
    {
        get => DisplayName;
        set => DisplayName = value;
    }

    public object? Context { get => _context; set => Set(ref _context, value); }
    public IDockable? Owner { get => _owner; set => Set(ref _owner, value); }
    public IFactory? Factory { get => _factory; set => Set(ref _factory, value); }
    public bool CanClose { get => _canClose; set => Set(ref _canClose, value); }
    public bool CanPin { get => _canPin; set => Set(ref _canPin, value); }
    public bool CanFloat { get => _canFloat; set => Set(ref _canFloat, value); }
    public bool CanDrag { get => _canDrag; set => Set(ref _canDrag, value); }
    public bool CanDrop { get => _canDrop; set => Set(ref _canDrop, value); }
    public bool IsModified { get => _isModified; set => Set(ref _isModified, value); }
    public DockState DockState { get => _dockState; set => Set(ref _dockState, value); }

    bool IDockable.IsActive
    {
        get => _isDockActive;
        set => Set(ref _isDockActive, value);
    }

    bool IDockable.OnClose() => CanClose;
    void IDockable.OnSelected() { }
}
```

**File: `Boilerplate/ToolboxScreen.cs` & `Boilerplate/DocumentScreen.cs`**

```csharp
using AvalonDock.Core;

namespace MvvmIdeApp.Boilerplate;

public abstract class ToolboxScreen : DockableScreen, IToolbox
{
    private string? _toolTipText;
    private DockZone _zone = DockZone.LeftTop;
    private string? _shortcut;
    private bool _isOpenByDefault;
    private bool _isOpen;
    private object? _icon;

    public string? ToolTipText { get => _toolTipText; set => Set(ref _toolTipText, value); }
    public DockZone Zone { get => _zone; set => Set(ref _zone, value); }
    public string? Shortcut { get => _shortcut; set => Set(ref _shortcut, value); }
    public bool IsOpenByDefault { get => _isOpenByDefault; set => Set(ref _isOpenByDefault, value); }
    public bool IsOpen { get => _isOpen; set => Set(ref _isOpen, value); }
    public object? Icon { get => _icon; set => Set(ref _icon, value); }
}

public abstract class DocumentScreen : DockableScreen
{
    private string _toolTip = string.Empty;

    public string ToolTip
    {
        get => _toolTip;
        set => Set(ref _toolTip, value ?? string.Empty);
    }
}
```

---

## Step 2: Create Toolbox & Document ViewModels

{: .note }
Keep ViewModel and View class names aligned (`ViewModels.ExplorerViewModel` ↔ `Views.ExplorerView`) so Caliburn.Micro's `ViewLocator` resolves views automatically.

**File: `ViewModels/ExplorerViewModel.cs`**

```csharp
using System;
using System.Collections.ObjectModel;
using AvalonDock.Core;
using MvvmIdeApp.Boilerplate;

namespace MvvmIdeApp.ViewModels;

public sealed class ExplorerViewModel : ToolboxScreen
{
    private Action<string> _openFileCallback = _ => { };
    private string? _selectedFile;

    public ObservableCollection<string> Files { get; } = new()
    {
        "Program.cs",
        "ShellView.xaml",
        "Bootstrapper.cs",
        "README.md"
    };

    public string? SelectedFile
    {
        get => _selectedFile;
        set => Set(ref _selectedFile, value);
    }

    public ExplorerViewModel()
    {
        Id = "Explorer";
        Title = "Explorer";
        ToolTipText = "Solution Explorer";
        Shortcut = "Ctrl+Shift+E";
        Zone = DockZone.LeftTop;
        IsOpenByDefault = true;
    }

    public void SetOpenFileCallback(Action<string> callback) => _openFileCallback = callback;

    public void OpenSelectedFile()
    {
        if (!string.IsNullOrEmpty(SelectedFile))
            _openFileCallback(SelectedFile!);
    }
}
```

**File: `ViewModels/SearchViewModel.cs` & `ViewModels/OutputViewModel.cs`**

```csharp
using AvalonDock.Core;
using MvvmIdeApp.Boilerplate;

namespace MvvmIdeApp.ViewModels;

public sealed class SearchViewModel : ToolboxScreen
{
    private string _searchText = string.Empty;

    public SearchViewModel()
    {
        Id = "Search";
        Title = "Search";
        ToolTipText = "Search in Files";
        Shortcut = "Ctrl+Shift+F";
        Zone = DockZone.LeftTop;
    }

    public string SearchText
    {
        get => _searchText;
        set => Set(ref _searchText, value);
    }
}

public sealed class OutputViewModel : ToolboxScreen
{
    private string _outputText = "Ready.\n";

    public OutputViewModel()
    {
        Id = "Output";
        Title = "Output";
        ToolTipText = "Output Log";
        Shortcut = "Ctrl+Shift+U";
        Zone = DockZone.BottomLeft;
        IsOpenByDefault = true;
    }

    public string OutputText
    {
        get => _outputText;
        set => Set(ref _outputText, value);
    }

    public void AppendLine(string text) => OutputText += text + "\n";
}
```

**File: `ViewModels/EditorTabViewModel.cs`**

```csharp
using System.IO;
using MvvmIdeApp.Boilerplate;

namespace MvvmIdeApp.ViewModels;

public sealed class EditorTabViewModel : DocumentScreen
{
    private string _filePath = string.Empty;
    private string _content = string.Empty;

    public string FilePath
    {
        get => _filePath;
        set => Set(ref _filePath, value);
    }

    public string Content
    {
        get => _content;
        set => Set(ref _content, value);
    }

    public void LoadFile(string path)
    {
        FilePath = path;
        Id = path;
        Title = Path.GetFileName(path);
        ToolTip = path;
        Content = File.Exists(path)
            ? File.ReadAllText(path)
            : $"// Sample content for {Title}\nnamespace MvvmIdeApp;\n";
        IsModified = false;
    }
}
```

---

## Step 3: Create `ShellViewModel`

`ShellViewModel` sets `DisplayName` (which Caliburn.Micro binds to `Window.Title`) and exposes plain public methods (`TogglePrimarySideBar`, `ToggleBottomPanel`) wired directly to XAML controls:

**File: `ViewModels/ShellViewModel.cs`**

```csharp
using AvalonDock.Core;
using AvalonDock.Mvvm;
using Caliburn.Micro;

namespace MvvmIdeApp.ViewModels;

public sealed class ShellViewModel : Screen
{
    private readonly IDockLayoutService _dockService;
    private readonly SideToggleManager _sideToggle;

    public IRootDock DockLayout => _dockService.Layout;
    public IDockLayoutService LayoutService => _dockService;
    public ExplorerViewModel? Explorer => _dockService.GetAnchorable<ExplorerViewModel>();
    public OutputViewModel? Output => _dockService.GetAnchorable<OutputViewModel>();

    public ShellViewModel(IDockLayoutService dockService, SideToggleManager sideToggle)
    {
        _dockService = dockService;
        _sideToggle = sideToggle;
        DisplayName = "MVVM IDE — AvalonDock v5";

        Explorer?.SetOpenFileCallback(OpenFile);
        Output?.AppendLine("IDE initialized via Caliburn.Micro SimpleContainer.");
    }

    public void OpenFile(string filePath)
    {
        _dockService.OpenOrActivateDocument(
            existing => existing.FilePath == filePath,
            () =>
            {
                var tab = new EditorTabViewModel();
                tab.LoadFile(filePath);
                return tab;
            });

        Output?.AppendLine($"Opened: {filePath}");
    }

    public void TogglePrimarySideBar() => _sideToggle.Toggle(ToolboxSide.Left);

    public void ToggleBottomPanel() => _sideToggle.Toggle(ToolboxSide.Bottom);
}
```

---

## Step 4: Configure `Bootstrapper.cs` & `App.xaml`

{: .important }
Remove `StartupUri` from `App.xaml`, register `ShellView` as a **`.Singleton<ShellView>()`** (never `PerRequest`), and forward `IToolbox` registrations via `RegisterHandler` so both concrete lookup and `GetAllInstances(typeof(IToolbox))` share the same singleton instance.

**File: `App.xaml`**

```xml
<Application x:Class="MvvmIdeApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:boilerplate="clr-namespace:MvvmIdeApp.Boilerplate"
             xmlns:cal="http://caliburnmicro.com"
             xmlns:local="clr-namespace:MvvmIdeApp"
             ShutdownMode="OnMainWindowClose">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary>
                    <local:Bootstrapper x:Key="Bootstrapper" />

                    <!--
                        Place the implicit DockableScreen DataTemplate in Application.Resources (not Window.Resources)
                        so top-level floating windows and DetachedAnchorableWindow ("Window" mode) also resolve views
                        even when an unopened toolbox is detached directly from a sidebar button.
                    -->
                    <DataTemplate DataType="{x:Type boilerplate:DockableScreen}">
                        <ContentControl cal:View.Model="{Binding}" IsTabStop="False" />
                    </DataTemplate>
                </ResourceDictionary>
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

**File: `Bootstrapper.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using AvalonDock.Core;
using AvalonDock.Mvvm;
using Caliburn.Micro;
using MvvmIdeApp.ViewModels;
using MvvmIdeApp.Views;

namespace MvvmIdeApp;

public sealed class Bootstrapper : BootstrapperBase
{
    private readonly SimpleContainer _container = new();

    public Bootstrapper() => Initialize();

    protected override void Configure()
    {
        _container.Instance(_container);
        _container
            .Singleton<IWindowManager, WindowManager>()
            .Singleton<IEventAggregator, EventAggregator>()
            .Singleton<ShellViewModel>()
            .Singleton<ShellView>();

        RegisterToolbox<ExplorerViewModel>();
        RegisterToolbox<SearchViewModel>();
        RegisterToolbox<OutputViewModel>();

        var toolboxes = _container.GetAllInstances(typeof(IToolbox)).Cast<IToolbox>().ToList();
        var layoutService = new DockLayoutService(toolboxes);
        _container.Instance<IDockLayoutService>(layoutService);
        _container.Instance(new SideToggleManager(layoutService));
    }

    protected override object GetInstance(Type service, string key) => _container.GetInstance(service, key);
    protected override IEnumerable<object> GetAllInstances(Type service) => _container.GetAllInstances(service);
    protected override void BuildUp(object instance) => _container.BuildUp(instance);

    protected override async void OnStartup(object sender, StartupEventArgs e)
        => await DisplayRootViewForAsync<ShellViewModel>();

    protected override void OnExit(object sender, EventArgs e)
    {
        foreach (var disposable in _container.GetAllInstances(typeof(IToolbox)).OfType<IDisposable>())
            disposable.Dispose();

        base.OnExit(sender, e);
    }

    private void RegisterToolbox<TToolbox>()
        where TToolbox : class, IToolbox
    {
        _container.Singleton<TToolbox>();
        _container.RegisterHandler(typeof(IToolbox), null, c => c.GetInstance(typeof(TToolbox), null));
    }
}
```

---

## Step 5: Create Child Views & `PanesStyleSelector`

Create simple `UserControl` views under `Views/` matching each ViewModel name (`Views/ExplorerView.xaml`, `Views/SearchView.xaml`, `Views/OutputView.xaml`, `Views/EditorTabView.xaml`). For example, `Views/ExplorerView.xaml` uses Caliburn's `x:Name` conventions (`Files` + `SelectedFile` + `OpenSelectedFile` button):

```xml
<UserControl x:Class="MvvmIdeApp.Views.ExplorerView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <DockPanel Background="#252526" Margin="4">
        <Button x:Name="OpenSelectedFile"
                DockPanel.Dock="Bottom"
                Content="Open Selected File"
                Margin="4" Padding="6,4" />
        <ListBox x:Name="Files"
                 Background="#252526"
                 Foreground="#CCCCCC"
                 BorderThickness="0" />
    </DockPanel>
</UserControl>
```

And define `Views/PanesStyleSelector.cs`:

```csharp
using System.Windows;
using System.Windows.Controls;
using AvalonDock.Core;
using MvvmIdeApp.ViewModels;

namespace MvvmIdeApp.Views;

public sealed class PanesStyleSelector : StyleSelector
{
    public Style? ToolboxStyle { get; set; }
    public Style? DocumentStyle { get; set; }

    public override Style? SelectStyle(object item, DependencyObject container)
    {
        if (item is IToolbox) return ToolboxStyle;
        if (item is EditorTabViewModel) return DocumentStyle;
        return base.SelectStyle(item, container);
    }
}
```

---

## Step 6: Build `Views/ShellView.xaml` & `Views/ShellView.xaml.cs`

Use a single **implicit `<DataTemplate DataType="{x:Type boilerplate:DockableScreen}">`** (leaving `DockingManager.LayoutItemTemplate` unset) so Caliburn.Micro hosts a single view instance per ViewModel across docked panes, floating windows, and standalone `DetachedAnchorableWindow`s:

**File: `Views/ShellView.xaml`**

```xml
<Window x:Class="MvvmIdeApp.Views.ShellView"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:avalonDock="https://github.com/NTLDR2/AvalonDock"
        xmlns:avalonDockControls="clr-namespace:AvalonDock.Controls;assembly=AvalonDock"
        xmlns:cal="http://caliburnmicro.com"
        xmlns:views="clr-namespace:MvvmIdeApp.Views"
        Width="1050" Height="700"
        Background="#252729">

    <Window.Resources>
        <!-- Container style selector bridging Model.Id -> ContentId -->
        <views:PanesStyleSelector x:Key="PanesStyleSelector">
            <views:PanesStyleSelector.ToolboxStyle>
                <Style TargetType="{x:Type avalonDockControls:LayoutAnchorableItem}">
                    <Setter Property="Title" Value="{Binding Model.Title}" />
                    <Setter Property="ContentId" Value="{Binding Model.Id}" />
                </Style>
            </views:PanesStyleSelector.ToolboxStyle>
            <views:PanesStyleSelector.DocumentStyle>
                <Style TargetType="{x:Type avalonDockControls:LayoutDocumentItem}">
                    <Setter Property="Title" Value="{Binding Model.Title}" />
                    <Setter Property="ToolTip" Value="{Binding Model.ToolTip}" />
                    <Setter Property="ContentId" Value="{Binding Model.Id}" />
                </Style>
            </views:PanesStyleSelector.DocumentStyle>
        </views:PanesStyleSelector>
    </Window.Resources>

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="*" />
        </Grid.RowDefinitions>

        <Menu Grid.Row="0" Background="#252729" Foreground="#CCCCCC" Padding="4">
            <MenuItem Header="_File" Foreground="#CCCCCC">
                <MenuItem Header="E_xit" Click="OnExit" Foreground="Black" />
            </MenuItem>
            <MenuItem Header="_View" Foreground="#CCCCCC">
                <MenuItem Header="Toggle Left Sidebar"
                          cal:Message.Attach="TogglePrimarySideBar"
                          Foreground="Black" />
                <MenuItem Header="Toggle Bottom Panel"
                          cal:Message.Attach="ToggleBottomPanel"
                          Foreground="Black" />
            </MenuItem>
            <MenuItem Header="_Layout" Foreground="#CCCCCC">
                <MenuItem Header="Save Layout" Click="OnSaveLayout" Foreground="Black" />
                <MenuItem Header="Load Layout" Click="OnLoadLayout" Foreground="Black" />
            </MenuItem>
        </Menu>

        <avalonDock:ToggleDockingManager x:Name="dockManager" Grid.Row="1"
            Background="#252729"
            DockLayout="{Binding DockLayout}"
            LayoutItemContainerStyleSelector="{StaticResource PanesStyleSelector}">

            <avalonDock:ToggleDockingManager.Theme>
                <avalonDock:VS2026DarkTheme />
            </avalonDock:ToggleDockingManager.Theme>

            <avalonDock:LayoutRoot>
                <avalonDock:LayoutPanel Orientation="Horizontal">
                    <avalonDock:LayoutDocumentPaneGroup>
                        <avalonDock:LayoutDocumentPane>
                            <avalonDock:LayoutDocument Title="Welcome" ContentId="welcome">
                                <Border Background="#1E1E1E" Padding="40">
                                    <TextBlock Text="MVVM IDE — Powered by AvalonDock v5 + Caliburn.Micro"
                                               FontSize="20" Foreground="#CCCCCC"
                                               HorizontalAlignment="Center" VerticalAlignment="Center" />
                                </Border>
                            </avalonDock:LayoutDocument>
                        </avalonDock:LayoutDocumentPane>
                    </avalonDock:LayoutDocumentPaneGroup>
                </avalonDock:LayoutPanel>
            </avalonDock:LayoutRoot>
        </avalonDock:ToggleDockingManager>
    </Grid>
</Window>
```

**File: `Views/ShellView.xaml.cs`**

```csharp
using System;
using System.IO;
using System.Linq;
using System.Windows;
using AvalonDock;
using AvalonDock.Core;
using AvalonDock.Serializer.Xml;
using MvvmIdeApp.ViewModels;

namespace MvvmIdeApp.Views;

public partial class ShellView : Window
{
    private static string LayoutFilePath =>
        Path.Combine(AppContext.BaseDirectory, "MvvmIdeLayout.xml");

    public ShellView()
    {
        InitializeComponent();
        dockManager.ButtonSize = 28;
        dockManager.DefaultDockWidth = 260;
        dockManager.DefaultDockHeight = 200;
        dockManager.LayoutPriority = DockLayoutPriority.BottomFullWidth;
    }

    private void OnSaveLayout(object sender, RoutedEventArgs e)
        => new XmlLayoutSerializer(dockManager).Serialize(LayoutFilePath);

    private void OnLoadLayout(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(LayoutFilePath) || DataContext is not ShellViewModel vm)
            return;

        var serializer = new XmlLayoutSerializer(dockManager);
        serializer.LayoutSerializationCallback += (_, args) =>
        {
            var toolbox = vm.LayoutService.Anchorables
                .OfType<IToolbox>()
                .FirstOrDefault(t => t.Id == args.Model.ContentId);

            if (toolbox != null)
                args.Content = toolbox;
        };

        serializer.Deserialize(LayoutFilePath);
    }

    private void OnExit(object sender, RoutedEventArgs e) => Close();
}
```

Run your IDE:

```bash
dotnet run
```

---

## Adding Another Tool Panel in 3 Steps

1. **Define the ViewModel (`ViewModels/ProblemsViewModel.cs`):**
   ```csharp
   public sealed class ProblemsViewModel : ToolboxScreen
   {
       public ProblemsViewModel()
       {
           Id = "Problems";
           Title = "Problems";
           Shortcut = "Ctrl+Shift+M";
           Zone = DockZone.BottomRight;
       }
   }
   ```
2. **Register in `Bootstrapper.Configure()`:**
   ```csharp
   RegisterToolbox<ProblemsViewModel>();
   ```
3. **Add `Views/ProblemsView.xaml`:** Caliburn.Micro's `ViewLocator` automatically binds it via the existing implicit `DockableScreen` `DataTemplate`.

---

## Next Steps

- Explore async document close guards (`CanCloseAsync`), conductors, and event aggregation in [Caliburn.Micro Integration]({{ site.baseurl }}{% link guides/caliburn-micro.md %}).
- Explore `Microsoft.Extensions.DependencyInjection` (`AddDockLayoutService`) in [Tutorial: Dependency Injection App]({{ site.baseurl }}{% link tutorials/dependency-injection-app.md %}).
- Persist open documents, XML layouts, and lazy plugin panels in [Tutorial: Layout Persistence]({{ site.baseurl }}{% link tutorials/layout-persistence.md %}).
- Add runtime theme switching across all 18 built-in themes in [Tutorial: Styling & Theming]({{ site.baseurl }}{% link tutorials/styling-and-theming.md %}).