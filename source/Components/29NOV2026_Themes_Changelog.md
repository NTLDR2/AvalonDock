# AvalonDock v5 Themes Changelog: 28–29 Nov 2026

This file summarizes all theme work from 28–29 Nov 2026 in the NTLDR2 fork (`v5.1.0`, `net48`): the audit, the performance fix, the bug fixes, one rename, and the cosmetic changes.

| # | Work item | Status |
| :--- | :--- | :--- |
| 1 | [Theme architecture audit](#1-theme-architecture-audit) | Done |
| 2 | [Freeze all theme Freezables (performance)](#2-freeze-all-theme-freezables-performance) | Done, committed in `c2f2d13` |
| 3 | [Hard rename: `VS2010` → `VisualStudio2010-Blue`](#3-hard-rename-vs2010--visualstudio2010-blue) | Done, not committed |
| 4 | [P1 bug fixes (crashes and user-visible bugs)](#4-p1-bug-fixes) | Done, not committed |
| 5 | [Cosmetics: square corners and taller tabs and title bars](#5-cosmetics-square-corners-and-taller-tabs-and-title-bars) | Done, not committed |

**Verification status (end of day):**
- Build: `dotnet build source/AvalonDock.sln -c Release --warnaserror` gives 0 warnings and 0 errors.
- Unit and STA tests: 616 of 616 pass with `--filter "Category!=FlaUI" -m:1`.
- ThemeSuperTestApp sweep of all 18 themes: 0 unfrozen Freezables and 57 WPF trace errors. The trace errors were already present before this work.
- FlaUI UI-automation suite: **not run**. It needs an interactive desktop, and `SendInput` is blocked in the agent environment.

---

## 1. Theme architecture audit

- Rescanned [THEMES-ANALYSIS-AND-BEST-PRACTICES.md](THEMES-ANALYSIS-AND-BEST-PRACTICES.md): how `Type1Legacy`, `Type2Hybrid` and `Type3New` follow WPF best practices, with pros and cons for each category.
- Wrote a second, independent audit, [THEMES-ANALYSIS-AND-BEST-PRACTICES_ByClaude.md](THEMES-ANALYSIS-AND-BEST-PRACTICES_ByClaude.md).
  - It checks the first report's claims with a small test harness (tests T1–T19).
  - It lists what the first report missed.
  - It explains why every theme brush should be frozen.
  - It sets the priorities for the work below: P1 bugs and P2 freezing.
- Both reports now have notes recording the rename and marking the completed P1 and P2 items.
- Deleted stale, redundant `source/Components/THEMES.md` (superseded by `documentation/themes/index.md`, `THEMES-ANALYSIS-AND-BEST-PRACTICES*.md`, and this changelog) and updated repository doc links.

---

## 2. Freeze all theme Freezables (performance)

*Committed in `c2f2d13`.*

An unfrozen `Brush`, `Pen` or `Geometry` keeps a list of every element that uses it and watches itself for changes. A frozen one is immutable: it needs none of that work and can be shared across threads.

**Before:** every built-in theme left keyed resources unfrozen.

| Theme | Unfrozen resources |
| :--- | ---: |
| Generic | 1 |
| Aero | 31 |
| Expression Dark / Light | 15 / 14 |
| Metro | 12 |
| VS2010 | 26 |
| Vs2013, each variant | 10 |
| VS2015 / VS2022 / VS2026, each variant | 11 |

**What changed:**
- **XAML:** added `po:Freeze="True"` (with `mc:Ignorable="po"`) to the keyed constant brushes, pens and icon geometries in:
  - `generic.xaml`;
  - all `Type1Legacy` dictionaries;
  - both `IconGeometry.xaml` files.

  The bound drag-handle `DrawingBrush`es are deliberately left unfrozen, because freezing a bound Freezable throws.
- **C# hot paths:** these now reuse cached frozen instances instead of creating unfrozen ones on every use:
  - **`ToggleDockDragOverlay.OnRender`:** cached brushes, pens and `FormattedText`. In a micro-benchmark of 2,000 repaints of 8 zones, the time dropped from 45.8 ms / 14.2 MB to 3.9 ms / 5.9 MB.
  - **Spline tab borders:** cached geometry and pen.
  - **`ToggleDockingManager`:** static brushes for the minimize icon and the separators.
  - **Drop targets:** the drop-target preview geometries.
  - **Overlay buttons:** the `OverlayButtons.xaml` transforms.
- **Helper:** `FreezableExtensions.Frozen()`.
- **Guard test:** `ThemeFreezeComplianceTests` fails if any of the 18 themes ships an unfrozen resource.
- **Docs:** a breaking-change entry, "Built-in Theme Brushes and Geometries Are Frozen". Code that changes a theme brush must now `Clone()` it first.

**After:** 0 unfrozen resources across all 18 themes.

---

## 3. Hard rename: `VS2010` → `VisualStudio2010-Blue`

The theme is the classic Visual Studio 2010 *Blue* skin, so the old name was ambiguous. This is a **hard rename**: no `[Obsolete]` alias and no forwarding dictionary.

| What | Old | New |
| :--- | :--- | :--- |
| Class | `VS2010Theme` | `VisualStudio2010BlueTheme` |
| `Theme.Name` (`ThemeManager.ApplyTheme(...)`) | `"VS2010"` | `"VisualStudio2010-Blue"` |
| Folder and pack URI | `Themes/VS2010/` | `Themes/VisualStudio2010-Blue/` |
| Resource keys (145) | `AvalonDock_ThemeVS2010_*` | `AvalonDock_ThemeVisualStudio2010Blue_*` |
| Docs page | `documentation/themes/vs2010.md` | `documentation/themes/visualstudio2010-blue.md` |

**Files updated:**
- **Theme assembly:** 37 files moved with `git mv`. 66 image pack paths and 145 keys were rewritten by script, with the counts checked.
- **Theme metadata:** `NamespaceDoc.cs` and the csproj `Description`.
- **Apps and tests:** every reference in ExperimentalTestApp, FrameWorklessMVVMTestApp, TestApp, ThemeSuperTestApp (catalog ID and display name "Visual Studio 2010 Blue") and the tests.
- **Docs:** about 25 documentation, agent and root files.
- **Kept on purpose:** mentions of the historical upstream `VS2010` name, such as the old package names and the upstream column in the README.

**Migration:**
- `breaking-changes.md` has an old → new table.
- **Warning:** apps that override the old `AvalonDock_ThemeVS2010_*` keys still compile, but the overrides stop applying without any error.
- **Deferred:** renaming the other VS theme families (`VS2015*`, `Vs2013*` and the rest) was postponed.

---

## 4. P1 bug fixes

### 4.1 Theme dictionaries leaking or going stale in theme windows

- **Bug:**
  - The drag `OverlayWindow` merged a new theme dictionary on every theme switch and never removed the old one, so the dictionaries piled up.
  - Floating document windows never updated their own overlay, so it kept the old theme.
  - Each window removed "the previous theme" by matching its `Source` URI. That could also remove a dictionary the application had merged itself.
- **Fix:** new internal helper [`ThemeResourceAttacher`](AvalonDock/Themes/ThemeResourceAttacher.cs). Each window remembers the exact dictionary instance it attached and removes only that one.
  - It is used by all five windows that host a theme dictionary: `DockingManager`, `LayoutFloatingWindowControl` (anchorable and document), `NavigatorWindow`, `OverlayWindow` and `DetachedAnchorableWindow`.
  - `LayoutDocumentFloatingWindowControl` now passes theme updates on to its own overlay window.
  - The internal `UpdateThemeResources` methods no longer take a theme argument. The public `DetachedAnchorableWindow.UpdateThemeResources(oldTheme, newTheme)` signature is unchanged.
- **Tests:** `ThemeHostDictionaryTests`.

### 4.2 Expression theme templates

- **Bug:**
  - Right-clicking the auto-hide flyout header showed no context menu.
  - The document pane ignored `ShowHeader`.
- **Fix:** in `Type1Legacy/Themes/Expression/Theme.xaml`:
  - The existing header is wrapped in a `DropDownControlArea` bound to the `LayoutItem`, so it looks the same as before.
  - The empty, unclickable menu area was removed.
  - A `Model.ShowHeader` visibility binding was added to the document tab strip.
- **Tests:** `ExpressionThemeTemplateTests`.

### 4.3 `DictionaryTheme` could return `null`, and built-in themes did work at construction

- **Bug:**
  - The public parameterless constructor let a subclass hand out a `null` dictionary, which caused a `NullReferenceException` when the theme was applied.
  - Every built-in VS theme parsed its palette and built its dictionary as soon as it was constructed, so a theme picker paid that cost for every theme.
- **Fix:**
  - **Constructors:** both are now `protected`, and `base(null)` throws `ArgumentNullException`.
  - **Lazy dictionary:** `ThemeResourceDictionary` is built on first read by the new `protected virtual ResourceDictionary CreateResourceDictionary()`, then cached. If nothing creates a dictionary, the first read throws a clear `InvalidOperationException`.
  - **Built-in themes:** all 12 (`Vs2013*`, `VS2015*`, `VS2022*`, `VS2026*`) build their dictionary lazily.
  - **Shared helpers:** new internal `EmbeddedVsThemeFactory` for loading embedded palettes, plus a `protected VsTheme()` constructor.
  - **ThemeSuperTestApp:** its cold-constructor timer now includes building the dictionary, so the profiler numbers stay comparable.
- **Tests:** `DictionaryThemeTests`.

### 4.4 Theme naming and `ThemeManager` duplicate detection

- **Bug:**
  - Every runtime `VsTheme` was named `"Vs"`, so two custom themes could not be told apart.
  - `RegisterTheme` treated themes of the same CLR type as duplicates, so a second `VsTheme` was silently dropped. The constructor did not check for duplicates at all.
- **Fix:**
  - **Settable name:** `Theme.Name` can be set; a blank value restores the default.
  - **Default name:** `protected virtual DefaultName` removes only a *trailing* `"Theme"`, so `ThemeAlphaTheme` becomes `"ThemeAlpha"` instead of `"Alpha"`. `VisualStudio2010BlueTheme` overrides `DefaultName`.
  - **Duplicates:** `ThemeManager` now matches themes by `Name`, ignoring case, in both the constructor and `RegisterTheme`. The first theme registered wins.
  - **Invalid themes:** a `null` theme throws `ArgumentNullException`; a blank name throws `ArgumentException`.
- **Tests:** `ThemeNamingTests`.

### 4.5 `{avalonDock:VsTheme}` markup extension hardening

- **Bug:**
  - A relative path caused a `NullReferenceException` when there was no entry assembly (add-ins, secondary AppDomains).
  - A missing `Path` failed with an obscure error.
  - The XAML designer tried to read the file.
  - `.json` files were sent to the `.vstheme` parser.
- **Fix:** [`VsThemeExtension`](AvalonDock.Themes.Type3New/VsThemeExtension.cs):
  - Relative paths fall back to `AppDomain.CurrentDomain.BaseDirectory`.
  - A missing `Path` throws `InvalidOperationException`.
  - It returns `null` in the designer.
  - `.json` files go to `VsTheme.FromJson`.
  - New properties: `Name`, and `BasePalette` (new enum [`VsThemeBasePalette`](AvalonDock.Themes.Type3New/VsThemeBasePalette.cs)). A `VS2022*` base palette also selects the `Themes/VS2022/Generic.xaml` control templates (subsequently squared to `CornerRadius="0"` in §5).

  Example: `{avalonDock:VsTheme Path=Themes/ocean.json, BasePalette=VS2022Dark, Name=Ocean}`
- **Tests:** `VsThemeExtensionTests`, including a secondary AppDomain with no entry assembly.

---

## 5. Cosmetics: square corners and taller tabs and title bars

The goal was square edges everywhere and taller, less cramped tabs and pane title bars.

**VisualStudio2010-Blue** was edited by hand by the owner: every `CornerRadius="0"`, plus `Padding="4"` and `Padding="5"` in selected places.

**Ported** by role to `Type2Hybrid` (VS2013) and `Type3New` (VS2015, VS2022, VS2026). The files changed are both `Themes/Generic.xaml` files, `Type3New/Themes/VS2022/Generic.xaml` and both `OverlayButtons.xaml` files. Metro, Expression and Aero were left unchanged on purpose.

| Element | VisualStudio2010-Blue (manual) | VS2013 / VS2015 / VS2022 / VS2026 (ported) |
| :--- | :--- | :--- |
| All corners | `CornerRadius="0"`, including `WindowChrome` | Every literal corner set to `0`. In VS2022/2026 the shared `TopCornerRadius`, `BottomCornerRadius` and similar resources are also `0`. Includes the `ToggleDockingManager` sidebar buttons, sidebar title and tabs, and the drag-indicator buttons. |
| Pane title bar | `Padding="5"` | Title bar spacing `2,2,3,3` → `5`. Also applied to VS2013's matching sidebar title bar. |
| Document tab | Tab `Padding="4"`, inner header `0` | Header `Padding` → `4`, inner content margin → `0`. The fixed tab heights were removed (`Height="19"`, plus `Height="25"` in VS2022). Selected and active tab triggers now keep `Padding` at `4` instead of `0`. |
| Tool-window (bottom) tab | `Padding="4"` | Content inset `6,1,6,3` → `6,4`. This is 4px taller; the 6px horizontal spacing was kept so the tabs don't get narrower. |
| Floating document header | `Padding="4"` | `0` → `4` |
| Floating tool-window header | `Padding="5"` | `2,2,3,3` → `5` |

**Checked with** before/after screenshots of all 18 themes:
- Pane title bars, document tabs and tool-window tabs are visibly taller, with square corners.
- 0 unfrozen resources and 57 trace errors, both unchanged.
- **Not checked:** the floating-window headers, because floating windows don't appear in the automated screenshots.

---

## 6. Breaking changes (summary)

All of these are listed in [documentation/migration/breaking-changes.md](../../documentation/migration/breaking-changes.md).

| Change | Impact | Action |
| :--- | :--- | :--- |
| Built-in theme brushes, pens and geometries are frozen | Low | `Clone()` a theme resource before changing it, or override its key |
| `VS2010Theme` hard-renamed to `VisualStudio2010BlueTheme` (name, folder, pack URIs, 145 keys) | Medium | Update the class, theme name, URIs and key overrides. Old key overrides fail silently. |
| `DictionaryTheme` constructors are `protected`; `base(null)` throws; the dictionary is built lazily | Low | Pass a non-null dictionary or override `CreateResourceDictionary()` |
| `Theme.Name` is settable and its default strips only a trailing `"Theme"`; `ThemeManager` matches themes by name and rejects `null` or blank names | Low | Give runtime themes of the same class distinct `Name`s |
| Square corners and taller tabs and title bars in VS2013, VS2015, VS2022, VS2026 and VisualStudio2010-Blue | Visual only | None. Pixel-exact layout code or screenshots may need updating. |

---

## 7. Tests added or extended

| Fixture | Covers |
| :--- | :--- |
| `ThemeFreezeComplianceTests` (and `ToggleDockDragOverlayRenderTests`) | All 18 themes 100% frozen; drag overlay renders with frozen resources |
| `ThemeHostDictionaryTests` | One theme dictionary per window across theme switches (`DockingManager` overlay, floating document overlay, navigator); app-merged dictionaries survive; the same instance is shared by all windows |
| `ExpressionThemeTemplateTests` | Expression auto-hide header right-click menu; `ShowHeader` true and false |
| `DictionaryThemeTests` | `base(null)` throws; no factory throws; a factory returning `null` throws; the factory is called once and cached; all 12 built-in dictionary themes are lazy |
| `ThemeNamingTests` | Trailing-suffix removal; settable name with blank reset; two `VsTheme`s with distinct names; name-based duplicate handling in the constructor and `RegisterTheme`; `null` and blank names rejected |
| `VsThemeExtensionTests` | `.vstheme`, `.vstheme.gz` and `.json` files; `Name`; VS2022 versus VS2015 templates from `BasePalette`; missing `Path`; designer mode; secondary AppDomain with no entry assembly |
| `VsThemeToggleDockingManagerTests` (extended) | Identity of the renamed `VisualStudio2010BlueTheme` |

---

## 8. Known caveats and follow-ups

- **FlaUI suite:** not run here. Run it locally:
  ```powershell
  dotnet test source/AvalonDock.sln -c Release --no-build --filter "Category=FlaUI" --framework net48 -m:1
  ```
- **Manual checks still to do:**
  - floating-window headers after the padding change;
  - right-click on the Expression auto-hide header (covered by a unit test, not tried by hand).
- **Existing noise:**
  - NUnit logs an "unloaded appdomain" engine message when the test run closes. It was already there before this work, and no tests fail.
  - `CaliburnDockTestAppTests.DocumentClosePipeline_EnforcesDirtyVetoConfirmAndSerializesCloseAllPrompts` failed once in a full run and passed when re-run, so it looks flaky.
- **Cleanup completed:** deleted stale `source/Components/THEMES.md`, removed the temporary `Themes/VisualStudio2010-Blue/Theme.xaml.bak` backup file, and synchronized documentation across `AGENTS.md`, `README.md`, `REPO_MAP.md`, `ROADMAP.md`, `SLOC_Report.md`, `.agents/skills/`, and `documentation/`.
- **Deferred:**
  - renaming the other VS theme families to the long `VisualStudio…` form;
  - square corners and padding for Metro, Expression and Aero (excluded on purpose).

**Suggested commit messages**, in the format `[Fix|Feature] #<id> - [Topic] …`:
1. `[Feature] #<id> - [Themes] Hard-rename VS2010 theme to VisualStudio2010-Blue`
2. `[Fix] #<id> - [Themes] Track attached theme dictionary in all theme windows`
3. `[Fix] #<id> - [Themes] Expression: auto-hide header context menu and ShowHeader binding`
4. `[Fix] #<id> - [Themes] DictionaryTheme: protected ctors and lazy CreateResourceDictionary`
5. `[Fix] #<id> - [Themes] Settable Theme.Name and name-based ThemeManager deduplication`
6. `[Fix] #<id> - [Themes] Harden VsThemeExtension (paths, designer, JSON, Name, BasePalette)`
7. `[Feature] #<id> - [Themes] Square corners and taller tabs and title bars for VS2010-Blue, VS2013, VS2015, VS2022, VS2026`
