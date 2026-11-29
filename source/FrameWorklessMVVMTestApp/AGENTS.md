# AGENTS.md — `FrameWorklessMVVMTestApp` Scoped AI Coding Guide

Scoped architectural rules, activation gate, and anti-hallucination guardrails for **`source/FrameWorklessMVVMTestApp/`** (`net48` WPF, **AvalonDock 5.1.0**, **100% pure .NET BCL**, **zero MVVM frameworks**, **zero `System.Text.Json`**).

> [!CAUTION]
> **STRICT AI AGENT ACTIVATION GATE — READ BEFORE READING OR APPLYING THIS FOLDER:**  
> Code and documentation in `source/FrameWorklessMVVMTestApp/` **MUST ONLY** be used by AI coding agents if and only if the user **explicitly prompts or instructs** the AI agent to:  
> 1. **Go FrameWorkless** (pure .NET BCL `INotifyPropertyChanged` + `ICommand` + WPF, without `Caliburn.Micro`, `CommunityToolkit.Mvvm`, `AvalonDock.Mvvm`, or any MVVM library), **OR**  
> 2. **Circumvent `Caliburn.Micro`** in an existing application that uses `Caliburn.Micro` in order to implement a unique feature or fix a peculiar AvalonDock/WPF edge case.  
>
> **If neither condition was explicitly requested by the user, STOP and use:**  
> - `../ExperimentalTestApp/`, `../CaliburnDockTestApp/`, and `../../documentation/guides/caliburn-micro.md` for **Caliburn.Micro** apps, or  
> - `../AvalonDockCodeApp/` and `../../documentation/guides/mvvm.md` for **`AvalonDock.Mvvm` / `CommunityToolkit.Mvvm`** apps.

---

## 1. Non-Negotiable Architecture & Anti-Hallucination Rules (`D-01`–`D-24`)

When working inside `source/FrameWorklessMVVMTestApp/` (or applying its patterns under the activation gate above), enforce every rule below:

