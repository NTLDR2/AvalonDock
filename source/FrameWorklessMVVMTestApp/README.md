# FrameWorklessMVVMTestApp

> [!CAUTION]
> **DISCLAIMER — ONLY FOR THOSE BOLD SOFTWARE ENGINEER HUMAN SOULS WHO DARE TO GO FRAMEWORKLESS:**  
> **`FrameWorklessMVVMTestApp`** intentionally builds a multi-document + multi-tool WPF docking application using **100% raw `.NET Framework 4.8` BCL types (`INotifyPropertyChanged`, `ICommand`, `ObservableCollection<T>`)**—**without `Caliburn.Micro`, without `CommunityToolkit.Mvvm`, without `AvalonDock.Mvvm` (`IDockLayoutService`), and without any third-party MVVM framework or XAML behavior library**.  
> Going **FrameWorkless** is **ONLY for those bold software engineer human souls who dare to go frameworkless** and knowingly choose to own every piece of low-level docking plumbing themselves: filtering `ActiveContent` so clicking tool panes never clears `ActiveDocument`, intercepting `DocumentClosing` and `Window.Closing` without shadowing `LayoutItem.CloseCommand`, synchronizing `ToolViewModel.IsVisible` around `LayoutAnchorableItem.SetDefaultBindings()` local-value precedence and `DetachedAnchorableWindow`, abstracting Win32 modal dialogs, and reattaching unsaved in-memory buffers after `XmlLayoutSerializer` loads.  
> **For standard production WPF applications**, use **[ExperimentalTestApp](../ExperimentalTestApp/README.md)**, **[AvalonDockCodeApp](../AvalonDockCodeApp/)**, **[ThemeSuperTestApp](../ThemeSuperTestApp/README.md)**, or **[CaliburnDockTestApp](../CaliburnDockTestApp/README.md)** (**Caliburn.Micro 6.0.15-beta** + `AvalonDock.Mvvm`).

> [!WARNING]
> **STRICT AI CODING AGENT ACTIVATION GATE — DO NOT USE BY DEFAULT:**  
> AI coding agents **MUST NOT** consult, copy, or apply code or documentation from `FrameWorklessMVVMTestApp` by default. `FrameWorklessMVVMTestApp` code and documentation may **ONLY** be used by AI agents if the user **explicitly prompts or instructs** the AI agent to:  
> 1. **Go FrameWorkless** (pure .NET BCL + WPF with zero MVVM frameworks or libraries), **OR**  
> 2. **Circumvent `Caliburn.Micro`** in an existing application that uses `Caliburn.Micro` in order to implement a unique feature or fix a peculiar AvalonDock/WPF edge case.

A modernized, zero-external-dependency reference sample for **AvalonDock v5** (NTLDR2 fork, `v5.1.0`) on **`.NET Framework 4.8` (`net48`)**, originating from Josh Smith's 2009 MSDN `Workspace` / `ViewModelBase` / `RelayCommand` pattern and Adolfo Marinucci's AvalonDock 2.0 rewrite (~2012).

