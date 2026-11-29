# Independent Audit of `THEMES-ANALYSIS-AND-BEST-PRACTICES.md` (Second Review, by Claude)

> **Subject:** [THEMES-ANALYSIS-AND-BEST-PRACTICES.md](THEMES-ANALYSIS-AND-BEST-PRACTICES.md) (3-tier `Type1Legacy` / `Type2Hybrid` / `Type3New` analysis, revision of 2026-11-28).
> **Companion:** [documentation/themes/index.md](../../documentation/themes/index.md) (inventory of the 18 built-in themes) and [29NOV2026_Themes_Changelog.md](29NOV2026_Themes_Changelog.md). *(Note: stale `source/Components/THEMES.md` was deleted on 2026-11-29.)*
>
> **Rename note:** after this audit, `VS2010Theme` was hard-renamed to `VisualStudio2010BlueTheme` (theme name `VisualStudio2010-Blue`). The measurements below refer to it by the name it had when they were taken.

## 0. Summary

**Overall:** the report is a solid map of the theme system. The class hierarchy, assembly graph, commit timeline, and most of the code-level findings are correct. It has three kinds of problems:

1. **Severity is often overstated.** The two biggest "Fail" rows (unfrozen brushes in `Type1Legacy` and BAML re-parsing per window) are real, but the runtime impact measured on `net48` is much smaller than the report suggests. WPF already freezes a theme brush when it is used through a style or template, which is how almost all theme brushes are consumed.
2. **Three diagnoses are wrong.** The "nested `DropDownControlArea` passes `Model` to the context menu" bug is dead markup and has no effect. The `Expression` line 1501 problem is real, but it is a different bug from the one described. Adding `po:Freeze` to the drag-handle `DrawingBrush`es, as the report recommends, would throw at load time.
3. **It misses several findings.** These include a crash in `DictionaryTheme()`, stale drop-target colours in floating document windows, `Type2Hybrid`'s template being ~99% a copy of `Type3New`'s VS2015 template, the `VsTheme.Name == "Vs"` collision, no high-contrast support, and a test gap that let the overlay leak through.

| Verdict (Section 2 tables) | Count (of 51 checked claims) |
| :--- | :---: |
| ✅ Correct as written | 34 |
| ⚠️ Correct, but severity or wording overstated | 10 |
| ❌ Wrong or misdiagnosed | 5 |
| ❔ Unverifiable as stated | 2 |
| **New findings the report missed** | **15** |

So about **two-thirds of the claims are exactly right and ~85% are right in direction**. The report is weaker on prioritisation: its biggest "Fail" items are not its most important problems. Section 6 gives a corrected priority list.

### How this audit was done

- **Static review:** every claim was checked against the source. This included `grep` and line counts, diffs between XAML files, decompressing the embedded `.vstheme.gz` palettes, and checking every cited commit hash with `git cat-file`.
- **Live verification:** a small `net48` WPF console harness that references the real `AvalonDock`, `Type1Legacy`, `Type2Hybrid`, and `Type3New` projects. It runs 17 experiments (constructor cost, `IsFrozen` census, overlay dictionary growth, hit-testing, cross-thread use, freeze benchmarks, and more). The harness lives outside the repo, in the agent scratch folder (`scratch/ThemeAuditHarness`), and can be turned into NUnit tests on request. All numbers below come from a Release build on this machine. Treat them as relative magnitudes, not absolute benchmarks.

---

## 1. Why brushes (and other Freezables) should be frozen

This is the question you asked directly. The answer is also where the original report is most oversimplified.

### 1.1 What freezing does

`SolidColorBrush`, `LinearGradientBrush`, `DrawingBrush`, `Pen`, `Geometry`, and `Transform` all derive from `Freezable`. An **unfrozen** Freezable is a live, mutable `DispatcherObject`:

- **It tracks every consumer.** Each `DependencyObject` that uses it as a property value is registered with it, so that a change (for example to `brush.Color`) can invalidate and re-render every user.
- **It raises change notifications.** It has a `Changed` event and propagates sub-property changes.
- **It is bound to one thread.** Only the thread that created it can use it.
- **It can be mutated by any consumer.** Because a dictionary resource is one shared instance (`x:Shared` defaults to `true`), mutating it changes every element that uses it.

`Freeze()` makes the object immutable. WPF then drops all of that bookkeeping: there is no consumer list, no change notifications, and the object becomes free-threaded.

### 1.2 Measured cost of a shared unfrozen brush (`net48`, this harness)

Assigning one shared brush to *n* `Border.Background`s:

