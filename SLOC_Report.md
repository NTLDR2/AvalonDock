# AvalonDock Source Lines of Code (SLOC) Report

**Updated:** 2026-11-29  
**Repository Path:** `C:\SOFTDEV\AvalonDock-V5-NEW`  
**Scope:** Source code and configuration files across the **9** shipped `Dirkster.AvalonDock*` NuGet packages, sample applications, and automated test suites (`AvalonDock.Serializer.Json`, `AvalonDock.Themes.Arc`, `VS2013Test`, and `WinFormsTestApp` are permanently omitted; all 18 built-in themes ship consolidated across `AvalonDock` and `AvalonDock.Themes.{Type1Legacy,Type2Hybrid,Type3New}` on `net48` with zero `System.Text.Json`).

---

## 1. Breakdown of Shipped Component Projects (`source/Components/*` — 9 Packages)

These 9 projects produce the published `Dirkster.AvalonDock*` NuGet packages:

| Component Project | Files | Total SLOC | C# SLOC | XAML SLOC | Other SLOC | Total Lines |
|:---|---:|---:|---:|---:|---:|---:|
| `AvalonDock` | 194 | **31,090** | 26,147 | 1,700 | 3,243 | 51,194 |
| `AvalonDock.Themes.Type3New` | 36 | **8,632** | 1,568 | 7,020 | 44 | 10,097 |
| `AvalonDock.Themes.Type1Legacy` | 23 | **8,339** | 366 | 7,954 | 19 | 8,994 |
| `AvalonDock.Themes.Type2Hybrid` | 16 | **4,088** | 396 | 3,667 | 25 | 4,962 |
| `AvalonDock.Core` | 42 | **1,332** | 1,316 | 0 | 16 | 2,683 |
| `AvalonDock.Mvvm` | 8 | **510** | 492 | 0 | 18 | 819 |
| `AvalonDock.Mvvm.CommunityToolkit` | 5 | **231** | 210 | 0 | 21 | 368 |
| `AvalonDock.DependencyInjection` | 5 | **208** | 186 | 0 | 22 | 443 |
| `AvalonDock.Serializer.Xml` | 2 | **56** | 38 | 0 | 18 | 92 |
| **Components Subtotal** | **331** | **54,486** | **30,719** | **20,341** | **3,426** | **79,652** |

---

## 2. Subfolder Breakdown of `source/Components/AvalonDock`

| Subfolder | Files |
|:---|---:|
| `Controls/` (pane controls, floating/detached windows, `OverlayWindow`, `NavigatorWindow`, `ToggleDockButtonBar`, `FreezableExtensions`) | 76 |
| `(Project Root)` (`DockingManager.cs`, `ToggleDockingManager.cs`, `LayoutSyncBridge.cs`, `ThemeManager.cs`, engines, events) | 26 |
| `Layout/` (`LayoutRoot`, `LayoutPanel`, `LayoutDocument`, `LayoutAnchorable`, panes, floating window models) | 43 |
| `Properties/` (localized `Resources.*.resx` + `AssemblyInfo`) | 20 |
| `Themes/` (`generic.xaml`, `Theme.cs`, `DictionaryTheme.cs`, `GenericTheme.cs`, `ThemeResourceAttacher.cs`, `NamespaceDoc.cs`) | 6 |
| `Commands/` | 8 |
| `Serialization/` (`LayoutDtoMapper.cs`) | 1 |
| `Converters/` | 14 |
| **`AvalonDock` Subtotal** | **194** |

---

## 3. Sample Projects & Test Suites (`source/*`)

| Folder | Role |
|:---|:---|
| `AvalonDockCodeApp/` | Primary v5 MVVM + DI + `ToggleDockingManager` + `VS2026DarkTheme` / `VS2026LightTheme` (`Type3New`) reference app |
| `FrameWorklessMVVMTestApp/` | 100% frameworkless pure-BCL Mode-B (`DocumentsSource` / `AnchorablesSource`) + 18-theme (`VisualStudio2010-Blue` default) + `XmlLayoutSerializer` sample |
| `TestApp/` | Classic XAML `DockingManager` feature showcase |
| `MLibTest/` | MLib theming integration sample |
| `CaliburnDockTestApp/` | Modernized Caliburn.Micro 6.0.15-beta (`SimpleContainer`) Mode-B vs. `TabControl` synchronization harness |
| `ExperimentalTestApp/` | Caliburn.Micro 6.0.15-beta + `DockLayout` + `IDockLayoutService` Mode-A reference sample (`VisualStudio2010-Blue` default) |
| `ThemeSuperTestApp/` | Caliburn.Micro 6.0.15-beta + classic `DockingManager` **18-theme** visual debugger, 6-tool profiler/auditor & Antigravity XML `AgentBridge` |
| `AvalonDocPanelMemoryLeaks/` | Memory-leak regression harness |
| `AutomationTest/AvalonDockTest/` | NUnit 4 unit & STA test suite (`616` non-FlaUI tests) + FlaUI desktop UIA3 automation suite |
