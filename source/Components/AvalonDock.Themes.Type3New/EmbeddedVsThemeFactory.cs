using System;
using System.IO;
using System.Reflection;
using System.Windows;

namespace AvalonDock.Themes.Type3New
{
	/// <summary>
	/// Builds palettes and resource dictionaries for the built-in VS themes from the
	/// <c>.vstheme</c> files embedded in this assembly.
	/// </summary>
	internal static class EmbeddedVsThemeFactory
	{
		/// <summary>
		/// Pack URI of the VS2022 control templates, shared by the VS2022 and VS2026 themes.
		/// </summary>
		internal static readonly Uri VS2022GenericXamlUri =
			new Uri("/AvalonDock.Themes.Type3New;component/Themes/VS2022/Generic.xaml", UriKind.Relative);

		/// <summary>
		/// Parses an embedded <c>.vstheme</c> resource into a color palette.
		/// </summary>
		/// <param name="resourceName">The fully qualified manifest resource name.</param>
		/// <returns>The parsed palette.</returns>
		/// <exception cref="InvalidOperationException">Thrown when the resource does not exist.</exception>
		internal static VsThemeColorPalette LoadPalette(string resourceName)
		{
			using (var stream = OpenResource(resourceName))
			{
				return VsThemeParser.Parse(stream);
			}
		}

		/// <summary>
		/// Builds a theme dictionary from an embedded <c>.vstheme</c> resource.
		/// </summary>
		/// <param name="resourceName">The fully qualified manifest resource name.</param>
		/// <param name="genericXamlUri">The control templates to merge, or <see langword="null"/> for the classic templates.</param>
		/// <returns>The theme resource dictionary.</returns>
		internal static ResourceDictionary Build(string resourceName, Uri genericXamlUri)
		{
			var palette = LoadPalette(resourceName);
			return genericXamlUri != null
				? VsThemeResourceBuilder.Build(palette, genericXamlUri)
				: VsThemeResourceBuilder.Build(palette);
		}

		/// <summary>
		/// Opens an embedded manifest resource stream from this assembly.
		/// </summary>
		/// <param name="name">The fully qualified manifest resource name.</param>
		/// <returns>The open resource stream.</returns>
		/// <exception cref="InvalidOperationException">Thrown when the resource does not exist.</exception>
		internal static Stream OpenResource(string name)
		{
			return Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
				?? throw new InvalidOperationException($"Embedded resource '{name}' was not found.");
		}
	}
}