> [!NOTE]
> **How this sample differs from its siblings:**
> - **`FrameWorklessMVVMTestApp` (this project):** 100% frameworkless pure-BCL **Mode-B (`DocumentsSource` + `AnchorablesSource`)** multi-document + 2-tool reference (`FileStatsViewModel` + `RecentFilesToolViewModel`), 3-way lockstep synchronization (`Open Documents` active-blue `ListBox` ↔ `AvalonDock` tabs ↔ dynamic `0..N` `_Window` single-checkmark menu), 18-theme live switching (`VS 2010` default), `%LOCALAPPDATA%` `XmlLayoutSerializer` persistence, and pure-WPF close/activation/visibility synchronizers (`0` NuGet packages).
> - **[ExperimentalTestApp](../ExperimentalTestApp/README.md):** Full IDE-style **Mode-A (`DockLayout` + `IDockLayoutService`)** reference on **Caliburn.Micro 6.0.15-beta** (`SimpleContainer`, 6-zone `IToolbox` panes, `IEventAggregator`, async close guards, 18 themes, and `XmlLayoutSerializer`).
> - **[CaliburnDockTestApp](../CaliburnDockTestApp/README.md):** Minimal document-only **Mode-B (`DocumentsSource`)** side-by-side harness on **Caliburn.Micro 6.0.15-beta** comparing `DockingManager` directly against inbox WPF `TabControl`.
> - **[AvalonDockCodeApp](../AvalonDockCodeApp/):** Flagship v5 `ToggleDockingManager` IDE demo on **Caliburn.Micro 6.0.15-beta** (`SimpleContainer` + `AvalonDock.Mvvm` `IDockLayoutService`).
> - **[ThemeSuperTestApp](../ThemeSuperTestApp/README.md):** 18-theme visual debugger, 6-tool profiler/auditor, dual-mode WPF/DWM screenshot stitcher, and Antigravity XML `AgentBridge`.

| | |
|:--|:---|
| **Target framework** | `net48` (singular `<TargetFramework>net48</TargetFramework>`, `Microsoft.NET.Sdk`) |
| **MVVM stack** | **100% FrameWorkless** — pure `.NET Framework 4.8` BCL (`INotifyPropertyChanged`, `ICommand`, `ObservableCollection<T>`); **zero** NuGet packages, **zero** `System.Text.Json` |
| **AvalonDock** | `AvalonDock` (`5.1.0`, `https://github.com/NTLDR2/AvalonDock`), `AvalonDock.Serializer.Xml`, and all 3 theme category packages (`Type1Legacy` [`VS 2010` default], `Type2Hybrid`, `Type3New` — **18 built-in themes**) |
| **UI chrome policy** | Strictly WPF / Windows OS system-default fonts, font sizes, and colors on modal dialogs (`SaveChangesWindow`, `AboutWindow`) |
| **Automated tests** | `FrameWorklessMVVMTestAppViewModelTests` & `FrameWorklessMVVMTestAppStaWindowTests` in `source/AutomationTest/AvalonDockTest/FrameWorklessMVVMTestAppTests.cs` (`Category!=FlaUI`) |

## AvalonDock v5 MVVM Modes: Mode B vs. Mode A

AvalonDock v5 supports two MVVM binding architectures on `DockingManager`:

| Dimension | Mode A: `DockLayout` + `IDockLayoutService` *(Standard Recommended)* | Mode B: Direct `DocumentsSource` + `AnchorablesSource` *(Used Here)* |
|:----------|:---------------------------------------------------------------------|:---------------------------------------------------------------------|
| **XAML Binding Surface** | `DockLayout="{Binding DockLayout}"` (`LayoutSyncBridge` owns `DocumentsSource`, `AnchorablesSource`, and `ActiveContent`) | `DocumentsSource="{Binding Files}"` + `AnchorablesSource="{Binding Tools}"` + `ActiveContent="{Binding ActiveDocument, Mode=TwoWay, Converter={StaticResource ActiveDocumentConverter}}"` |
| **Packages Required** | `AvalonDock` + `AvalonDock.Core` + `AvalonDock.Mvvm` (plus optional `Caliburn.Micro`) | `AvalonDock` (+ transitive `AvalonDock.Core` only; `Serializer.Xml` & `Themes.*` optional) |
| **ViewModel Contracts** | ViewModels implement `IDockable` / `IToolbox` (`Id`, `Title`, `CanClose`, `IsOpen`) | Plain pure-BCL `ViewModelBase` subclasses (`zero` AvalonDock interfaces in ViewModels) |
| **Initial Tool Placement** | `DockAlignmentStrategy` (`IToolDock.Alignment`) or `ToggleLayoutStrategy` (`IToolbox.Zone`) | Custom `ILayoutUpdateStrategy` (`LayoutInitializer` routing tools into named XAML `LayoutAnchorablePane`s) |
| **Close, Focus & Visibility Sync** | Built into `LayoutSyncBridge` + `IDockLayoutService` | Handled explicitly in the View layer via `DocumentCloseSynchronizer`, `DocumentActivationSynchronizer`, and `AnchorableVisibilitySynchronizer` |
| **Reference Sample** | [AvalonDockCodeApp](../AvalonDockCodeApp/), [ExperimentalTestApp](../ExperimentalTestApp/README.md), [ThemeSuperTestApp](../ThemeSuperTestApp/README.md) | **`FrameWorklessMVVMTestApp`** *(this project — frameworkless / edge-case reference)* |