| Consumers *n* | Unfrozen brush | Frozen brush |
| ---: | :--- | :--- |
| 500 | 2.9 ms, 0.9 MB allocated | 0.14 ms, 0.08 MB |
| 2,000 | 50 ms, 11.6 MB | 0.57 ms, 0.3 MB |
| 5,000 | 281 ms, 68 MB | 1.4 ms, 0.8 MB |
| 20,000 | **4.9 s, 1.0 GB allocated** (4 MB retained) | **6 ms, 16 KB** |

- **The unfrozen cost grows roughly quadratically.** This fits the brush's internal consumer list being grown and copied as each consumer is added; that mechanism is inferred, not instrumented.
- **Every mutation reaches every consumer.** 100 `Color` changes on the shared unfrozen brush took **400 ms** with 20,000 consumers.
- **Unfrozen brushes break across threads.** An unfrozen brush created on a worker thread threw `InvalidOperationException: Cannot use a DependencyObject that belongs to a different thread than its parent Freezable` when rendered on the UI thread. The frozen one rendered fine.
- **Frozen brushes cannot be corrupted.** Trying to mutate the frozen brush throws, so a shared theme brush can never be altered by accident.

Microsoft's WPF performance guidance also notes that frozen resources need no change tracking in the render (composition) pipeline. I did not measure that part separately.

### 1.3 The nuance the original report misses: WPF already freezes a lot for you

The report implies that every unfrozen `Type1Legacy` brush stays unfrozen and costs overhead at runtime. In practice it does not:

| How a keyed theme brush is consumed | Frozen by WPF? (measured, T14) |
| :--- | :---: |
| Directly as a `Setter.Value` (inline, not keyed) | **Yes** (when the style is sealed) |
| `{DynamicResource Key}` inside a `Style` setter | **Yes** |
| `{DynamicResource Key}` inside a `ControlTemplate` | **Yes** |
| `element.SetResourceReference(...)` in code | No |
| `FindResource` / `{StaticResource}` assigned outside a style or template (code, app XAML) | No |
| Not consumed yet (for example, `NavigatorWindow` brushes before the first <kbd>Ctrl</kbd>+<kbd>Tab</kbd>) | No |
| Any resource in the `ThemeInfo` theme dictionary (`generic.xaml` when `DockingManager.Theme == null`) | **Yes**, the whole dictionary |
| The *same* `generic.xaml` merged through `Theme = new GenericTheme()` | **No** (T3) |

After a real layout rendered (4 documents and 2 tool windows, T15), WPF had already frozen **26–42%** of each `Type1Legacy` theme's keyed brushes (Aero 8/31, Expression Dark 5/15, Metro 4/12, VS2010 11/26). Most of the remainder were resources that had not been used yet. `VS2022Dark` and `Vs2013Dark` icon geometries were also frozen on first use: 11 unfrozen dropped to 7, and 10 dropped to 6.

**Consequence:** ThemeSuperTestApp's "unfrozen Freezable" counter inspects dictionaries, not runtime use. It overstates the real exposure.

### 1.4 So why freeze explicitly at all? (It is still the right call.)

1. **Freezing does not depend on how a resource is consumed.** AvalonDock itself uses an unfrozen path: [`ToggleDockingManager.cs:1680`](AvalonDock/ToggleDockingManager.cs) calls `_showHiddenButton.SetResourceReference(Control.ForegroundProperty, ToggleDockButton.ForegroundBrushKey)`. Under every `Type1Legacy` theme, that brush stays unfrozen. Host applications that reference theme keys with `{StaticResource}` or in code get the same unfrozen instance.
2. **It is deterministic.** The resource is frozen from load, not "eventually, if consumed through a template". Audit tools then report the truth.
3. **It makes cross-thread construction safe**, for example when a theme is built on a background thread.
4. **It is free and safe.** No AvalonDock theme animates a brush; there are 0 `Storyboard`/`ColorAnimation` uses in theme XAML. Storyboards also clone frozen targets automatically.

### 1.5 "All brushes" — not literally

Freeze **every keyed resource whose values are constants.** Do **not** add `po:Freeze` to Freezables that cannot be frozen. Their `CanFreeze` is `false`, and the XAML loader throws if you try. These are:

- Freezables containing a `{Binding}` or `{DynamicResource}`. For example, the drag-handle `DrawingBrush` in `Type2Hybrid`/`Type3New` `Generic.xaml` has `<GeometryDrawing Brush="{Binding Fill, ElementName=DragHandleGeometryPlaceholder…}">` (Type2Hybrid lines 606/2145, Type3New 606/2139, VS2022 2313). **The original report recommends freezing these. That would break loading.**
- A `VisualBrush` that wraps a live `Visual`.
- Brushes intended to be mutated in place by code.

In XAML:

