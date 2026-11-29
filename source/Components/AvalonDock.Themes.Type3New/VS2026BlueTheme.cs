using System.Windows;

namespace AvalonDock.Themes.Type3New
{
	/// <summary>
	/// VS2026 Blue theme. Built from the VS2022 Blue base palette with a VS2026 JSON
	/// override that applies the Fluent accent and the new independent header/tab colors.
	/// </summary>
	public class VS2026BlueTheme : VsTheme
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="VS2026BlueTheme"/> class.
		/// The resource dictionary is built on first use.
		/// </summary>
		public VS2026BlueTheme()
		{
		}

		/// <inheritdoc/>
		protected override ResourceDictionary CreateResourceDictionary()
		{
			return Vs2026ThemeFactory.Build(
				"AvalonDock.Themes.Type3New.Resources.vs2022blue.vstheme",
				"AvalonDock.Themes.Type3New.Resources.vs2026blue.json",
				EmbeddedVsThemeFactory.VS2022GenericXamlUri);
		}
	}
}