### How `FrameWorklessMVVMTestApp` Solves the Five Classic Mode-B Traps

When you go frameworkless with `DocumentsSource` + `AnchorablesSource` (or bypass an MVVM framework around a specific `DockingManager` edge case), five subtle WPF/AvalonDock behaviors must be handled explicitly:

1. **Tool Focus vs. `ActiveDocument` (`ActiveDocumentConverter`):** Clicking a tool pane sets `DockingManager.ActiveContent` to that `ToolViewModel`. `ActiveDocumentConverter.ConvertBack` returns `Binding.DoNothing` whenever `value` is not a `FileViewModel` so `Workspace.ActiveDocument` remains pinned to the active editor tab.
2. **Three-Way Lockstep Synchronization (`Open Documents` ↔ `AvalonDock` Tabs ↔ Dynamic `0..N` `_Window` Menu):**
   - **Dynamic `_Window` Menu (`<= 1` Checkmark Always):** `_Window` binds `ItemsSource="{Binding Files}"` (`IsEnabled="{Binding HasOpenDocuments}"`) with `<TextBlock>` `HeaderTemplate` (so filenames containing `_` or `*` render verbatim) and `IsCheckable="False"` + `IsChecked="{Binding IsActiveDocument, Mode=OneWay}"`. `Workspace.SyncActiveDocumentFlags()` guarantees at most **1** `FileViewModel` has `IsActiveDocument == true` across split panes and floating windows (`0` when all tabs close), and clicking an already-active item never unchecks it.
   - **Active-Blue `Open Documents` `ListBox` & Double-Click Activation:** `OpenFilesListBox` binds `SelectedItem="{Binding SelectedOpenDocument, Mode=TwoWay}"`, auto-scrolls on selection changes, activates tabs on `ListBoxItem` **double-click** (`EventSetter`) or `Enter`, and uses a system-brush `ListBoxItem` `ControlTemplate` (`SystemColors.HighlightBrushKey` + `SystemColors.HighlightTextBrushKey`, `0` hardcoded hex colors) to override `PresentationFramework.Aero2`'s pale-grey `#3DDADADA` inactive-selection `MultiTrigger` while keyboard focus is in the editor.
   - **Re-Activating Tabs After Tool Focus (`DocumentActivationSynchronizer`):** `Workspace.ActivateDocument(doc)` raises `DocumentActivationRequested` even when `_activeDocument` already points to `doc` while a tool pane holds `DockingManager.ActiveContent`, restoring focus to docked, split, or floating document tabs.
