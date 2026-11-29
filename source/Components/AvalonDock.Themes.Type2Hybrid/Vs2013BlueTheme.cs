using System.Windows;

namespace AvalonDock.Themes.Type2Hybrid
{
	/// <summary>
	/// VS2013 Blue theme, built at runtime from the embedded GZIP-compressed .vstheme palette.
	/// </summary>
	public class Vs2013BlueTheme : DictionaryTheme
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="Vs2013BlueTheme"/> class.
		/// The resource dictionary is built on first use.
		/// </summary>
		public Vs2013BlueTheme()
		{
		}

		/// <inheritdoc/>
		protected override ResourceDictionary CreateResourceDictionary()
		{
			return VsThemePaletteFactory.BuildDictionary(VsThemeResources.Blue);
		}
	}
}