using System.Windows;

namespace AvalonDock.Themes.Type3New
{
	/// <summary>
	/// VS2026 Light theme. Built from the VS2022 Light base palette with a VS2026 JSON
	/// override that applies the Fluent accent and the new independent header/tab colors.
	/// </summary>
	public class VS2026LightTheme : VsTheme
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="VS2026LightTheme"/> class.
		/// The resource dictionary is built on first use.
		/// </summary>
		public VS2026LightTheme()
		{
		}

		/// <inheritdoc/>
		protected override ResourceDictionary CreateResourceDictionary()
		{
			return Vs2026ThemeFactory.Build(
				"AvalonDock.Themes.Type3New.Resources.vs2022light.vstheme",
				"AvalonDock.Themes.Type3New.Resources.vs2026light.json",
				EmbeddedVsThemeFactory.VS2022GenericXamlUri);
		}
	}
}