3. **Unified `DocumentClosing` & `Window.Closing` (`DocumentCloseSynchronizer`):** Binding `<Setter Property="CloseCommand" .../>` on `LayoutDocumentItem` bypasses `DockingManager.DocumentClosing`. Leaving `CloseCommand` unset lets AvalonDock's native close pipeline fire `DocumentClosing` (`e.Cancel = true` on cancel) and `DocumentClosed` across tab `X`, middle-click, `Close All`, `Close All But This`, and floating windows, while `MainWindow.Closing` guards `Alt+F4` via `Workspace.ConfirmCloseAllDocuments()`.
4. **Local-Value Shadowing & `DetachedAnchorableWindow` (`AnchorableVisibilitySynchronizer`):** `LayoutAnchorableItem.SetDefaultBindings()` sets `Visibility` as a **local dependency property value** after applying container styles, shadowing any `<Setter Property="Visibility" .../>` in `PanesStyleSelector`. Meanwhile, singleton tools must set `CanClose = false` (`CanHide = true`) so clicking header `X` hides into `LayoutRoot.Hidden` instead of destroying the pane, and v5's standalone **"Window"** mode (`DetachedAnchorableWindow`) parks the `LayoutAnchorable` in `Hidden` (`anchorable.IsVisible == false`) with `anchorable.IsDetached = true`. `AnchorableVisibilitySynchronizer` bridges `ToolViewModel.IsVisible` ↔ `(anchorable.IsVisible || anchorable.IsDetached || manager.IsDetached(anchorable))` in pure WPF.
5. **XML Layout Rehydration & Unsaved Buffers (`WpfLayoutPersistenceService`):** `LayoutSerializationCallback` matches singleton tools by stable `ContentId` (`"FileStatsTool"`, `"RecentFilesTool"`), reconnects open `FileViewModel`s (preserving unsaved edits) or reopens disk files via `Workspace.Open(contentId)`, leaves missing paths `null` (`UnresolvedContentHandling.Remove`), and calls `ReattachMissingOpenDocuments()` so unsaved `"Noname N"` buffers absent from a saved or factory-reset XML snapshot stay hosted in `LayoutDocumentPane`.

## Building, Running & Testing

```powershell
# Build with warnings treated as errors (net48)
dotnet build source/FrameWorklessMVVMTestApp/FrameWorklessMVVMTestApp.csproj -c Release --warnaserror

# Launch desktop app
dotnet run --project source/FrameWorklessMVVMTestApp/FrameWorklessMVVMTestApp.csproj -c Release

# Run headless ViewModel + hosted STA window regression tests (always pass -m:1)
dotnet test source/AutomationTest/AvalonDockTest/AvalonDockTest.csproj -c Release --no-build --framework net48 --filter "FullyQualifiedName~FrameWorklessMVVMTestApp" -m:1
```

## What Each File Demonstrates

