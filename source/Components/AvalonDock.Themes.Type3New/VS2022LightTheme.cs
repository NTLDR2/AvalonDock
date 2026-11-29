using System.Windows;

namespace AvalonDock.Themes.Type3New
{
	/// <summary>
	/// VS2022 Light theme loaded from an embedded .vstheme resource file.
	/// Uses VS2022-specific control templates with square corners and modern tab design.
	/// </summary>
	public class VS2022LightTheme : VsTheme
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="VS2022LightTheme"/> class.
		/// The resource dictionary is built on first use.
		/// </summary>
		public VS2022LightTheme()
		{
		}

		/// <inheritdoc/>
		protected override ResourceDictionary CreateResourceDictionary()
		{
			return EmbeddedVsThemeFactory.Build("AvalonDock.Themes.Type3New.Resources.vs2022light.vstheme", EmbeddedVsThemeFactory.VS2022GenericXamlUri);
		}
	}
}