```xml
<ResourceDictionary
	xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
	xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
	xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
	xmlns:po="http://schemas.microsoft.com/winfx/2006/xaml/presentation/options"
	mc:Ignorable="po">
	<SolidColorBrush x:Key="AvalonDock_Expression_BaseColor1" Color="#444444" po:Freeze="True" />
	<PathGeometry x:Key="PinClose" Figures="…" po:Freeze="True" />
</ResourceDictionary>
```

In C#, call `brush.Freeze()`, as `VsThemeResourceBuilder.SetBrush` and `VsThemePaletteFactory.CreateFrozenBrush` already do.

---

## 2. Claim-by-claim verification

Legend: ✅ correct · ⚠️ correct but overstated or imprecise · ❌ wrong · ❔ unverifiable as stated.

### 2.1 Architecture and chronology (report §1)

| Report claim | Verdict | Evidence |
| :--- | :---: | :--- |
| `Theme`/`DictionaryTheme` hierarchy and the 1:1 category ↔ namespace ↔ assembly mapping | ✅ | Source |
| `Type2Hybrid.csproj` references `Type3New` | ✅ | [csproj line 26](AvalonDock.Themes.Type2Hybrid/AvalonDock.Themes.Type2Hybrid.csproj) |
| All 10 cited commit hashes and their milestones | ✅ | `git cat-file`: dates and subjects match |
| Five theme attachment sites, branching on `is DictionaryTheme` | ✅ | `DockingManager`, `DetachedAnchorableWindow`, `LayoutFloatingWindowControl`, `NavigatorWindow`, `OverlayWindow` |
| URI themes "re-parse ~95 KB of BAML per window" | ⚠️ | A new dictionary instance is created per window (6 floating windows → 6 instances, T16). But `ResourceDictionary` loads BAML *lazily*: only the key table plus the values actually used are built. 95 KB is the XAML size, not the BAML size. See §3.2. |

### 2.2 Scorecard rows (report §2)

| Row | Verdict | Correction |
| :--- | :---: | :--- |
| 1 Templates in BAML · 2 `[XmlnsDefinition]` | ✅ | |
| 3 "Zero NuGet" — Type2Hybrid "Partial" | ⚠️ | This is an inter-package dependency (`Dirkster.AvalonDock.Themes.Type2Hybrid` → `…Type3New`), not a third-party NuGet issue. The coupling itself is real. |
| 4 Freezable — Type1 "Fail (0% frozen in XAML)" | ⚠️ | True at load time. After render, WPF has frozen 26–42% of the keyed brushes, and the rest are mostly unused (§1.3). |
| 4 Freezable — Type2/3 "13 BAML geometries/drawings unfrozen" | ❌ | The real counts are **10** `PathGeometry` (Type2Hybrid) and **11** (Type3New), T2. The 2 `DrawingBrush`es are inline in templates and contain a `{Binding}`, so they cannot be frozen at all. |
| 5 Multi-window sharing — Type1 "Fail" | ⚠️ | The direction is right (6 instances vs 1). The measured cost per floating window is small (§3.2). |
| 6 Lazy construction — Type2/3 "Fail" | ⚠️ | Eager, yes. Measured: Type3New **1.2–2.4 ms / ~0.5 MB** per instance; Type2Hybrid **5–6 ms / 1.4–1.6 MB** (§3.1). |
| 7 Semantic keys · 8 vector vs raster icons | ✅ | |
| 9 Designer — `VsThemeExtension` | ⚠️ / ❔ | The `NullReferenceException` is confirmed when `GetEntryAssembly()` is `null` (T10, secondary AppDomain). The "VS XAML Designer returns null" mechanism is unverified. The `net48` designer surface runs in a managed process, so it is more likely to resolve the path against the designer's directory and throw `FileNotFoundException`. |
| 10 Template parity | ✅ | Mostly; see the `Expression` items below. |

### 2.3 `Type1Legacy` findings (report §2.1.A)