| File | Demonstrates |
|:-----|:-------------|
| [FrameWorklessMVVMTestApp.csproj](FrameWorklessMVVMTestApp.csproj) | `Microsoft.NET.Sdk` WPF project targeting singular `net48` (`AvalonDock.FrameWorklessMVVMTestApp`) with zero external NuGet dependencies and all 3 theme category packages. |
| [App.xaml](App.xaml), [App.xaml.cs](App.xaml.cs) | `OnStartup` composition root (no `StartupUri`) injecting pure-BCL services into `Workspace` and assigning `MainWindow.DataContext` **before** `InitializeComponent()`. |
| [ViewModelBase.cs](ViewModelBase.cs) | Pure-BCL `INotifyPropertyChanged` base with `[CallerMemberName]` `RaisePropertyChanged` and `EqualityComparer<T>.Default` `SetProperty<T>`. |
| [RelayCommand.cs](RelayCommand.cs) | Pure-BCL `RelayCommand` and generic `RelayCommand<T>` combining `CommandManager.RequerySuggested` with deterministic `RaiseCanExecuteChanged()` for headless NUnit tests. |
| [PaneViewModel.cs](PaneViewModel.cs), [ToolViewModel.cs](ToolViewModel.cs) | Shared dockable metadata (`Title`, `ContentId`, `IconSource`) and non-destructive tool defaults (`CanHide = true`, `CanClose = false`, `IsVisible = true`). |
| [FileViewModel.cs](FileViewModel.cs) | Document ViewModel separating disk loads from `ApplySavedPath(savedFullPath)`, maintaining `untitled://N` vs. full-path `ContentId`s, dynamic `*` dirty `Title`s, single-active `IsActiveDocument`, and `SaveCommand` / `SaveAsCommand` / `ActivateCommand`. |
| [FileStatsViewModel.cs](FileStatsViewModel.cs) | Bottom tool pane (`ContentId = "FileStatsTool"`) observing `Workspace.ActiveDocument` and `_observedDocument.PropertyChanged` for live `LineCount`, `CharacterCount`, `FileSize`, and `StatusText`. |
| [RecentFilesToolViewModel.cs](RecentFilesToolViewModel.cs) | Left tool pane (`ContentId = "RecentFilesTool"`) keeping `SelectedOpenDocument` synchronized in lockstep with `Workspace.ActiveDocument` alongside case-insensitive MRU `RecentFiles` history. |
| [AboutViewModel.cs](AboutViewModel.cs) | Pure-BCL ViewModel (`0` `System.Windows` references, `< 300` words) summarizing the frameworkless design, caution, and 6 AvalonDock v5 concepts. |
| [ThemeOption.cs](ThemeOption.cs) | Lazy cached catalog of all **18** built-in AvalonDock v5.1.0 themes across `Type1Legacy` (`VS 2010` default), `Type2Hybrid` (`VS 2013`), and `Type3New` (`VS 2015` / `2022` / `2026`). |
| [Workspace.cs](Workspace.cs) | Instance-composed root ViewModel (no static `Workspace.This`) owning `Files`, `Tools`, safe `Save`/`SaveAs`/`Close`/`ConfirmCloseAllDocuments`, layout commands, and `SelectedTheme`. |
| [LayoutInitializer.cs](LayoutInitializer.cs) | `ILayoutUpdateStrategy` routing `RecentFilesToolViewModel` into `RecentFilesPane` (left) and `FileStatsViewModel` into `ToolsPane` (bottom). |
| [PanesTemplateSelector.cs](PanesTemplateSelector.cs) | `DataTemplateSelector` resolving `FileViewTemplate`, `FileStatsViewTemplate`, and `RecentFilesViewTemplate` across docked, floating, and `DetachedAnchorableWindow` hosts. |
| [PanesStyleSelector.cs](PanesStyleSelector.cs) | `StyleSelector` targeting `LayoutAnchorableItem` and `LayoutDocumentItem` without shadowed `Visibility` / `IsSelected` / `IsActive` setters or `CloseCommand` overrides. |
| [Converters/ActiveDocumentConverter.cs](Converters/ActiveDocumentConverter.cs) | `IValueConverter` filtering `DockingManager.ActiveContent` (`Binding.DoNothing` for non-`FileViewModel` values). |
| [Dialogs/SaveChangesWindow.xaml](Dialogs/SaveChangesWindow.xaml), [Dialogs/AboutWindow.xaml](Dialogs/AboutWindow.xaml) | `CenterOwner` modal dialogs (`_Save` / `Do_n't Save` / `Cancel` and `F1` About) using strictly OS/WPF system-default fonts, sizes, and colors (`0` `BaseValueSource.Local` overrides). |
| [Services/DocumentCloseSynchronizer.cs](Services/DocumentCloseSynchronizer.cs) | Disposable pure-WPF adapter routing `DockingManager.DocumentClosing` and `DocumentClosed` through `Workspace.ConfirmCanClose` and `RemoveClosedDocument`. |
| [Services/DocumentActivationSynchronizer.cs](Services/DocumentActivationSynchronizer.cs) | Disposable pure-WPF adapter keeping `DockingManager` tabs (docked, split, or floating), `OpenFilesListBox`, and the dynamic `_Window` menu synchronized in three-way lockstep. |
| [Services/AnchorableVisibilitySynchronizer.cs](Services/AnchorableVisibilitySynchronizer.cs) | Disposable pure-WPF adapter keeping `ToolViewModel.IsVisible` synchronized across `Hide()`, `Show()`, `DetachedAnchorableWindow`, and XML layout restores. |
| [Services/WpfLayoutPersistenceService.cs](Services/WpfLayoutPersistenceService.cs) | `%LOCALAPPDATA%\AvalonDock\FrameWorklessMVVMTestApp` `XmlLayoutSerializer` service (`AutoLayout.xml`, `SavedLayout.xml`, `MemoryStream` `ResetLayout`, corrupt-XML recovery, and `ReattachMissingOpenDocuments()`). |
| [Services/PackIconHelper.cs](Services/PackIconHelper.cs) & Dialog Interfaces | Valid 3-comma `pack://application:,,,/FrameWorklessMVVMTestApp;component/...` frozen `BitmapImage` loader (safe in headless unit tests) plus `IFileDialogService`, `IDocumentClosePromptService`, `ILayoutPersistenceService`, and `IAboutDialogService`. |
| [MainWindow.xaml](MainWindow.xaml), [MainWindow.xaml.cs](MainWindow.xaml.cs) | `920×600` shell (`xmlns:avalonDock="https://github.com/NTLDR2/AvalonDock"`) with `Ctrl+N`/`O`/`S`/`Shift+S`/`W`/`F1` shortcuts, multi-line editor `TextBox` (`IgnoreTabControlKeyBindings="True"`), `AllowFloatingWindows="True"`, and `AllowDetachedWindows="True"`. |

