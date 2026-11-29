using System;

namespace AvalonDock.Themes.Type1Legacy
{
	/// <summary>
	/// Classic Visual Studio 2010 "Blue" docking theme: textured navy workspace, blue-grey frames and gold active tabs.
	/// </summary>
	/// <remarks>
	/// Named <c>VisualStudio2010-Blue</c> by default (<see cref="DefaultName"/>). Its compiled dictionary lives at
	/// <c>/AvalonDock.Themes.Type1Legacy;component/Themes/VisualStudio2010-Blue/Theme.xaml</c> and its brush keys use the
	/// <c>AvalonDock_ThemeVisualStudio2010Blue_</c> prefix.
	/// </remarks>
	public class VisualStudio2010BlueTheme : Theme
	{
		/// <inheritdoc/>
		protected override string DefaultName => "VisualStudio2010-Blue";

		/// <inheritdoc/>
		public override Uri GetResourceUri()
		{
			return new Uri(
				"/AvalonDock.Themes.Type1Legacy;component/Themes/VisualStudio2010-Blue/Theme.xaml",
				UriKind.Relative);
		}
	}
}