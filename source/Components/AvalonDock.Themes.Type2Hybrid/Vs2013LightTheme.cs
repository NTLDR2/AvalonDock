using System.Windows;

namespace AvalonDock.Themes.Type2Hybrid
{
	/// <summary>
	/// VS2013 Light theme, built at runtime from the embedded GZIP-compressed .vstheme palette.
	/// </summary>
	public class Vs2013LightTheme : DictionaryTheme
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="Vs2013LightTheme"/> class.
		/// The resource dictionary is built on first use.
		/// </summary>
		public Vs2013LightTheme()
		{
		}

		/// <inheritdoc/>
		protected override ResourceDictionary CreateResourceDictionary()
		{
			return VsThemePaletteFactory.BuildDictionary(VsThemeResources.Light);
		}
	}
}