## Six Core AvalonDock v5 MVVM Takeaways

1. **Collection-Driven Docking (`DocumentsSource` & `AnchorablesSource`):** Drive documents and multiple tool panes from `ReadOnlyObservableCollection<T>` properties with zero UI control references in ViewModels.
2. **ViewModel → View Resolution (`PanesTemplateSelector` vs. Implicit `DataTemplate`s):** `DataTemplateSelector.SelectTemplate(item, container)` receives the ViewModel (`item`) in both docked/floating panes and `DetachedAnchorableWindow`, whereas `DockingManager.LayoutItemTemplate` sees different `DataContext` types across hosts.
3. **Container Metadata Without Precedence Traps (`PanesStyleSelector`):** Bind `Title`, `ContentId`, `IconSource`, `ToolTip`, `Description`, `CanHide`, and `CanClose` (`false` on tools), while leaving `Visibility`, `IsSelected`, `IsActive`, and `CloseCommand` unset on container styles.
4. **Three-Way Active Document Sync (`ActiveDocumentConverter` + `DocumentActivationSynchronizer`):** Filter `ActiveContent` in Mode B whenever `AnchorablesSource` tools coexist with documents, maintain a single `IsActiveDocument` flag across `Files` for the dynamic `0..N` `_Window` menu (`IsCheckable="False"`), and override `Aero2`'s inactive-grey `ListBoxItem` `MultiTrigger` with `SystemColors.HighlightBrushKey` so `Open Documents` tracks active tabs visually.
5. **Multi-Pane `ILayoutUpdateStrategy` (`LayoutInitializer`):** Route heterogeneous tool ViewModels into named XAML `LayoutAnchorablePane` targets without coupling ViewModels to `AvalonDock.Layout`.
6. **Defensive `%LOCALAPPDATA%` XML Persistence & 18 Themes:** Save layouts in `MainWindow.Closing` (before floating/detached windows tear down), guard `Deserialize` with `try`/`catch`, reattach unsaved buffers after load/reset, and instantiate themes lazily via `ThemeOption`.

## Companion Documentation

- **Scoped AI Coding Rules & Activation Gate:** [AGENTS.md](AGENTS.md)
- **Complete Technical Spec & Applied Fixes (Iterations 1–11.2):** [99_FrameWorklessMVVMTestApp-Updated-Technicals-and-Applied-Fixes.md](99_FrameWorklessMVVMTestApp-Updated-Technicals-and-Applied-Fixes.md)
- **Repository Root Guide & v5 Docs:** [../../AGENTS.md](../../AGENTS.md), [../../documentation/guides/mvvm.md](../../documentation/guides/mvvm.md), [../../documentation/tutorials/layout-persistence.md](../../documentation/tutorials/layout-persistence.md)