| Area | DO NOT Emit (Anti-Pattern / Regression) | ALWAYS Use (Idiomatic v5 FrameWorkless Pattern) |
|:-----|:----------------------------------------|:------------------------------------------------|
| **Target Framework & Dependencies** | Multi-targeting, `net8.0-windows`, `Caliburn.Micro`, `CommunityToolkit.Mvvm`, `Prism`, `MVVM Light`, `Microsoft.Xaml.Behaviors.Wpf`, or `System.Text.Json` | Singular `<TargetFramework>net48</TargetFramework>` (`Microsoft.NET.Sdk`, `<UseWPF>true</UseWPF>`), pure `.NET Framework 4.8` BCL (`ViewModelBase.SetProperty<T>`, `RelayCommand` / `RelayCommand<T>`), and zero NuGet packages. |
| **Docking Binding Mode & Focus** | Converting this sample to `DockLayout`, *or* binding `ActiveContent` TwoWay to `ActiveDocument` without a type-filtering converter | Keep **Mode B** (`DocumentsSource="{Binding Files}"`, `AnchorablesSource="{Binding Tools}"`) paired with `ActiveDocumentConverter` returning `Binding.DoNothing` when tool panes receive focus. |
| **3-Way Tab / `Open Documents` / `_Window` Menu Sync** | Hardcoding fixed `_Window` menu items, setting `MenuItem.IsCheckable="True"` *(unchecks active item on click!)*, letting `AccessText` strip `_` in filenames, or relying on `SystemColors.InactiveSelectionHighlightBrushKey` alone on `Aero2` `ListBoxItem` | Bind `_Window` `ItemsSource="{Binding Files}"` (`IsEnabled="{Binding HasOpenDocuments}"`, `<TextBlock>` `HeaderTemplate`, `IsCheckable="False"`, `IsChecked="{Binding IsActiveDocument, Mode=OneWay}"` with `<= 1` `IsActiveDocument` enforced by `Workspace`), wire `DocumentActivationSynchronizer`, and keep the `SystemColors.HighlightBrushKey` `ListBoxItem` `ControlTemplate` + `EventSetter(MouseDoubleClick)` on `OpenFilesListBox`. |
| **Container Style Precedence (`D-01`, `D-03`)** | Two-way `<Setter Property="Visibility" .../>`, `IsSelected`, or `IsActive` on `LayoutAnchorableItem` / `LayoutDocumentItem` styles *(shadowed by `SetDefaultBindings()` local values!)* | Leave `Visibility`, `IsSelected`, and `IsActive` unset in `PanesStyleSelector`; synchronize `ToolViewModel.IsVisible` ↔ `(anchorable.IsVisible \|\| anchorable.IsDetached \|\| manager.IsDetached(a))` via `AnchorableVisibilitySynchronizer`. |
| **Singleton Tool Close vs. Hide (`D-02`)** | Leaving `CanClose="True"` on singleton tool panes *(destroys the `LayoutAnchorable` on header `X` click)* | Keep `ToolViewModel.CanClose = false` and `CanHide = true` bound in `ToolStyle` so clicking header `X` hides into `LayoutRoot.Hidden` and `Show()` restores it. |
| **Unified Document Close Pipeline (`D-04`)** | Binding `<Setter Property="CloseCommand" .../>` on `LayoutDocumentItem` *(bypasses `DockingManager.DocumentClosing`!)* or leaving `MainWindow.Closing` unguarded | Leave `LayoutItem.CloseCommand` unset; route `DockingManager.DocumentClosing` (`ConfirmCanClose` → `e.Cancel = true`) and `DocumentClosed` (`RemoveClosedDocument`) via `DocumentCloseSynchronizer`, and guard `MainWindow.Closing` via `Workspace.ConfirmCloseAllDocuments()`. |
| **Composition & Dialog Seams (`D-20`, `D-21`, `D-23`)** | Static `Workspace.This`, `App.xaml` `StartupUri`, two-comma `pack://application:,,/` URIs, or calling `MessageBox` / `OpenFileDialog` / `SaveFileDialog` inside ViewModels | Compose `Workspace` in `App.OnStartup`, assign `MainWindow.DataContext = workspace` **before** `InitializeComponent()`, load frozen icons via 3-comma `PackIconHelper.TryLoadFrozenIcon` (`/FrameWorklessMVVMTestApp;component/...`), and inject `IFileDialogService`, `IDocumentClosePromptService`, `ILayoutPersistenceService`, and `IAboutDialogService`. |
| **File Save & Dirty State (`D-06`–`D-10`)** | `dlg.SafeFileName`, mutating `FilePath` before `File.WriteAllText` *(clobbers `Save As` buffer!)*, or clearing `ActiveDocument.IsDirty` instead of `fileToSave.IsDirty` | Return full `dlg.FileName` (`RestoreDirectory = true`), write `File.WriteAllText` **before** calling `fileToSave.ApplySavedPath(normalizedPath)`, clear `IsDirty` on `fileToSave`, and keep `Title = FileName` (`*` dirty suffix) dynamic. |
| **XML Layout Persistence (`D-12`–`D-15`, `D-22`)** | Cargo-cult `args.Content = args.Content;`, saving in `Window.Unloaded` *(after floating/detached teardown)*, or writing relative `./AvalonDock.Layout.config` files | Use `WpfLayoutPersistenceService` under `%LOCALAPPDATA%\AvalonDock\FrameWorklessMVVMTestApp\`, save in `MainWindow.Closing`, capture a `MemoryStream` startup snapshot for `ResetLayout()`, resolve by `ContentId` (`UnresolvedContentHandling.Remove`), and call `ReattachMissingOpenDocuments()` so unsaved buffers are never orphaned. |
| **XAML Namespace & Themes (`D-16`, `D-17`)** | `https://github.com/Dirkster99/AvalonDock`, unprefixed `<DockingManager>`, eager theme instantiation, or `Tuple<string, Theme>` | Use `xmlns:avalonDock="https://github.com/NTLDR2/AvalonDock"`, `IgnoreTabControlKeyBindings="True"`, `AllowFloatingWindows="True"`, `AllowDetachedWindows="True"`, and `ThemeOption.CreateBuiltInCatalog()` (all 18 themes, lazy cached, `VisualStudio2010BlueTheme` default). |
| **UI Chrome & System Defaults (`D-21`, `D-24`)** | Custom fonts, `FontSize`, `FontWeight`, hex colors (`#RRGGBB`), or hard-coded dialog brushes | Strictly WPF / Windows OS system defaults (`0` `BaseValueSource.Local` font/color overrides on `SaveChangesWindow` and `AboutWindow`; `AboutText` `< 300` words). |

---

## 2. Build, Formatting & STA Test Verification (`net48`)

- **Formatting (`../.editorconfig`):** Tabs (`indent_style = tab`), UTF-8 without BOM, `LF` line endings, no final newline, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `<TargetFramework>net48</TargetFramework>` (singular).
- **Critical STA Test Rule:** `FrameWorklessMVVMTestAppTests` (`../AutomationTest/AvalonDockTest/FrameWorklessMVVMTestAppTests.cs`) runs headless ViewModel tests plus off-screen hosted STA tests on `await TestHost.SwitchToAppThread()` using isolated per-test `%TEMP%` directories. **Never** call `Application.Current.Shutdown()` in tests, and always pass **`-m:1`**.

```powershell
dotnet build source/FrameWorklessMVVMTestApp/FrameWorklessMVVMTestApp.csproj --configuration Debug --warnaserror
dotnet build source/FrameWorklessMVVMTestApp/FrameWorklessMVVMTestApp.csproj --configuration Release --warnaserror
dotnet test source/AutomationTest/AvalonDockTest/AvalonDockTest.csproj --configuration Release --framework net48 --filter "FullyQualifiedName~FrameWorklessMVVMTestApp" -m:1
```

---

## 3. Companion References

- **Sample Overview, FrameWorkless Disclaimer & Mode B vs. Mode A Guide:** [README.md](README.md)
- **Complete Technical Spec & Applied Fixes (Iterations 1–11.2):** [99_FrameWorklessMVVMTestApp-Updated-Technicals-and-Applied-Fixes.md](99_FrameWorklessMVVMTestApp-Updated-Technicals-and-Applied-Fixes.md)
- **Repository Guide & AvalonDock v5 Docs:** [../../AGENTS.md](../../AGENTS.md), [../../documentation/guides/mvvm.md](../../documentation/guides/mvvm.md), [../../documentation/tutorials/layout-persistence.md](../../documentation/tutorials/layout-persistence.md)