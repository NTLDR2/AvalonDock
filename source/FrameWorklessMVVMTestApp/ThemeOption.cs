using System;
using System.Collections.Generic;
using AvalonDock.Themes;
using AvalonDock.Themes.Type1Legacy;
using AvalonDock.Themes.Type2Hybrid;
using AvalonDock.Themes.Type3New;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Strongly-typed descriptor for an AvalonDock v5 <see cref="Themes.Theme"/> that instantiates and caches
	/// its underlying <see cref="Themes.Theme"/> lazily on first access.
	/// </summary>
	public sealed class ThemeOption
	{
		/// <summary>
		/// Stable identifier of the default startup theme (<see cref="VisualStudio2010BlueTheme"/>).
		/// </summary>
		public const string DefaultThemeId = "VisualStudio2010-Blue";

		private readonly Func<Theme> _themeFactory;
		private Theme _cachedTheme;

		/// <summary>
		/// Initializes a new instance of the <see cref="ThemeOption"/> class.
		/// </summary>
		/// <param name="id">Stable identifier key (such as <c>"VisualStudio2010-Blue"</c> or <c>"VS2026Dark"</c>).</param>
		/// <param name="displayName">Human-readable label shown in the theme selector <c>ComboBox</c>.</param>
		/// <param name="category">Theme engine tier (<c>"Type1Legacy"</c>, <c>"Type2Hybrid"</c>, or <c>"Type3New"</c>).</param>
		/// <param name="themeFactory">Lazy factory invoked once when <see cref="Theme"/> is first read.</param>
		public ThemeOption(string id, string displayName, string category, Func<Theme> themeFactory)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Theme identifier cannot be null or whitespace.", nameof(id));
			}

			if (string.IsNullOrWhiteSpace(displayName))
			{
				throw new ArgumentException("Theme display name cannot be null or whitespace.", nameof(displayName));
			}

			Id = id;
			DisplayName = displayName;
			Category = category ?? string.Empty;
			_themeFactory = themeFactory ?? throw new ArgumentNullException(nameof(themeFactory));
		}

		/// <summary>
		/// Gets the stable identifier key of this theme option.
		/// </summary>
		public string Id { get; }

		/// <summary>
		/// Gets the human-readable display name shown in the UI.
		/// </summary>
		public string DisplayName { get; }

		/// <summary>
		/// Gets the AvalonDock v5 theme package category (<c>Type1Legacy</c>, <c>Type2Hybrid</c>, or <c>Type3New</c>).
		/// </summary>
		public string Category { get; }

		/// <summary>
		/// Gets the lazily constructed and cached <see cref="Themes.Theme"/> instance bound to <c>DockingManager.Theme</c>.
		/// </summary>
		public Theme Theme => _cachedTheme ?? (_cachedTheme = _themeFactory());

		/// <summary>
		/// Builds the complete 18-theme catalog spanning all three AvalonDock v5.1.0 zero-dependency theme packages.
		/// </summary>
		/// <returns>A read-only list of all 18 built-in <see cref="ThemeOption"/> descriptors.</returns>
		public static IReadOnlyList<ThemeOption> CreateBuiltInCatalog()
		{
			return new ThemeOption[]
			{
				// Tier 1: Classic pack-URI themes (AvalonDock.Themes.Type1Legacy + built-in GenericTheme)
				new ThemeOption(DefaultThemeId, "Visual Studio 2010 Blue", "Type1Legacy", () => new VisualStudio2010BlueTheme()),
				new ThemeOption("ExpressionDark", "Expression Dark", "Type1Legacy", () => new ExpressionDarkTheme()),
				new ThemeOption("ExpressionLight", "Expression Light", "Type1Legacy", () => new ExpressionLightTheme()),
				new ThemeOption("Metro", "Metro", "Type1Legacy", () => new MetroTheme()),
				new ThemeOption("Aero", "Aero", "Type1Legacy", () => new AeroTheme()),
				new ThemeOption("Generic", "Generic (Built-in)", "Type1Legacy", () => new GenericTheme()),

				// Tier 2: Compressed .vstheme.gz DictionaryTheme palettes (AvalonDock.Themes.Type2Hybrid)
				new ThemeOption("Vs2013Dark", "VS 2013 Dark", "Type2Hybrid", () => new Vs2013DarkTheme()),
				new ThemeOption("Vs2013Blue", "VS 2013 Blue", "Type2Hybrid", () => new Vs2013BlueTheme()),
				new ThemeOption("Vs2013Light", "VS 2013 Light", "Type2Hybrid", () => new Vs2013LightTheme()),

				// Tier 3: Modern VsTheme (.vstheme + pure-C# VS2026 JSON color overrides, AvalonDock.Themes.Type3New)
				new ThemeOption("VS2015Dark", "VS 2015 Dark", "Type3New", () => new VS2015DarkTheme()),
				new ThemeOption("VS2015Blue", "VS 2015 Blue", "Type3New", () => new VS2015BlueTheme()),
				new ThemeOption("VS2015Light", "VS 2015 Light", "Type3New", () => new VS2015LightTheme()),
				new ThemeOption("VS2022Dark", "VS 2022 Dark", "Type3New", () => new VS2022DarkTheme()),
				new ThemeOption("VS2022Blue", "VS 2022 Blue", "Type3New", () => new VS2022BlueTheme()),
				new ThemeOption("VS2022Light", "VS 2022 Light", "Type3New", () => new VS2022LightTheme()),
				new ThemeOption("VS2026Dark", "VS 2026 Dark", "Type3New", () => new VS2026DarkTheme()),
				new ThemeOption("VS2026Blue", "VS 2026 Blue", "Type3New", () => new VS2026BlueTheme()),
				new ThemeOption("VS2026Light", "VS 2026 Light", "Type3New", () => new VS2026LightTheme()),
			};
		}

		/// <inheritdoc/>
		public override string ToString() => DisplayName;
	}
}