| Claim | Verdict | Evidence / correction |
| :--- | :---: | :--- |
| No `po:Freeze` in any AvalonDock theme XAML | ✅ | The only `presentation/options` namespace in `source/` is in the `MLibTest` sample |
| Spline borders inherit `Control`; `Focusable`/`IsTabStop` default to `true` | ✅ | T8: both `True` for `AeroSplineBorder` and `ExpressionSplineBorder` |
| Unfrozen `PathGeometry`/`Pen` allocated on every `OnRender` | ✅ | Unfrozen geometry passed to `DrawingContext` is also change-tracked |
| `ExpressionSplineBorder.cs:125` appends to `pfFill` after it was drawn | ✅ | Dead line with no visual effect, because the point duplicates the previous segment |
| Numbered `AeroColors` keys vs string keys | ✅ | Nuance: `BaseColor29Key` is *declared* in [`AeroColors.cs`](AvalonDock.Themes.Type1Legacy/AeroColors.cs) but defined in no XAML and used nowhere; 18–23 are commented out |
| "146 + 22 = 168 raster PNGs" | ❌ | `AvalonDock/Themes/Generic/Images` has **24** PNGs, so the total is **170** |
| `Expression` `LayoutDocumentPaneControl` lacks the `Model.ShowHeader` binding | ✅ | [`Expression/Theme.xaml:70`](AvalonDock.Themes.Type1Legacy/Themes/Expression/Theme.xaml); `ShowHeader` appears 0 times in that file |
| `Expression/Theme.xaml:1501` "binds `Model` instead of `LayoutItem`" | ❌ misdiagnosed | See §3.3. The real bug: the auto-hide flyout header has **no context menu at all** |
| `Type1Legacy` does not restyle `MenuItemEx`, so dark themes get light system menus | ✅ | `MenuItemEx` style is `BasedOn="{StaticResource {x:Type MenuItem}}"` |
| `Type1Legacy` does not style `ToggleAnchorablePaneTitle` | ✅ | It is only *used* (4 references), never styled |

### 2.4 `Type2Hybrid` findings (report §2.1.B)

| Claim | Verdict | Evidence / correction |
| :--- | :---: | :--- |
| 100% of C#-generated brushes frozen; `MergedDictionaries.Count == 1` at root | ✅ | T2: 103/103 C# brushes frozen |
| Coupling to `Type3New` "for ~120 lines" | ⚠️ | `VsThemeParser.cs` (152 lines) plus `VsThemeResourceLoader.cs` (49 lines) is about 200 lines |
| `internal` factory, eager constructor | ✅ | |
| Untrimmed `.vstheme.gz` (14.4–18.6 KB) | ✅, understated | Decompressed: **186–228 KB of XML, 33–51 categories, 734 `Environment` colours**, versus 77–78 colours in `Type3New`'s trimmed files. The whole document is loaded into an `XDocument` on **every** constructor call, which explains the 1.4–1.6 MB allocated per instance. |
| `IconGeometry.xaml` has "11" `PathGeometry` | ❌ | **10** in `Type2Hybrid` (`Type3New` has 11) |
| 4 `ResourceKeys` set but never read; 6 `MenuKeys` neither set nor read | ✅ | Plus `MenuKeys.TextBrushKey` is set in C# but read by no XAML (same in `Type3New`) |
| `MenuKeys.DropShadowEffectKey` never set | ✅ | Defined nowhere in either assembly. Submenus render without a shadow, while `<Grid Margin="0,0,5,5">` still reserves the shadow space. |
| …"emitting `PresentationTraceSources` lookup warnings" | ⚠️ | An unresolved `{DynamicResource}` is silent by default. It falls back to the property default and is only visible if `ResourceDictionary` tracing is switched on. |

### 2.5 `Type3New` findings (report §2.1.C)

| Claim | Verdict | Evidence / correction |
| :--- | :---: | :--- |
| `VS2015*`/`VS2022*` do not dispose `GetManifestResourceStream` | ✅ (low severity) | Manifest streams are `UnmanagedMemoryStream`s over the mapped image, and `VsThemeParser.Parse` copies them to a buffer. This is a hygiene issue, not a leak. |
| Constructing 9 themes "loads `Generic.xaml` 9 times" | ⚠️ | True, but BAML dictionaries load lazily: about 1.3 ms and 0.5 MB each in total (T1) |
| `MapMenuBrushes` uses inline `new ComponentResourceKey(...)` instead of `MenuKeys.*` | ✅ | Functionally identical (`ComponentResourceKey` compares by type and id); a maintainability issue only |
| Flat vs VS2022 `Generic.xaml` ~95% duplicated | ✅ | Measured: **96%** of non-blank lines shared |
| `OverlayButtons.xaml`, `MenuItem.xaml`, `IconGeometry.xaml` duplicated across Type2Hybrid and Type3New | ✅ | 99–100% identical |
| Every `ResourceKeys` brush populated (87/88) | ✅ | |

### 2.6 Cross-cutting engine bugs (report §2.2)

