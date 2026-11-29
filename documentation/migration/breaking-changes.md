---
title: Breaking Changes
layout: default
parent: Migration Guide
nav_order: 1
description: "Complete reference of breaking and behavioral changes between AvalonDock v4.x and v5."
---

# Breaking Changes (v4.x → v5.0.0 Upstream & NTLDR2 Fork v5.1.0)

This page catalogs every source, binary, package, target-framework, and behavioral breaking change between AvalonDock v4.x and **[NTLDR2/AvalonDock](https://github.com/NTLDR2/AvalonDock) (`v5.1.0` fork)**, along with new non-breaking v5 capabilities.

{: .note }
**Explicit Scope Labels:** Every change on this page is labeled by its exact origin so readers comparing against upstream [Dirkster99/AvalonDock](https://github.com/Dirkster99/AvalonDock) release notes can distinguish upstream v5 changes from fork-specific policy:
- **`Upstream v5.0.0`** — Architectural breaking changes introduced in Dirkster99's `v5.0.0` release (which shipped 14 packages, including `Serializer.Json`, `Themes.VS`, and `Themes.VS2013`).
- **`Upstream v5.0.2` / `Upstream v5.1.0`** — Target framework expansions (`net8.0-windows` in `v5.0.2`; `net11.0-windows` in `v5.1.0`) and layout restore fixes (`#696`).
- **`NTLDR2 Fork v5.1.0`** — Fork-specific omission of `Serializer.Json`, `Themes.Arc`, and `Mvvm.CommunityToolkit`, lowering of `DependencyInjection` to `Abstractions` `2.1.1+` (zero transitive OOB dependencies), consolidation of themes into 3 category assemblies (`Themes.{Type1Legacy,Type2Hybrid,Type3New}`, 14 → 8 libraries), XAML XML namespace cutover to `https://github.com/NTLDR2/AvalonDock`, first-class **Caliburn.Micro** prioritization, and zero-dependency pure-C# refactoring of `VsJsonThemeParser` / `VsThemePaletteFactory` to guarantee zero `System.Text.Json` and zero Microsoft OOB BCL DLL hell on `.NET Framework 4.8`.

---

## 1. Package & Namespace Changes

### XML Serializer Extracted to a Separate NuGet Package

**Origin / Scope:** `Upstream v5.0.0` *(retained in `NTLDR2 Fork v5.1.0`)*  
**Impact:** High — affects every project that saves or restores layouts.

`XmlLayoutSerializer` is no longer bundled inside `Dirkster.AvalonDock`. It now lives in a dedicated zero-dependency `netstandard2.0` package:

| Change | Details |
|:-------|:--------|
| **Removed from** | `Dirkster.AvalonDock` |
| **Moved to** | `Dirkster.AvalonDock.Serializer.Xml` |
| **Old namespace** | `AvalonDock.Layout.Serialization` |
| **New namespaces** | `AvalonDock.Serializer.Xml` + `AvalonDock.Core` (for `LayoutSerializationCallbackEventArgs` and `UnresolvedContentHandling`) |

```diff
- using AvalonDock.Layout.Serialization;
+ using AvalonDock.Core;
+ using AvalonDock.Serializer.Xml;
```

### Fork Theme Taxonomy (`Type1Legacy` / `Type2Hybrid` / `Type3New`), XAML Namespace URI & Omission of `Serializer.Json`

**Origin / Scope:** **`NTLDR2 Fork v5.1.0` (Fork-Specific)** + `Upstream v5.0.0` (`#572` XAML dictionary removal in `Themes.VS2013`)  
**Impact:** High — affects XAML `xmlns` headers, theme `ProjectReference`/`PackageReference` entries, and concrete theme `using` directives.

To guarantee clean, binding-redirect-free deployment on `.NET Framework 4.8` from Windows 7 SP1 64-bit through Windows 11 with zero out-of-band `System.Text.Json` or `System.Memory` assemblies and an unambiguous 3-tier theme architecture, **`NTLDR2/AvalonDock` (`v5.1.0` fork)** ships **8 libraries**:
- **XAML Namespace URI Cutover:** Update `xmlns:avalonDock="https://github.com/Dirkster99/AvalonDock"` to **`xmlns:avalonDock="https://github.com/NTLDR2/AvalonDock"`** across all XAML files.
- **3-Tier Theme Assemblies & CLR Namespaces:** Abstract `Theme` and `DictionaryTheme` stay in `AvalonDock.Themes`, while concrete themes are consolidated into `Dirkster.AvalonDock.Themes.Type1Legacy` (`AvalonDock.Themes.Type1Legacy`), `Dirkster.AvalonDock.Themes.Type2Hybrid` (`AvalonDock.Themes.Type2Hybrid`), and `Dirkster.AvalonDock.Themes.Type3New` (`AvalonDock.Themes.Type3New`).
- `Dirkster.AvalonDock.Mvvm.CommunityToolkit`, `Dirkster.AvalonDock.Serializer.Json`, and `Dirkster.AvalonDock.Themes.Arc` are **omitted**, and `Dirkster.AvalonDock.DependencyInjection` targets `Microsoft.Extensions.DependencyInjection.Abstractions` `2.1.1+` (zero transitive OOB dependencies) — use `Dirkster.AvalonDock.Mvvm` (or **Caliburn.Micro**) for MVVM, `Dirkster.AvalonDock.Serializer.Xml` (`XmlLayoutSerializer`) for persistence, and `Themes.Type3New` (`VS2026*` / `VS2022*` / `VS2015*`) or `Themes.Type1Legacy` (`Expression*`) for dark/light themes.
- `Themes.Type3New` & `Themes.Type2Hybrid` ship with zero `System.Text.Json` dependencies (`VsJsonThemeParser` uses a pure-C# parser that throws `FormatException` instead of `JsonException` on invalid JSON syntax). Note that `VS2013` (`Type2Hybrid`) replaced its v4 loose XAML files (`DarkBrushs.xaml`, `DarkTheme.xaml`) with embedded `.vstheme.gz` resources in v5 (`#572`); override `ThemeResourceDictionary` in C# or merge `/AvalonDock.Themes.Type3New;component/Themes/VS2022/Generic.xaml` with `AvalonDock.Themes.Type3New.Themes.ResourceKeys`.

### UI-Agnostic Core Package Extracted

**Origin / Scope:** `Upstream v5.0.0`  
**Impact:** Low — transitive for WPF apps.

`Dirkster.AvalonDock.Core` (`netstandard2.0`) holds UI-agnostic interfaces, enums, and serialization DTOs. `Dirkster.AvalonDock` references it transitively.

---

## 2. Serialization & Architecture Breaking Changes (`Upstream v5.0.0`)

### `IXmlSerializable` Removed in Favor of DTO Serialization (`#580`)

**Origin / Scope:** `Upstream v5.0.0`  
**Impact:** Medium — affects custom serializers or subclasses calling `ReadXml` / `WriteXml`.

All layout model classes (`LayoutRoot`, `LayoutPanel`, `LayoutGroup<T>`, `LayoutPositionableGroup<T>`, `LayoutContent`, `LayoutDocument`, `LayoutAnchorable`, `LayoutDocumentPane`, `LayoutAnchorablePane`, `LayoutAnchorSide`, `LayoutAnchorGroup`, `LayoutFloatingWindow`, etc.) **no longer implement `IXmlSerializable`**.

- **Why:** Coupling WPF layout elements directly to `IXmlSerializable` prevented custom formats, caused `XmlSerializer` assembly-probing issues on modern .NET, and tied serialization to UI types.
- **Backward Compatibility:** `XmlLayoutSerializer` **continues to read existing v4 XML layout files** (normalizing v4 `"True"`/`"False"` booleans and mismatched XML encoding declarations). However, **files saved by v5 are not guaranteed to load in v4**.
- **Fix for Custom Serializers:** Subclass `AvalonDock.Core.LayoutSerializerBase` and override `SerializeCore(Stream, LayoutRootDto)` and `DeserializeCore(Stream)` against the plain DTO types in `AvalonDock.Core.Serialization.Dto` (see [Layout Serialization]({{ site.baseurl }}{% link guides/serialization.md %})).

### Dependency Injection Builder Consolidation (`#584`)

**Impact:** Low — affects code written against early v5 preview DI APIs.

Top-level `IServiceCollection.AddToolbox<T>()` and `IServiceCollection.AddToggleDockOptions(...)` methods were replaced by a single `DockLayoutBuilder` callback on `AddDockLayoutService`:

```csharp
services.AddDockLayoutService(dock =>
{
    dock.ConfigureToggleDock(opts => opts.ButtonSize = 28);
    dock.ConfigureDocking(opts => opts.AllowDetachedWindows = true);
    dock.AddToolbox<ExplorerToolbox>();
});
```

### Window Policy Properties on `IDockingManager` & `IRootDock` (`#637`)

**Impact:** Low — affects only custom implementations of `IDockingManager` or `IRootDock`.

Both `IDockingManager` and `IRootDock` added `bool AllowFloatingWindows { get; set; }` and `bool AllowDetachedWindows { get; set; }`. Built-in classes (`DockingManager`, `AvalonDock.Mvvm.RootDock`) implement them; custom implementations must add both properties (defaulting to `true`).

### Public API Cleanup (`#567`, `#581`, `#625`)

**Impact:** Low — binary breaking, mostly source-compatible.

- `DockingManager.SuspendDocumentsSourceBinding` and `DockingManager.SuspendAnchorablesSourceBinding` changed from public `bool` **fields** to public `bool` **properties** (`{ get; set; }`). Normal assignments compile unchanged, but assemblies compiled against v4 must be recompiled against v5.
- `LayoutSerializationCallbackEventArgs.Model` is typed as `ISerializableLayoutContent` (from `AvalonDock.Core.Serialization`) rather than `LayoutContent` so callbacks work identically across UI-agnostic serializers.

---

## 3. Target Framework Changes

**Impact:** High — if targeting legacy runtimes.

| Target Framework | Status in `v5.1.0` Fork | Origin / Scope |
|:-----------------|:------------------------|:---------------|
| `.NET Framework 4.0` / `4.5.2` | ❌ **Removed** | `Upstream v5.0.0` |
| `.NET Core 3.0` / `3.1` | ❌ **Removed** | `Upstream v5.0.0` |
| `.NET 5.0` | ❌ **Removed** | `Upstream v5.0.0` |
| `.NET 6.0` / `7.0` | ❌ **Not targeted** (out of Microsoft support) | `Upstream v5.0.0` |
| `.NET Framework 4.8` (`net48`) | ✅ **Supported (Exclusive Desktop Target)** | `Upstream v5.0.0` + **`NTLDR2 Fork v5.1.0`** (Win7 SP1–Win11) |
| `.NET 8.0` (`net8.0-windows`) | Upstream only (`NTLDR2 Fork v5.1.0` targets `net48` strictly for WPF) | `Upstream v5.0.2` (`#673`) |
| `.NET 9.0` (`net9.0-windows`) | Upstream only (`NTLDR2 Fork v5.1.0` targets `net48` strictly for WPF) | `Upstream v5.0.0` |
| `.NET 10.0` (`net10.0-windows`) | Upstream only (`NTLDR2 Fork v5.1.0` targets `net48` strictly for WPF) | `Upstream v5.0.0` |
| `.NET 11.0` (`net11.0-windows`) | Upstream only (`NTLDR2 Fork v5.1.0` targets `net48` strictly for WPF) | `Upstream v5.1.0` |
| `.NET Standard 2.0` (`netstandard2.0`) | ✅ **Supported** on `Core`, `Mvvm`, `DependencyInjection`, and `Serializer.Xml` | `Upstream v5.0.0` & `NTLDR2 Fork v5.1.0` |

---

## 4. Behavioral Changes (`Upstream v5.0.0`–`v5.1.0`)

### Unresolved Layout Items Are Removed on Deserialization (`#625`)

**Impact:** Low — affects applications that inspect `LayoutRoot.Hidden` after loading a layout.

When a saved layout contains an item whose content is not supplied by `LayoutSerializationCallback` (for example, a retired tool window), v5 **removes that item from the layout** (`UnresolvedContentHandling.Remove`). In v4, unresolved documents were removed while unresolved anchorables stayed in `LayoutRoot.Hidden` forever across subsequent saves.

**Fix:** If your application loads plugins lazily after deserialization and expects parked anchorables in `LayoutRoot.Hidden`, opt into `UnresolvedContentHandling.Hide` globally or per item:

```csharp
var serializer = new XmlLayoutSerializer(dockManager);

serializer.LayoutSerializationCallback += (s, args) =>
{
    var content = FindContent(args.Model.ContentId);
    if (content != null)
    {
        args.Content = content;
        return;
    }

    // Keep known not-yet-loaded plugin tool windows parked in LayoutRoot.Hidden;
    // let unknown retired tool windows be removed cleanly.
    if (_knownPluginContentIds.Contains(args.Model.ContentId))
        args.UnresolvedContentHandling = UnresolvedContentHandling.Hide;
};
```

Once the plugin loads, attach its content and call `Show()`:

```csharp
var parked = dockManager.Layout.Hidden.FirstOrDefault(a => a.ContentId == contentId);
if (parked != null)
{
    parked.Content = pluginViewModel;
    parked.Show();
}
```

`Show()` restores the anchorable to its remembered pane and index, or docks it into an existing/new tool window pane if the remembered pane no longer exists. *(Note: `args.Cancel = true` always drops the item regardless of `UnresolvedContentHandling`.)*

### `ToolTip` Is No Longer Stored in Layout Files (`#625`)

**Impact:** Low — affects applications that only set `LayoutContent.ToolTip` once before saving.

Tooltips belong to the view/content (often UI elements or bindings that cannot be serialized as text) and are pushed from `LayoutItem` whenever a view attaches. v5 omits `ToolTip` when writing layouts and ignores legacy `ToolTip` attributes when reading v4 XML files. Set tooltips in your view template, `LayoutItemContainerStyle`, or view model instead.

### Floating Anchorable System Close Routes Through `HideWindowCommand` (`#368`, `#610`)

**Impact:** Low — improves consistency.

Clicking the OS title-bar close (`X`) button on a floating anchorable window now routes through `HideWindowCommand` (hiding hideable tool windows cleanly instead of bypassing hide semantics).

### Stable Pane Insertion Order & Restacking Fixes (`#556`)

**Impact:** Low.

Pane insertion order for `DocumentPaneDockRight` / `DocumentPaneDockBottom` and bottom panel restacking were corrected in v5. Verify hardcoded index assumptions if you manipulate `LayoutPanel.Children` directly by index.

### `VS2010Theme` Renamed to `VisualStudio2010BlueTheme` (**`NTLDR2 Fork v5.1.0`**)

**Impact:** Medium. It affects applications that use the classic Visual Studio 2010 theme.

The theme was renamed to describe what it is: Visual Studio 2010's "Blue" theme. This is a **hard rename**. There is no compatibility alias, and nothing remains at the old pack URI.

| Old | New |
|:----|:----|
| `VS2010Theme` / `<avalonDock:VS2010Theme />` | `VisualStudio2010BlueTheme` / `<avalonDock:VisualStudio2010BlueTheme />` |
| `Theme.Name` `"VS2010"` (e.g. `themeManager.ApplyTheme("VS2010")`) | `"VisualStudio2010-Blue"` |
| `/AvalonDock.Themes.Type1Legacy;component/Themes/VS2010/…` | `/AvalonDock.Themes.Type1Legacy;component/Themes/VisualStudio2010-Blue/…` |
| `AvalonDock_ThemeVS2010_*` resource keys | `AvalonDock_ThemeVisualStudio2010Blue_*` |

**Fix:** search your code and XAML for `VS2010` and apply the table above.

The class and pack-URI changes fail loudly, at compile time and at load time respectively. A `ThemeManager.ApplyTheme("VS2010")` call simply returns `false`. **Overrides of the old `AvalonDock_ThemeVS2010_*` keys fail silently**: they still compile and load but no longer apply, so check every dictionary that redefines them.

### Built-in Theme Brushes and Geometries Are Frozen (**`NTLDR2 Fork v5.1.0`**)

**Impact:** Low. It only affects code that fetches a built-in theme resource and then changes it.

Every constant `Brush`, `Pen`, and icon `Geometry` in the 18 built-in themes is now frozen. That covers `po:Freeze="True"` in the `Type1Legacy` and `generic.xaml` dictionaries and the `Type2Hybrid`/`Type3New` icon geometries. The drawing resources that AvalonDock creates in code are frozen too. Frozen resources are immutable, so WPF no longer tracks every element that uses them, which saves CPU and memory.

Changing a frozen resource throws `InvalidOperationException` ("Cannot set a property on object '…' because it is in a read-only state"):

```csharp
// Throws in v5.1.0 (NTLDR2 Fork): theme brushes are frozen.
var brush = (SolidColorBrush)dockManager.FindResource("AvalonDock_Expression_BaseColor1");
brush.Color = Colors.Red;
```

**Fix:** clone the resource and use or replace the copy. For theme-wide colour changes, override the key in your own dictionary or `DictionaryTheme` instead (see [Custom Themes]({{ site.baseurl }}{% link guides/custom-themes.md %})).

```csharp
var brush = ((SolidColorBrush)dockManager.FindResource("AvalonDock_Expression_BaseColor1")).Clone();
brush.Color = Colors.Red;
dockManager.Resources["AvalonDock_Expression_BaseColor1"] = brush;
```

### `DictionaryTheme` Constructors Are Protected and Reject `null` (**`NTLDR2 Fork v5.1.0`**)

**Impact:** Low. It only affects custom `DictionaryTheme` subclasses.

Both `DictionaryTheme` constructors are now `protected` (the class was already `abstract`). `base(null)` throws `ArgumentNullException`, and a subclass that calls the parameterless `base()` must override the new `protected virtual ResourceDictionary CreateResourceDictionary()`; otherwise the first read of `ThemeResourceDictionary` throws `InvalidOperationException` instead of returning `null`. `ThemeResourceDictionary` is now a get-only property that builds the dictionary on first access and caches it. The built-in `Vs2013*`, `VS2015*`, `VS2022*` and `VS2026*` themes use this lazy path, so `new VS2022DarkTheme()` no longer parses its palette until the theme is applied or `ThemeResourceDictionary` is read. See [Custom Themes]({{ site.baseurl }}{% link guides/custom-themes.md %}).

### `ThemeManager` Identifies Themes by Name (**`NTLDR2 Fork v5.1.0`**)

**Impact:** Low.

- `Theme.Name` is now settable (`null` or blank restores the default). The default name strips only a **trailing** `"Theme"` from the class name; previously every occurrence was removed, so a class such as `ThemeAlphaTheme` was named `"Alpha"` and is now `"ThemeAlpha"`. Built-in theme names are unchanged.
- `ThemeManager` now deduplicates by `Name` (case-insensitive) in **both** its constructor and `RegisterTheme`; the first registration wins. Previously `RegisterTheme` deduplicated by CLR type (so a second `VsTheme` palette could never be registered) while the constructor did not deduplicate at all.
- A `null` theme throws `ArgumentNullException` and a theme with a blank name throws `ArgumentException`, in both places.

**Fix:** give runtime themes of the same class distinct names, e.g. `new VsTheme("ocean.vstheme") { Name = "Ocean" }` or `{avalonDock:VsTheme Path=ocean.vstheme, Name=Ocean}`.

---

## 5. New Non-Breaking Features (`Upstream v5.0.0`)

*(Note: `Upstream v5.0.0` also introduced `Dirkster.AvalonDock.Serializer.Json`, which is excluded in `NTLDR2 Fork v5.1.0` per the zero-`System.Text.Json` policy above.)*

| Feature | Package | Description |
|:--------|:--------|:------------|
| `ToggleDockingManager` | `Dirkster.AvalonDock` | VS Code / JetBrains Rider-style 6-zone sidebar toggle docking control (supported across all 3 theme category packages and `GenericTheme`). |
| Standalone Windows | `Dirkster.AvalonDock` | `DetachAnchorableToWindow` detaches a tool window into a top-level OS window with its own taskbar entry (**View Mode → Window**), persisted via `LayoutAnchorable.IsDetached`. |
| Window Policy Switches | `Dirkster.AvalonDock` | `AllowFloatingWindows` and `AllowDetachedWindows` on `DockingManager`, `IRootDock`, and `DockingOptions` disable floating and/or standalone windows manager-wide. |
| Toolbox Shortcuts | `Dirkster.AvalonDock` | `IToolbox.Shortcut` registers a host-window `KeyBinding` to toggle a toolbox and appends the shortcut to its sidebar tooltip. |
| Tab KeyBinding Bypass | `Dirkster.AvalonDock` | `DockingManager.IgnoreTabControlKeyBindings` (`#508`) prevents `TabControlEx` from intercepting `Home`/`End` and other shortcuts needed by inner controls. |
| VS Themes (`.vstheme` & JSON) | `Dirkster.AvalonDock.Themes.Type3New` | Visual Studio 2015, 2022, and 2026 dark/light/blue themes plus runtime `.vstheme` and VS2026 JSON loading (`VsTheme`). *(Upstream `v5.0.0` named this `Themes.VS` and added `Themes.Arc`, omitted in `NTLDR2 Fork`.)* |
| MVVM Packages | `AvalonDock.Mvvm` | Zero-dependency (`DockableBase`, `ToolboxBase`, `DockLayoutService`, `SideToggleManager`) view-model bases; pairs natively with **Caliburn.Micro**. *(Upstream `v5.0.0` also added `AvalonDock.Mvvm.CommunityToolkit`, surgically removed in `NTLDR2 Fork v5.1.0` to eliminate `System.Memory`/`Unsafe` OOB dependencies on `net48`.)* |
| DI Builder | `AvalonDock.DependencyInjection` | `AddDockLayoutService(dock => ...)` builder and `AddAvalonDock<TFactory>()` service extensions. |

---

## Summary Matrix

| Category | Change | Origin / Scope | Impact | Required Action |
|:---------|:-------|:---------------|:-------|:----------------|
| **Packages** | XML serializer extracted to `Dirkster.AvalonDock.Serializer.Xml` | `Upstream v5.0.0` | High | Reference `Dirkster.AvalonDock.Serializer.Xml` |
| **XAML URI** | `https://github.com/Dirkster99/AvalonDock` → **`https://github.com/NTLDR2/AvalonDock`** | **`NTLDR2 Fork v5.1.0`** | High | Update `xmlns` declarations in XAML |
| **Themes** | Concrete themes consolidated into `Themes.{Type1Legacy,Type2Hybrid,Type3New}`; `Themes.Arc` removed | **`NTLDR2 Fork v5.1.0`** | High | Update theme package references & `using AvalonDock.Themes.Type*;` |
| **Packages** | `Serializer.Json` & `Mvvm.CommunityToolkit` omitted; `DependencyInjection` floor lowered to `2.1.1`; `VsJsonThemeParser` refactored to pure C# (`FormatException` on invalid JSON) | **`NTLDR2 Fork v5.1.0`** | Medium | Use `Serializer.Xml` (`XmlLayoutSerializer`) and zero-dep `AvalonDock.Mvvm` / **Caliburn.Micro** |
| **Themes** | `VS2013` (`Type2Hybrid`) loose XAML dictionaries (`DarkBrushs.xaml`, `DarkTheme.xaml`) replaced by embedded `.vstheme.gz` (`#572`) | `Upstream v5.0.0` | Medium | Override `ThemeResourceDictionary` in C# or merge `Type3New` / `Type1Legacy` dictionaries |
| **Namespaces** | `AvalonDock.Layout.Serialization` → `AvalonDock.Serializer.Xml` | `Upstream v5.0.0` | High | Update `using` statements |
| **Serialization** | `IXmlSerializable` replaced by DTOs & `LayoutSerializerBase` | `Upstream v5.0.0` | Medium | Move custom `ReadXml`/`WriteXml` logic to DTOs |
| **Frameworks** | `.NET < 4.8` & `.NET Core 3.x / 5` dropped; `.NET 8` & `.NET 11` added upstream | `Upstream v5.0.0`–`v5.1.0` | High | Target `net48` in `NTLDR2 Fork v5.1.0` (`Upstream v5.0.2+` also ships `net8.0-windows`–`net11.0-windows`) |
| **DI** | `AddDockLayoutService(dock => ...)` builder pattern (`#584`) | `Upstream v5.0.0` | Low | Move `AddToolbox` / options inside builder |
| **Interfaces** | `AllowFloatingWindows` / `AllowDetachedWindows` on `IDockingManager` & `IRootDock` | `Upstream v5.0.0` | Low | Implement on custom interface implementations |
| **Binary API** | `Suspend*SourceBinding` fields became properties | `Upstream v5.0.0` | Low | Recompile assemblies against v5 |
| **Behavior** | Unresolved deserialized items default to `Remove` | `Upstream v5.0.0` | Low | Set `UnresolvedContentHandling.Hide` for lazy plugins |
| **Behavior** | `ToolTip` excluded from serialized layout files | `Upstream v5.0.0` | Low | Set tooltips in views, styles, or view models |
| **Themes** | Built-in theme brushes, pens, and icon geometries are frozen (immutable) | **`NTLDR2 Fork v5.1.0`** | Low | `Clone()` a theme resource before changing it, or override the key in your own dictionary |
| **Themes** | `VS2010Theme` hard-renamed to `VisualStudio2010BlueTheme` (name `VisualStudio2010-Blue`, folder `Themes/VisualStudio2010-Blue/`, keys `AvalonDock_ThemeVisualStudio2010Blue_*`) | **`NTLDR2 Fork v5.1.0`** | Medium | Replace the class, theme name, pack URIs and resource keys |
| **Themes** | `DictionaryTheme` constructors are `protected`; `base(null)` throws; `ThemeResourceDictionary` is built lazily via `CreateResourceDictionary()` | **`NTLDR2 Fork v5.1.0`** | Low | Pass a non-null dictionary or override `CreateResourceDictionary()` |
| **Themes** | `Theme.Name` settable; default strips only a trailing `"Theme"`; `ThemeManager` deduplicates by name (constructor and `RegisterTheme`) and rejects `null`/blank-named themes | **`NTLDR2 Fork v5.1.0`** | Low | Give same-class runtime themes distinct `Name`s |
| **Themes** | Square corners (`CornerRadius="0"`) and taller `4px` tab / `5px` pane title-bar padding in `VisualStudio2010-Blue`, `VS2013`, `VS2015`, `VS2022`, and `VS2026` | **`NTLDR2 Fork v5.1.0`** | Low | Refresh pixel-exact layout assumptions or UI snapshot baselines |