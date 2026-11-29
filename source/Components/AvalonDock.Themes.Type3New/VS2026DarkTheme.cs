using System.Windows;

namespace AvalonDock.Themes.Type3New
{
	/// <summary>
	/// VS2026 Dark theme. Built from the VS2022 Dark base palette with a VS2026 JSON
	/// override that applies the Fluent accent and the new independent header/tab colors.
	/// </summary>
	public class VS2026DarkTheme : VsTheme
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="VS2026DarkTheme"/> class.
		/// The resource dictionary is built on first use.
		/// </summary>
		public VS2026DarkTheme()
		{
		}

		/// <inheritdoc/>
		protected override ResourceDictionary CreateResourceDictionary()
		{
			return Vs2026ThemeFactory.Build(
				"AvalonDock.Themes.Type3New.Resources.vs2022dark.vstheme",
				"AvalonDock.Themes.Type3New.Resources.vs2026dark.json",
				EmbeddedVsThemeFactory.VS2022GenericXamlUri);
		}
	}
}