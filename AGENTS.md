# AGENTS.md — AvalonDock v5 Guide for Humans & AI Coding Agents

Authoritative technical orientation for **AvalonDock v5** (`v5.1.0` on `master`, NuGet prefix `Dirkster.AvalonDock*`).

> [!IMPORTANT]
> **Documentation & Internals Sources of Truth:**
> - **v5.1.0 Fork User & API Docs (`documentation/`):** Authoritative 41-page documentation site deployed by `.github/workflows/docs.yml`. Explicitly distinguishes `Upstream v5.0.0`–`v5.1.0` changes from `NTLDR2 Fork v5.1.0` changes.
> - **Engine Internals Skill (`.agents/skills/avalondock-internals/SKILL.md`):** Complete 9-part deep dive into AvalonDock's internal architecture and invariants—always read before editing `source/Components/*`.
> - **Fork Roadmap & Caliburn.Micro AI Reference (`ROADMAP.md`):** Vendoring roadmap for [NTLDR2/SomaFrameQD](https://github.com/NTLDR2/SomaFrameQD), architectural spec for `AvalonDock.Mvvm.CaliburnMicro` (paired with [NTLDR2/Caliburn.Micro](https://github.com/NTLDR2/Caliburn.Micro)), and planned **`AvalonDox`** rebranding.

---

## Table of Contents

1. [What Is AvalonDock v5?](#1-what-is-avalondock-v5)
2. [v4 → v5 Differences & LLM Anti-Hallucination Guardrails](#2-v4--v5-differences--llm-anti-hallucination-guardrails)
3. [Package & Layer Architecture (8 NuGet Packages)](#3-package--layer-architecture-8-nuget-packages)
4. [How AvalonDock v5 Works — Core Invariants & Internals Skill](#4-how-avalondock-v5-works--core-invariants--internals-skill)
5. [Build, Test & Verification Commands](#5-build-test--verification-commands)
6. [Testing Architecture & Critical STA / FlaUI Rules](#6-testing-architecture--critical-sta--flaui-rules)
7. [Code Style, Static Analysis & Commit Conventions](#7-code-style-static-analysis--commit-conventions)
8. [Repository & Documentation Lookup Map](#8-repository--documentation-lookup-map)
9. [Vibecoding Pitfalls Checklist](#9-vibecoding-pitfalls-checklist)

---

## 1. What Is AvalonDock v5?

AvalonDock is a WPF document and tool-window docking layout system (`https://github.com/NTLDR2/AvalonDock` XAML namespace in this fork, Ms-PL license) built around six v5 pillars:

1. **Strict UI-Agnostic / WPF Split, Zero `System.Text.Json` & Zero OOB Bloat:** `Core`, `Mvvm`, `DependencyInjection` (`Abstractions` `2.1.1+`, zero transitive OOB deps), and `Serializer.Xml` target **`netstandard2.0`** (zero WPF deps); WPF packages, samples, and tests target **`net48`** (Windows 7 SP1 64-bit–Windows 11, **zero `System.Text.Json` and zero Microsoft OOB BCL DLLs**).
2. **Two Root Controls:** **`DockingManager`** (classic VS 4-edge auto-hide flyouts, tabbed documents, splits, `DocumentsSource`/`AnchorablesSource`, `DockLayout`) and **`ToggleDockingManager`** *(subclasses `DockingManager`)* (VS Code / Rider 6-zone click-to-toggle sidebars, `DockLayoutPriority`, `IToolbox.Shortcut`, 6-zone drag overlay).
3. **First-Class Caliburn.Micro, MVVM & DI:** First-class **Caliburn.Micro `6.0.15-beta`** hosting (`AvalonDockCodeApp`, `ExperimentalTestApp`, `ThemeSuperTestApp`, `CaliburnDockTestApp`), zero-dependency `AvalonDock.Mvvm` (`IDockLayoutService` + `SideToggleManager`), and `services.AddDockLayoutService(dock => ...)` (`AvalonDock.DependencyInjection`).
4. **DTO XML Persistence:** Bidirectional mapping between `LayoutRoot` and 17 plain DTOs (`AvalonDock.Core.Serialization.Dto`), powering `XmlLayoutSerializer` (`Dirkster.AvalonDock.Serializer.Xml`, v4 XML backward-compatible) and custom `LayoutSerializerBase` subclasses.
5. **Dual Multi-Window Modes:** Owned borderless tear-off floating windows (`LayoutFloatingWindowControl`, gated by `AllowFloatingWindows`) **plus** unowned top-level OS tool windows with taskbar entries (`DetachedAnchorableWindow` / **"Window"** mode, gated by `AllowDetachedWindows`).
6. **Modernized 3-Tier Theme Engine:** 3 zero-dependency theme category packages (`AvalonDock.Themes.Type1Legacy` [Aero, Expression, Metro, VisualStudio2010-Blue], `AvalonDock.Themes.Type2Hybrid` [VS2013], and `AvalonDock.Themes.Type3New` [VS2015/2022/2026 + `VsTheme`]; *`Themes.Arc` is removed in the NTLDR2 fork*) + built-in `GenericTheme` (`Type1Legacy`) and abstract `Theme`/`DictionaryTheme` (`AvalonDock.Themes`), styling both `DockingManager` and `ToggleDockingManager` with live runtime switching.

---

## 2. v4 → v5 Differences & LLM Anti-Hallucination Guardrails

AI models trained on older repositories frequently emit **AvalonDock v4** (or removed early-v5) code. Always apply the current **v5** patterns below:

| Area | Legacy / Removed Pattern (DO NOT USE) | Current v5 Pattern (USE THIS) |
| :--- | :--- | :--- |
| **XML Serializer Package & Namespace** | Bundled in `Dirkster.AvalonDock` under `using AvalonDock.Layout.Serialization;` | Extracted to **`Dirkster.AvalonDock.Serializer.Xml`** under `using AvalonDock.Serializer.Xml;` + `using AvalonDock.Core;` |
| **Removed `System.Text.Json` Modules** | Referencing `System.Text.Json` or `Dirkster.AvalonDock.Serializer.Json` | **Surgically removed** to prevent `System.Text.Json` DLL hell on `net48`. Never re-introduce `System.Text.Json`. Use `Dirkster.AvalonDock.Serializer.Xml` (`Themes.Type3New` & `Themes.Type2Hybrid` ship refactored to pure zero-dependency C#) |
| **Custom Serialization Hooks** | `IXmlSerializable` (`ReadXml` / `WriteXml` on `LayoutRoot`, `LayoutContent`, etc.) | **`IXmlSerializable` is removed** from all layout classes. Subclass `AvalonDock.Core.LayoutSerializerBase` (`SerializeCore` / `DeserializeCore` over `LayoutRootDto`) |
| **Serialization Callback Model Type** | `args.Model` typed as WPF `LayoutContent` | `args.Model` typed as UI-agnostic `ISerializableLayoutContent` (`AvalonDock.Core.Serialization`) |
| **Unresolved Deserialized Anchorables** | Left indefinitely in `LayoutRoot.Hidden` | **Removed by default** (`UnresolvedContentHandling.Remove` → `RemoveFromLayout()`). Opt into `UnresolvedContentHandling.Hide` globally or per-item on `args` for lazy-loaded plugins |
| **Serialized `ToolTip`** | Written as an XML attribute | **Not serialized** in v5 (ignored when loading v4 XML). Bind `ToolTip` in XAML styles, templates, or ViewModels |
| **XAML XML Namespace URI** *(NTLDR2 Fork)* | `xmlns:avalonDock="https://github.com/Dirkster99/AvalonDock"` *(upstream v4/v5 URI — removed in this fork)* | **`xmlns:avalonDock="https://github.com/NTLDR2/AvalonDock"`** across core `AvalonDock` and all 3 theme category assemblies (`18` built-in themes + `{avalonDock:VsTheme}`) |
| **Custom XAML Dictionary Merges** | Merging `/AvalonDock.Themes.VS2013;component/DarkBrushs.xaml` or old per-skin assemblies (or removed `Themes.Arc` / renamed `VS2010Theme`) | **Consolidated into 3 category assemblies in NTLDR2 fork** (`Themes.Type2Hybrid` lazily builds dictionaries from embedded `.vstheme.gz` resources, `Themes.Arc` is removed, and `VS2010Theme` is hard-renamed to `VisualStudio2010BlueTheme` / `"VisualStudio2010-Blue"`). Subclass `DictionaryTheme` / `VsTheme` and override `CreateResourceDictionary()` (`Type3New.Themes.ResourceKeys` or `Type2Hybrid.Themes.ResourceKeys`), or base XAML merges on `/AvalonDock.Themes.Type1Legacy;component/Themes/Expression/DarkTheme.xaml` (or `/AvalonDock.Themes.Type3New;component/Themes/VS2022/Generic.xaml`) — always freeze constant brushes/geometries (`po:Freeze="True"` / `Freeze()`) |
| **Theme Namespaces** | Putting concrete themes directly in `AvalonDock.Themes` or `AvalonDock.Themes.VS` | Abstract `Theme` and `DictionaryTheme` live in root **`AvalonDock.Themes`**; concrete URI themes (`GenericTheme`, `VisualStudio2010-Blue`, `Expression*`, `Metro`, `Aero`) live in **`AvalonDock.Themes.Type1Legacy`**; `Vs2013*Theme` live in **`AvalonDock.Themes.Type2Hybrid`**; `VsTheme`, `VS2015*`, `VS2022*`, and `VS2026*` live in **`AvalonDock.Themes.Type3New`** |
| **MVVM Identifier Property Name** | Ad-hoc `ContentId` property on custom VMs (or removed `AvalonDock.Mvvm.CommunityToolkit`) | `IDockable` / `DockableBase` / `ToolboxBase` name their ID **`Id`** (`AvalonDock.Mvvm.CommunityToolkit` is surgically removed in this fork), while WPF `LayoutItem` names its DP **`ContentId`**. In `LayoutItemContainerStyle`, bind `<Setter Property="ContentId" Value="{Binding Model.Id}" />` |
| **DI Registration** | Early preview `services.AddToolbox<T>()` / `AddToggleDockOptions(...)` | Consolidated builder: `services.AddDockLayoutService(dock => { dock.ConfigureToggleDock(...); dock.ConfigureDocking(...); dock.AddToolbox<T>(); })` |
| **Document Body Template Property** | Inventing `DockingManager.DocumentTemplate` (does not exist) | Use `DockingManager.LayoutItemTemplate`, `LayoutItemTemplateSelector`, or implicit `<DataTemplate DataType="{x:Type ...}">` resources |
| **Adding vs Showing Anchorables** | Calling `Show()` on a brand-new unparented `LayoutAnchorable` | `anchorable.AddToLayout(dockManager, strategy)` inserts a **new unparented** anchorable (`Parent == null`); `anchorable.Show()` restores a **hidden** anchorable (`IsHidden == true` in `Layout.Hidden`) |
| **Target Frameworks** | `net40`, `net452`, `netcoreapp3.1`, `net5.0-windows`, `net8.0-windows` | `net48` exclusively (WPF packages, samples & tests); `netstandard2.0` (Core/MVVM/DI/Serializer.Xml) |
| **Source Binding Suspension** | `SuspendDocumentsSourceBinding` / `SuspendAnchorablesSourceBinding` as fields | Public `bool` **properties** (`{ get; set; }`) on `DockingManager` and `IDockingManager` |
| **Caliburn.Micro Hosting** *(NTLDR2 Fork)* | `Caliburn.Micro` `4.0.x-rc`, `#if CALIBURN_ASYNC` shims, `DisplayRootViewFor<T>()`, `OnInitializeAsync`/`OnActivateAsync` (`[Obsolete]`), hand-written `RelayCommand`, `DocumentsSource="{Binding Items}"` with unfiltered `ActiveContent` ↔ `ActiveItem`, or guarded `<cal:ActionMessage>` directly on `<Window>` | Caliburn.Micro `6.0.15-beta`, `await DisplayRootViewForAsync<T>()`, `OnInitializedAsync`/`OnActivatedAsync`, actions (`cal:Message.Attach`, `x:Name`, and `KeyTrigger` + `cal:ActionMessage` on a leaf `FrameworkElement` so `ApplyAvailabilityEffect` never sets `Window.IsEnabled = false`), `DockLayout` + `IDockLayoutService`, closes routed from `DocumentClosing` to `IConductor.CloseItemAsync` — see `source/ExperimentalTestApp` and `documentation/guides/caliburn-micro.md` |
| **Hosting Views by ViewModel Type** | `DockingManager.LayoutItemTemplate` with `cal:View.Model="{Binding}"` or `{Binding Content}` | Implicit `<DataTemplate DataType="{x:Type MyDockableBase}">`. Themes apply `LayoutItemTemplate` with `DataContext` = the inner `LayoutItem.View` presenter in docked/floating panes but = the ViewModel in `DetachedAnchorableWindow` |
| **`FrameWorklessMVVMTestApp` AI Scope Gate** *(NTLDR2 Fork)* | Consulting, copying, or applying `source/FrameWorklessMVVMTestApp/` (`DocumentsSource` + hand-rolled `RelayCommand` + manual WPF event synchronizers) by default when building or modifying standard AvalonDock v5 or Caliburn.Micro apps | **ONLY** use `source/FrameWorklessMVVMTestApp/` code and documentation if the user **explicitly prompts or instructs** the AI agent to **(1) go FrameWorkless** (pure BCL + WPF without `Caliburn.Micro`, `CommunityToolkit.Mvvm`, or `AvalonDock.Mvvm`) **OR (2) circumvent `Caliburn.Micro`** in an existing Caliburn.Micro application in order to implement a unique feature or fix a peculiar edge case. Otherwise use `AvalonDock.Mvvm` (`DockLayout`) or `source/AvalonDockCodeApp` / `source/ExperimentalTestApp` / `source/CaliburnDockTestApp` |
| **`TestApp` Legacy WinForms & FlaUI Gate** *(NTLDR2 Fork)* | Reading or copying `source/TestApp/` when designing/implementing `AvalonDock` ↔ `Caliburn.Micro` BCL/bridge libraries or modern MVVM apps, or deleting/renaming `TestApp` tabs casually | `source/TestApp/` (~2012 Xceed code-behind + `WindowsFormsHost` WinForms interop) exists **solely** as the target executable coupled to `FlaUITestBase` (`Category=FlaUI`). **Exclude `source/TestApp/` from the context window** during `AvalonDock` ↔ `Caliburn.Micro` BCL/bridge work (see `source/TestApp/README.md` & `source/TestApp/AGENTS.md`) |

---

## 3. Package & Layer Architecture (8 NuGet Packages)

```text
Host App
  ├── AvalonDock.DependencyInjection (netstandard2.0, M.E.DI.Abstractions 2.1.1+, 0 OOB deps) ──► AvalonDock.Mvvm + AvalonDock.Core
  ├── AvalonDock.Mvvm (netstandard2.0, zero external deps) ──► AvalonDock.Core
  ├── AvalonDock.Serializer.Xml (netstandard2.0, zero external deps) ──► AvalonDock.Core
  ├── AvalonDock.Themes.{Type1Legacy,Type2Hybrid,Type3New} (WPF, net48) ──► AvalonDock
  └── AvalonDock (WPF: DockingManager, ToggleDockingManager, Layout*, Controls*) ──► AvalonDock.Core
```

| Project (`source/Components/…`) | NuGet Package | TFM | Primary Namespace(s) |
| :--- | :--- | :--- | :--- |
| `AvalonDock.Core` | `Dirkster.AvalonDock.Core` | `netstandard2.0` | `AvalonDock.Core`, `AvalonDock.Core.Events`, `AvalonDock.Core.Serialization`, `AvalonDock.Core.Serialization.Dto`, `AvalonDock.Controls` *(pure geometry rules)* |
| `AvalonDock` | `Dirkster.AvalonDock` | `net48` | `AvalonDock`, `AvalonDock.Layout`, `AvalonDock.Controls`, `AvalonDock.Themes`, `AvalonDock.Themes.Type1Legacy`, `AvalonDock.Converters`, `AvalonDock.Commands`, `AvalonDock.Serialization` |
| `AvalonDock.Mvvm` | `Dirkster.AvalonDock.Mvvm` | `netstandard2.0` | `AvalonDock.Mvvm` |
| `AvalonDock.DependencyInjection` | `Dirkster.AvalonDock.DependencyInjection` | `netstandard2.0` | `AvalonDock.DependencyInjection` |
| `AvalonDock.Serializer.Xml` | `Dirkster.AvalonDock.Serializer.Xml` | `netstandard2.0` | `AvalonDock.Serializer.Xml` |
| `AvalonDock.Themes.Type1Legacy` | `Dirkster.AvalonDock.Themes.Type1Legacy` | `net48` | `AvalonDock.Themes.Type1Legacy`, `AvalonDock.Themes.Type1Legacy.Controls` |
| `AvalonDock.Themes.Type2Hybrid` | `Dirkster.AvalonDock.Themes.Type2Hybrid` | `net48` | `AvalonDock.Themes.Type2Hybrid`, `AvalonDock.Themes.Type2Hybrid.Themes` |
| `AvalonDock.Themes.Type3New` | `Dirkster.AvalonDock.Themes.Type3New` | `net48` | `AvalonDock.Themes.Type3New`, `AvalonDock.Themes.Type3New.Themes` |

---

## 4. How AvalonDock v5 Works — Core Invariants & Internals Skill

> [!IMPORTANT]
> **Read `.agents/skills/avalondock-internals/SKILL.md` (`avalondock-internals` skill) before modifying `source/Components/*`, debugging layout/focus/MVVM/windowing/serialization issues, or writing complex STA docking tests.**

Key invariants covered in full in `.agents/skills/avalondock-internals/SKILL.md`:
1. **Model-First Parallel Trees:** MVVM `IRootDock` ↔ logical `LayoutRoot` (7 branches; `LayoutRoot` and `LayoutFloatingWindow` inherit `LayoutElement`, **not** `LayoutGroup<T>`) ↔ visual `ILayoutControl`s.
2. **`LayoutItem` & `LogicalChildren` Depth Order:** `LayoutItem` (`DataContext = this`, `Model = Content`, single `View` `ContentPresenter`, `SetCurrentValue` seeding); `DockingManager.LogicalChildren` sorts by **descending visual depth** (`InternalAddLogicalChild` / `InternalRemoveLogicalChild`) so inheritable DPs reach inner views.
3. **Grids & Tab Virtualization:** `LayoutGridControl<T>` + `LayoutGridResizerControl` splitters; `TabControlEx` (`PART_ItemsHolder` virtualization, `IgnoreTabControlKeyBindings`).
4. **MVVM Sync & Placement:** `LayoutSyncBridge` (`_contentToSide` recorded *before* `_anchorableModels.Add`; one-way `IRootDock` window policy sync), `ILayoutUpdateStrategy` (`DockAlignmentStrategy` / `ToggleLayoutStrategy`), and `ILayoutEngine` (`DefaultLayoutEngine` / `ToggleLayoutEngine`).
5. **`ToggleDockingManager` 6-Zone Sidebars:** Two vertical `DockPanel` rails hosting 6 `ToggleDockButtonBar`s (`ToggleDockBar_LeftTop`..`BottomRight`), exclusive-per-zone / simultaneous-across-zones toggling, saved-layout-safe `IToolbox.IsOpen` sync, and host-window `IToolbox.Shortcut` `KeyBinding`s.
6. **Dual Windowing & Airspace:** Tear-off `LayoutFloatingWindowControl` (`AllowFloatingWindows`) vs standalone unowned `DetachedAnchorableWindow` (`AllowDetachedWindows`, single-presenter `View` transfer + off-screen monitor clamping); single reused `OverlayWindow` per host (`ContentDocking` fired *before* mutation); `FocusElementManager` + `LayoutAutoHideWindowControl : HwndHost`.
7. **DTO XML Serialization & Themes:** `LayoutDtoMapper` (`LayoutRoot` ↔ 17 DTOs), `XmlLayoutSerializer` (v4 encoding & `"True"`/`"False"` normalization), `FixupLayout` (`PreviousContainerId` relinking on content & `LayoutAnchorGroup`, `UnresolvedContentHandling.Remove` → `RemoveFromLayout()`, `CollectGarbage()`), and live `Theme` / `DictionaryTheme` (`Type1Legacy`, `Type2Hybrid`, `Type3New` `ResourceKeys`) switching.

---

## 5. Build, Test & Verification Commands

### Prerequisites
- **OS & SDKs:** Windows (`UseWPF=true`), `.NET 8.0` SDK (`LangVersion` 12; NUnit pinned to 4.3.x so `Assert.Multiple`/`Throws` lambdas stay unambiguous without C# 13 overload priority) + `.NET Framework 4.8` targeting pack.
- **Solution:** `source/AvalonDock.sln` (`TreatWarningsAsErrors=true` in `source/Directory.Build.props`).

### Build & Test Commands
Always pass **`-m:1`** to `dotnet test` (WPF STA dispatchers cannot run in parallel):

```powershell
dotnet restore source/AvalonDock.sln
dotnet build source/AvalonDock.sln --configuration Release --no-restore --warnaserror

# Unit & STA layout regression tests (run first):
dotnet test source/AvalonDock.sln --configuration Release --no-build --filter "Category!=FlaUI" -m:1

# Single fixture during iteration:
dotnet test source/AutomationTest/AvalonDockTest/AvalonDockTest.csproj --configuration Release --no-build --framework net48 --filter "FullyQualifiedName~LayoutSyncBridgeTests" -m:1

# FlaUI desktop UIA3 tests (launches TestApp.exe / AvalonDockCodeApp.exe on an interactive desktop):
dotnet test source/AvalonDock.sln --configuration Release --no-build --filter "Category=FlaUI" --framework net48 -m:1
```

---

## 6. Testing Architecture & Critical STA / FlaUI Rules

All automated tests live in `source/AutomationTest/AvalonDockTest/` (**NUnit 4**):

1. **Model / Serializer / MVVM / DI Unit Tests (`Category!=FlaUI`):** Run directly or with `[Apartment(ApartmentState.STA)]` when instantiating `DependencyObject` elements (`LayoutRoot`, `LayoutAnchorable`, `DockingManager`).
2. **Hosted WPF Window STA Tests (`AutomationTestBase` in `TestHelpers/`):** Runs live WPF windows via `TestHost` + `ThreadExecutor.RunCodeAsSTA(...)` on a shared STA `TestApp` `Application`.
   - **CRITICAL — NEVER CALL `Application.Current.Shutdown()` IN TESTS:** `IsShuttingDown` is an irreversible process-wide latch that breaks `pack://application:,,,` resource loading (`Themes/generic.xaml`) for **every** subsequent fixture. Close individual `Window` instances in `[TearDown]` instead.
3. **FlaUI UI Automation Tests (`FlaUI/*.cs`, `[Category("FlaUI")]`):** `FlaUITestBase` launches `TestApp.exe` (build `source/AvalonDock.sln` before `--no-build`); `ToggleDockFlaUITestBase` (`[Category("ToggleDock")]`) launches `AvalonDockCodeApp.exe` and inspects `"ToggleDockBar_LeftTop"`..`"ToggleDockBar_BottomRight"`.

---

## 7. Code Style, Static Analysis & Commit Conventions

Configured via `source/Directory.Build.props` and `source/.editorconfig`:

- **Formatting:** **Tabs** (`indent_style = tab`), UTF-8, LF line endings, no final newline (`SA1518`), Allman braces, `using` directives outside `namespace`.
- **Language & Nullability:** `<LangVersion>12</LangVersion>` (or `latest` in `netstandard2.0` packages). `AvalonDock.Core`, `AvalonDock.Mvvm`, and `AvalonDock.DependencyInjection` use `<Nullable>enable</Nullable>` (with `#nullable disable` in legacy-compatible files); classic `AvalonDock` files omit nullable annotations or use `#nullable disable`—match the surrounding file.
- **XML Documentation Required (`CS1591` / `SA1600`):** `<GenerateDocumentationFile>true</GenerateDocumentationFile>` is enabled on component packages; every `public`/`protected` member in non-test projects requires valid XML docs under `--warnaserror`.
- **Active Analyzers:** `StyleCop.Analyzers` (non-`Test` projects), `Microsoft.CodeAnalysis.NetAnalyzers`, `SonarAnalyzer.CSharp`, and `Microsoft.CodeAnalysis.Metrics` (`source/CodeMetricsConfig.txt`).

### Commit Message Format
```text
[Fix|Feature] #<TicketID> - [<Topic>] <What was done>
```

---

## 8. Repository & Documentation Lookup Map

| When Working On… | Key Source Files (`source/…`) | Authoritative v5 Docs (`documentation/…`) |
| :--- | :--- | :--- |
| **Root `DockingManager`, DPs, visual creation, logical children, events** | `Components/AvalonDock/DockingManager.cs`, `*EventArgs.cs` | `api-reference/docking-manager.md`, `api-reference/events.md`, `concepts/architecture.md` |
| **`ToggleDockingManager`, 6-zone sidebars, shortcuts, zone drag overlay** | `Components/AvalonDock/ToggleDockingManager.cs`, `ToggleLayoutEngine.cs`, `ToggleLayoutStrategy.cs`, `Controls/Toggle*.cs`, `AvalonDockCodeApp/` | `guides/toggle-docking-manager.md`, `api-reference/toggle-docking-manager.md` |
| **Layout model tree, `DockWidth`/`DockHeight`, `CollectGarbage()`, `AddToLayout` vs `Show`** | `Components/AvalonDock/Layout/*.cs`, `DefaultLayoutEngine.cs` | `concepts/layout-model.md`, `concepts/documents-and-anchorables.md`, `api-reference/layout-classes.md` |
| **WPF pane/tab controls, `LayoutItem`, splitters, `NavigatorWindow`, converters** | `Components/AvalonDock/Controls/*.cs`, `Converters/*.cs` | `api-reference/controls.md` |
| **Floating windows, standalone `DetachedAnchorableWindow`, `OverlayWindow`, `DragService`** | `Components/AvalonDock/Controls/LayoutFloatingWindowControl*.cs`, `DetachedAnchorableWindow.cs`, `DragService.cs`, `OverlayWindow.cs`, `*DropTarget.cs`, `Components/AvalonDock.Core/Controls/Overlay*.cs` | `concepts/floating-windows.md`, `api-reference/controls.md` |
| **UI-agnostic contracts, MVVM ViewModels, `IDockLayoutService`, `LayoutSyncBridge`** | `Components/AvalonDock.Core/Interfaces/*.cs`, `FactoryBase*.cs`, `Components/AvalonDock.Mvvm/*.cs`, `Components/AvalonDock/LayoutSyncBridge.cs`, `DockAlignmentStrategy.cs` | `guides/mvvm.md`, `api-reference/core-and-mvvm.md`, `tutorials/mvvm-ide.md` |
| **Dependency Injection (`AddDockLayoutService`, `DockingOptions`, `ToggleDockOptions`)** | `Components/AvalonDock.DependencyInjection/*.cs`, `Components/AvalonDock/ThemeManager.cs` | `guides/dependency-injection.md`, `tutorials/dependency-injection-app.md` |
| **XML Serialization & DTO mapping** | `Components/AvalonDock.Core/Serialization/*.cs`, `Dto/*.cs`, `Components/AvalonDock/Serialization/LayoutDtoMapper.cs`, `Components/AvalonDock.Serializer.Xml/XmlLayoutSerializer.cs` | `guides/serialization.md`, `tutorials/layout-persistence.md` |
| **Themes (`Type1Legacy`, `Type2Hybrid`, `Type3New`, custom themes)** | `Components/AvalonDock/Themes/*.cs`, `Components/AvalonDock.Themes.*`, `Components/THEMES-ANALYSIS-AND-BEST-PRACTICES.md`, `Components/29NOV2026_Themes_Changelog.md`, `ThemeSuperTestApp/` (`README.md`) | `guides/theming.md`, `guides/custom-themes.md`, `themes/index.md`, `themes/vs.md`, `themes/vs2013.md`, `.agents/skills/theme-super-test-bridge/SKILL.md` |
| **Migrating v4 apps & breaking changes** | — | `migration/index.md`, `migration/breaking-changes.md` |
| **Caliburn.Micro hosting (`AvalonDockCodeApp`, `ExperimentalTestApp`, `ThemeSuperTestApp`, `CaliburnDockTestApp`) & optional BCL (`AvalonDock.Mvvm.CaliburnMicro`)** | `AvalonDockCodeApp/` (`Boilerplate/`), `ExperimentalTestApp/` (`Boilerplate/`, `Docking/`, `README.md`), `ThemeSuperTestApp/`, `CaliburnDockTestApp/` (`README.md`, `99_CaliburnDockTestApp-Updated-Technicals-and-Applied-Fixes.md`), `Components/AvalonDock/LayoutSyncBridge.cs`, `Components/AvalonDock.Mvvm/DockLayoutService.cs` | `guides/caliburn-micro.md`, `tutorials/mvvm-ide.md`, root `ROADMAP.md` + `https://github.com/NTLDR2/Caliburn.Micro` |
| **FrameWorkless pure-BCL Mode B hosting & Caliburn.Micro edge-case circumvention (`FrameWorklessMVVMTestApp` — explicit user instruction ONLY)** | `FrameWorklessMVVMTestApp/` (`README.md`, `AGENTS.md`, `99_FrameWorklessMVVMTestApp-Updated-Technicals-and-Applied-Fixes.md`), `AutomationTest/AvalonDockTest/FrameWorklessMVVMTestAppTests.cs` | `guides/mvvm.md`, `tutorials/layout-persistence.md` |
| **Unit tests & FlaUI UI automation tests** | `AutomationTest/AvalonDockTest/*.cs` (`CaliburnDockTestAppTests.cs`, `FrameWorklessMVVMTestAppTests.cs`, `ThemeSuperTestApp*Tests.cs`), `TestHelpers/*.cs`, `FlaUI/*.cs` | `getting-started/building-from-source.md`, `contributing.md` |

---

## 9. Vibecoding Pitfalls Checklist

Before finishing any code change or generating sample code for AvalonDock v5, verify:

- [ ] **No `System.Text.Json` or `Span<T>` bloat on `net48`:** Never add `System.Text.Json` or `System.Memory` references to `net48` WPF/theme libraries.
- [ ] **No `netstandard2.0` boundary leaks:** `AvalonDock.Core`, `Mvvm`, `DependencyInjection`, and `Serializer.Xml` must never reference WPF types (`System.Windows.*`).
- [ ] **`Id` ↔ `ContentId` mapped:** Bind `LayoutItem.ContentId` to `{Binding Model.Id}` in `LayoutItemContainerStyle`, and compare `vm.Id == args.Model.ContentId` in `LayoutSerializationCallback`.
- [ ] **Window policy configured in one place:** When `DockLayout` is bound, set `AllowFloatingWindows` / `AllowDetachedWindows` on `IRootDock` or `DockingOptions` (`LayoutSyncBridge` overwrites XAML attributes).
- [ ] **Adding vs restoring anchorables:** Use `AddToLayout` only when `Parent == null` (`!IsVisible && !IsHidden`); use `Show()` when `IsHidden == true`; use `RemoveFromLayout()` to detach without firing close events or disturbing auto-hide siblings.
- [ ] **DTO round-trip parity:** Add new persisted properties to `AvalonDock.Core.Serialization.Dto` (`ShouldSerialize*()` / `[DefaultValue]` guards), map in both `ToDto` and `FromDto` in `LayoutDtoMapper.cs`, and test with `XmlLayoutSerializer`.
- [ ] **`DockLayout` owns the sources:** With `DockLayout` bound, never also bind `DocumentsSource`, `AnchorablesSource`, or `ActiveContent`. Derive focus from `IRootDock.ActiveDockable` and guard closes via `DocumentClosing`.
- [ ] **View hosting:** Prefer implicit `DataTemplate`s keyed by ViewModel type over `LayoutItemTemplate` when binding to `DataContext` (`DataContext` differs between docked/floating panes and `DetachedAnchorableWindow`).
- [ ] **Explicit scope labeling in docs:** Distinguish `Upstream v5.0.0`–`v5.1.0` changes from `NTLDR2 Fork v5.1.0` changes (omitting `Serializer.Json` and `Mvvm.CommunityToolkit`, lowering `DependencyInjection` to `2.1.1`, removing `Themes.Arc`, consolidating into `Themes.{Type1Legacy,Type2Hybrid,Type3New}`, cutting over XAML URI to `https://github.com/NTLDR2/AvalonDock`, and refactoring VS/VS2013 parsers to zero `System.Text.Json`).
- [ ] **`FrameWorklessMVVMTestApp` scope gate honored:** Never consult or apply `source/FrameWorklessMVVMTestApp/` code or docs unless the user explicitly prompts/instructs going FrameWorkless (zero MVVM frameworks) or circumventing `Caliburn.Micro` in an existing Caliburn.Micro app to implement a unique feature or fix a peculiar edge case.
- [ ] **100% frozen theme `Freezable`s:** Mark keyed constant XAML brushes/geometries with `po:Freeze="True"` (`mc:Ignorable="po"`, never on bound Freezables) and call `.Freeze()` / `FreezableExtensions.Frozen()` in C# (`ThemeFreezeComplianceTests`).
- [ ] **Zero warnings & `-m:1` tests:** `dotnet build source/AvalonDock.sln --configuration Release --warnaserror` passes with 0 warnings, and `dotnet test ... -m:1` passes without calling `Application.Current.Shutdown()`.
