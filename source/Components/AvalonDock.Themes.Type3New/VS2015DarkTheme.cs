using System.Windows;

namespace AvalonDock.Themes.Type3New
{
	/// <summary>
	/// VS2015 Dark theme loaded from an embedded .vstheme resource file.
	/// </summary>
	public class VS2015DarkTheme : VsTheme
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="VS2015DarkTheme"/> class.
		/// The resource dictionary is built on first use.
		/// </summary>
		public VS2015DarkTheme()
		{
		}

		/// <inheritdoc/>
		protected override ResourceDictionary CreateResourceDictionary()
		{
			return EmbeddedVsThemeFactory.Build("AvalonDock.Themes.Type3New.Resources.vs2015dark.vstheme", null);
		}
	}
}