| Claim | Verdict | Evidence / correction |
| :--- | :---: | :--- |
| `OnThemeChanged` calls `_overlayWindow?.UpdateThemeResources()` without `oldTheme`, so the overlay leaks dictionaries | ✅ **confirmed live** | T6: overlay `MergedDictionaries` grew **1 → 2 → 3 → 4 → 5** over four switches and **stayed at 5 after `Theme = null`**. The colours stay correct only because the last-added dictionary wins lookup. |
| …same for `_navigatorWindow` | ⚠️ practically moot | `ShowNavigatorWindow()` creates the window, calls `ShowDialog()`, and then sets it to `null` ([`DockingManager.cs`](AvalonDock/DockingManager.cs) `ShowNavigatorWindow`). A theme change while that modal dialog is open is essentially impossible. |
| `LayoutDocumentFloatingWindowControl` never updates its own `_overlayWindow` | ✅, **worse than stated** | T6: after switching `VS2022Dark → VS2022Light`, the floating document's overlay still held **only the old `VS2022Dark` dictionary**. Drop targets dragged over a floating document window show the *previous* theme's colours. |
| `Theme : DependencyObject` binds instances to a dispatcher | ✅ (harmless) | `Theme` has no dependency properties and never calls `VerifyAccess`. In T13, a `VS2022DarkTheme` built on a worker thread rendered fine on the UI thread. |
| Public `DictionaryTheme()` leaves `ThemeResourceDictionary == null` | ✅, **worse than stated** | T11: assigning such a theme to `DockingManager.Theme` throws **`ArgumentNullException`** from `MergedDictionaries.Add(null)` |
| `ThemeManager.RegisterTheme` deduplicates by `GetType()` | ✅ | T9: two different runtime `VsTheme`s → `AvailableThemes == 1`. See also §4 (M8). |
| Nested `DropDownControlArea` in `LayoutAnchorableTabItem` "feeds `LayoutAnchorable` to the context menu" | ❌ | Dead markup, no functional effect. See §3.3. |

### 2.7 `.NET` comparison (report §4)

| Claim | Verdict | Note |
| :--- | :---: | :--- |
| `net48` lacks the `.NET 7–9` `ResourceDictionary` micro-optimisations, so freezing matters more there | ❔ | No source is given, and I could not substantiate it. The freezing benefits in §1.2 apply equally to all runtimes. |
| `.NET 9` adds `ThemeMode`, Fluent, and `SystemColors.AccentColor*` | ✅, needs a qualifier | `ThemeMode` shipped as **experimental** in `.NET 9` (diagnostic `WPF0001`) |
| Zero-NuGet rule on `net48` | ✅ | Confirmed: `ComponentTargetFrameworks` is `net48`, and the theme projects have no runtime `PackageReference`s |

---

## 3. Corrections in detail

### 3.1 Constructor cost (T1)

| Category | First instance in process (JIT + assembly load) | Each further instance |
| :--- | :--- | :--- |
| `Type1Legacy` | 0.2–1.9 ms, 0 KB | **0.00 ms, 0 KB** |
| `Type2Hybrid` (`Vs2013*`) | 75 ms (first) / 5 ms | **5.1–6.0 ms, 1.4–1.6 MB allocated** |
| `Type3New` (`VS2015/2022/2026*`) | 29 ms (first) / 1.7–9 ms | **1.2–2.4 ms, ~0.5 MB allocated** |

Pre-building all 12 dictionary themes for a theme picker costs about 30 ms and about 9 MB of mostly transient allocation. The report's "eager constructor" point is valid, but it is a **low-to-medium** priority. The cheapest big win is trimming the `vs2013*.vstheme.gz` files to the `Environment` category: that removes about 2/3 of `Type2Hybrid`'s constructor cost without any API change.

### 3.2 Per-window cost of URI themes (T5, T16)

- **Upper bound (T5):** forcing *every* resource in a URI theme to be realised costs 64–89 ms and 2.0–2.3 MB per extra window.
- **Realistic (T16, median time to `Float()` a document):**

| Theme | Median time | Median allocated | Dictionary instances held by 6 floating windows |
| :--- | :--- | :--- | :--- |
| `ExpressionDark` | 936 ms | 1,034 KB | 6 |
| `VS2010` | 731 ms | 1,122 KB | 6 |
| `VS2022Dark` | 835 ms | 981 KB | 1 |
| `Vs2013Dark` | 842 ms | 866 KB | 1 |

Window creation dominates. The extra dictionary instances cost roughly **50–250 KB per window** and no measurable time. Sharing the dictionary is still good practice, but the report's "Fail / Slow / High-Alloc" label overstates it. Caching the URI dictionary on `DockingManager` is a **low-priority** optimisation.

### 3.3 The `DropDownControlArea` diagnoses (T7, T17)

**What `DropDownControlArea` is.** It is a `ContentControl` that opens its menu from a class handler on `PreviewMouseRightButtonUp`. WPF re-raises that event on each element as `Mouse.PreviewMouseUp` tunnels from the root down.

**Nested areas (`LayoutAnchorableTabItem`, in all 8 template files).** The **outer** area is an ancestor, so it receives the tunnelling event first. It opens its menu with `DataContext = LayoutItem` and marks the event handled.

- T17: when the inner area's content is right-clicked, the outer menu opens with `DataContext='LayoutItem'` and the inner menu never opens.
- The inner area is also empty with a `null` background, so it is not even hit-testable (T7).

So the inner `DataContext="{Binding Path=Model}"` is **never used**. It is harmless dead markup: worth deleting, but not a bug.

**`Expression/Theme.xaml:1501`.** This is the *only* `DropDownControlArea` in `Expression`'s `LayoutAnchorableControl` template, which is the control `LayoutAutoHideWindowControl` hosts for auto-hide flyouts. It is empty with a `null` background, so it is never on the event route (T7).

Every other theme builds that header with `AnchorablePaneTitle`, which has its own working `DropDownControlArea` bound to `LayoutItem`. `Expression` hand-rolls the header instead, in the `AnchorableStyle` it sets on `LayoutAutoHideWindowControl` (lines 1412–1420, area at line 1501). Its implicit `LayoutAnchorableControl` style (line 1148) does not use `AnchorablePaneTitle` either.

**Result: right-clicking the header of an auto-hide flyout under `ExpressionDark`/`ExpressionLight` opens no context menu.** The `Model`-vs-`LayoutItem` binding would matter only after that is fixed. The fix is to use `AnchorablePaneTitle`, or to give the area content or a `Transparent` background *and* bind it to `LayoutItem`.

---

## 4. Findings the report missed

| # | Finding | Severity | Evidence |
| :--- | :--- | :---: | :--- |
| M1 | **`Theme = null` and `Theme = new GenericTheme()` behave differently for freezing.** The `ThemeInfo` path loads `generic.xaml` as a *theme dictionary*, which WPF freezes in full. Merging the same file through `GenericTheme` does not. | Info | T3 |
| M2 | **WPF freezes resources consumed through styles and templates.** As a result, ThemeSuperTestApp's resource auditor (which reads dictionaries) overstates runtime "unfrozen" counts. | Info / tooling | T14, T15 |
| M3 | **`Type2Hybrid/Themes/Generic.xaml` is ~99% identical to `Type3New/Themes/Generic.xaml` (VS2015).** Only 22 of 2,905 non-blank lines differ. `Type2Hybrid` is effectively a second copy of the VS2015 template set with its own `ResourceKeys` type and colour mapping. This is the single largest maintenance cost in the theme layer. | High (maintenance) | Line diff |
| M4 | **The four `Type1Legacy` `Theme.xaml` files share 87–88% of their lines** (about 1,900 lines each). Every template fix must be repeated four times; the `ShowHeader` gap in `Expression` is a symptom of that. | Medium (maintenance) | Line diff |
| M5 | **No context menu on `Expression` auto-hide flyout headers** (§3.3). | Medium (user-visible) | T7, template scan |
| M6 | **Floating document windows show stale drop-target colours** after a runtime theme switch. | Medium (user-visible) | T6 |
| M7 | **`DictionaryTheme()` (public, parameterless) is unusable.** Any subclass using it crashes when applied, with `ArgumentNullException`. | Medium (API) | T11 |
| M8 | **Every runtime `VsTheme` is named `"Vs"`.** `Theme.Name` is `GetType().Name.Replace("Theme", "")`, so two custom themes are indistinguishable to `ThemeManager.ApplyTheme(name)`. Also, the `ThemeManager(IEnumerable<Theme>)` constructor does **not** deduplicate (2 identical `VS2022Dark`s → 2 entries) while `RegisterTheme` does (2 different `VsTheme`s → 1 entry). ThemeSuperTestApp works around this with an overridden `Name` in `CustomRuntimeVsTheme`. | Medium (API) | T9 |
| M9 | **No theme supports Windows high contrast.** `HighContrast` appears only in the `Microsoft.Windows.Shell` interop files (`SystemParameters2.cs`, `NativeMethods.cs`). `Type2Hybrid`/`Type3New` hard-code VS palettes, and no theme switches to `SystemColors` when `SystemParameters.HighContrast` is `true`. This is an accessibility gap on every runtime. | Medium (a11y) | Search |
| M10 | **The existing test missed the overlay leak.** `DockingManager_RuntimeThemeSwitching_AcrossDictionaryAndUriThemes_DoesNotLeakDictionaries` only checks `DockingManager.Resources`. `Theme_ProvidesToggleDockingManagerStylesAndFrozenBrushes` only checks `SolidColorBrush`, so the unfrozen `PathGeometry` icons are not covered. | Medium (tests) | `VsThemeToggleDockingManagerTests.cs` |
| M11 | **`Type3New` defines `DockingButtonWidthKey`/`HeightKey` twice**: in `OverlayButtons.xaml` *and* in `VsThemeResourceBuilder` (the C# value wins). This is redundant. | Low | `grep` |
| M12 | **`Type1Legacy` declares `[ThemeInfo(…, SourceAssembly)]` but ships no `Themes/Generic.xaml`.** Harmless, but misleading. | Low | `AssemblyInfo.cs`, file check |
| M13 | **AvalonDock itself consumes a theme brush through an unfrozen path**: `ToggleDockingManager.cs:1680` uses `SetResourceReference`. Under `Type1Legacy` themes that brush stays unfrozen; this is the concrete argument for `po:Freeze`. | Low | `grep`, T14 |
| M14 | **Positive:** `DictionaryTheme` themes can be built on a worker thread and applied on the UI thread. Their C# brushes are frozen, and BAML values are created lazily on the thread that first reads them. | Info | T13 |
| M15 | **`Type2Hybrid` constructor parses about 200 KB of XML each time**, which accounts for most of its 1.4–1.6 MB allocation. | Low–Medium (perf) | §2.4, T1 |

---

## 5. Revised scorecard

| Criterion | `Type1Legacy` | `Type2Hybrid` | `Type3New` |
| :--- | :---: | :---: | :---: |
| Templates in BAML · `[XmlnsDefinition]` | Pass | Pass | Pass |
| Runtime dependency footprint | Pass | Partial (needs `Type3New`) | Pass |
| Freezables frozen at load | **Fail** (keyed brushes), mitigated at runtime by WPF style/template sealing | Partial (10 unfrozen icon geometries) | Partial (11 unfrozen icon geometries) |
| Multi-window dictionary sharing | Partial (separate instance per window; small measured cost) | Pass | Pass |
| Lazy construction | Pass | **Fail** (5–6 ms, 1.4–1.6 MB per instance) | Partial (1.2–2.4 ms, 0.5 MB per instance) |
| Semantic resource keys | Fail | Pass (some dead keys) | Pass |
| High-DPI icons | Fail (170 PNGs incl. generic) | Pass | Pass |
| XAML tooling / `App.xaml` merge | Pass | Partial | Partial (`{avalonDock:VsTheme}` breaks when there is no entry assembly) |
| Template parity / correctness | **Partial** (Expression: no `ShowHeader`, no auto-hide header menu; light menus on dark themes) | Pass | Pass |
| Template duplication | **High** (4 files, ~87% shared) | **Very high** (~99% copy of Type3New VS2015) | Medium (flat vs VS2022 ~96% shared) |
| High-contrast support | Partial (`SystemColors` used in places) | Fail | Fail |

---

## 6. Revised priorities

**P1 — user-visible bugs and crashes** — ✅ **Done (2026-11-28).** Implemented as follows (details differ slightly from the original wording below):

- **1:** all five theme hosts (`DockingManager`, floating windows including the document overlay, `NavigatorWindow`, `OverlayWindow`, `DetachedAnchorableWindow`) now track the exact dictionary they attached through `ThemeResourceAttacher`, so no `oldTheme` argument is needed (`ThemeHostDictionaryTests`).
- **2:** the existing Expression header was wrapped in a `DropDownControlArea`, keeping its look, instead of switching to `AnchorablePaneTitle` (`ExpressionThemeTemplateTests`).
- **3:** `DictionaryThemeTests`; all 12 built-in dictionary themes are lazy.
- **4:** item 4 in the list below; adds `Name` and `BasePalette` (`VsThemeExtensionTests`).
- **5:** item 5 in the list below; `Theme.Name` is settable and a VS2010-style override uses `protected virtual DefaultName` (`ThemeNamingTests`).

See `documentation/migration/breaking-changes.md` for the API notes.

1. **Overlay dictionaries.**
   - Pass `oldTheme` to `_overlayWindow?.UpdateThemeResources(oldTheme)` in `DockingManager.OnThemeChanged`.
   - Make `OverlayWindow.UpdateThemeResources` remove its tracked dictionary when the new theme is `null`.
   - Add `UpdateThemeResources(Theme oldTheme)` to `LayoutDocumentFloatingWindowControl` so it forwards to its `_overlayWindow`.
   - The `_navigatorWindow` part is optional, because that window is recreated on every <kbd>Ctrl</kbd>+<kbd>Tab</kbd>.
2. **`Expression` templates.** Restore the auto-hide header context menu (use `AnchorablePaneTitle` as the other themes do) and add the missing `Model.ShowHeader` binding.
3. **`DictionaryTheme` constructor.** Make `DictionaryTheme()` `protected` and give it a lazy factory (for example `protected virtual ResourceDictionary CreateResourceDictionary()`), so subclasses cannot produce a `null` dictionary. This also fixes eager construction.
4. **`VsThemeExtension`.**
   - Fall back to `AppDomain.CurrentDomain.BaseDirectory` when there is no entry assembly.
   - Validate `Path`.
   - Return `null` in design mode instead of throwing.
   - Route `.json` files to `VsTheme.FromJson`.
5. **Theme naming.** Add a name argument (or a settable `Name`) for runtime `VsTheme`s. Make `ThemeManager` deduplicate consistently by `Name` in both the constructor and `RegisterTheme`.

**P2 — freezing hygiene (cheap, low risk)** — ✅ **Done (2026-11-28).** All 18 themes are 100% frozen, enforced by `ThemeFreezeComplianceTests`. See the "Built-in Theme Brushes and Geometries Are Frozen" entry in `documentation/migration/breaking-changes.md`.

6. Add `po:Freeze="True"` (with `mc:Ignorable="po"`) to keyed constant brushes in `Type1Legacy`, `generic.xaml`, and both `IconGeometry.xaml` files. **Do not** freeze the bound drag-handle `DrawingBrush`es.
7. Spline borders: set `Focusable=false` and `IsTabStop=false` in static metadata (or derive from `FrameworkElement`), cache frozen geometry per `RenderSize`, and remove the dead line 125.

**P3 — performance**

8. Trim `vs2013*.vstheme.gz` to `Environment` (the biggest constructor win).
9. Optionally cache URI theme dictionaries on `DockingManager` (low measured gain).

**P4 — maintenance**

10. Fold `Type2Hybrid`'s template into `Type3New`'s VS2015 template. Keep `Vs2013*Theme` as a palette and key-mapping layer, or migrate it onto `Type3New.ResourceKeys`. This removes about 3,000 lines of duplicate XAML and the cross-assembly coupling.
11. Factor the shared `Type1Legacy` templates.
12. Remove the dead keys and the dead nested `DropDownControlArea`. Either define `MenuKeys.DropShadowEffectKey` or drop the `Effect` binding and the reserved margin.
13. Remove the duplicate `DockingButtonWidthKey`/`HeightKey` definitions in `Type3New`.

**P5 — tests and accessibility**

14. Add tests for:
    - overlay merged-dictionary count after theme switches, including the floating-document overlay;
    - `IsFrozen` on *all* Freezables in `DictionaryTheme` dictionaries, not just `SolidColorBrush`;
    - the `Expression` auto-hide header context menu;
    - `DictionaryTheme()` misuse;
    - `VsThemeExtension` with no entry assembly.
15. Decide on a high-contrast strategy. For example, a `SystemColors`-backed `DictionaryTheme` that is selected automatically when `SystemParameters.HighContrast` is `true`.

---

## Appendix A — Freezable census per theme dictionary (T2)

Measured as AvalonDock attaches the dictionary, before any rendering.

| Theme | Freezables | Frozen | Unfrozen (by type) |
| :--- | ---: | ---: | :--- |
| Generic (via `GenericTheme`) | 1 | 0 | 1 `SolidColorBrush` |
| Aero | 31 | 0 | 16 `SolidColorBrush`, 15 `LinearGradientBrush` |
| ExpressionDark / Light | 15 / 14 | 0 | 15 / 14 `SolidColorBrush` |
| Metro | 12 | 0 | 8 `SolidColorBrush`, 4 `LinearGradientBrush` |
| VS2010 | 26 | 0 | 15 `SolidColorBrush`, 10 `LinearGradientBrush`, 1 `DrawingBrush` |
| Vs2013 Blue / Dark / Light | 113 | 103 | 10 `PathGeometry` |
| VS2015 / VS2022 / VS2026 (all variants) | 110 | 99 | 11 `PathGeometry` |

## Appendix B — Harness experiments

| ID | What it checks |
| :--- | :--- |
| T1 | Cold and warm constructor time and allocation for all 18 themes |
| T2 | `IsFrozen` census of every attached dictionary |
| T3 | `ThemeInfo` theme-dictionary auto-freeze vs `GenericTheme` merge |
| T4 | Style sealing freezes inline `Setter` values |
| T5 | Upper bound of per-window URI dictionary cost |
| T6 | `OverlayWindow` merged-dictionary growth (main and floating document) |
| T7 | Hit-testing of an empty `DropDownControlArea` |
| T8 | Spline-border focus defaults |
| T9 | `ThemeManager` and `VsTheme.Name` |
| T10 | `VsThemeExtension` with a `null` entry assembly |
| T11 | `DictionaryTheme()` misuse |
| T12 | Frozen vs unfrozen sharing benchmark |
| T13 | Cross-thread construction |
| T14 | Which consumption paths freeze a keyed resource |
| T15 | Freeze state after a real layout renders |
| T16 | Floating-window open cost by theme type |
| T17 | Nested `DropDownControlArea` with real tunnelling input |