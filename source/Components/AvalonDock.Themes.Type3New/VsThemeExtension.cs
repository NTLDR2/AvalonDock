using System;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;

namespace AvalonDock.Themes.Type3New
{
	/// <summary>
	/// Markup extension to create a <see cref="VsTheme"/> from XAML, for example
	/// <c>Theme="{avalonDock:VsTheme Path=Themes/custom.vstheme}"</c>.
	/// </summary>
	/// <remarks>
	/// <see cref="Path"/> may point to a <c>.vstheme</c> file, a GZIP-compressed <c>.vstheme.gz</c> file, or a
	/// Visual Studio 2026 <c>.json</c> override file. In the XAML designer the extension returns
	/// <see langword="null"/> instead of reading the file, so the designer keeps working.
	/// </remarks>
	[MarkupExtensionReturnType(typeof(VsTheme))]
	public class VsThemeExtension : MarkupExtension
	{
		/// <summary>
		/// Gets or sets the theme path, absolute or relative to the application directory
		/// (the entry assembly's folder, or <see cref="AppDomain.BaseDirectory"/> when there is no entry assembly).
		/// </summary>
		public string Path { get; set; }

		/// <summary>
		/// Gets or sets the theme name assigned to <see cref="Theme.Name"/>. Leave unset to keep the default name.
		/// Set a distinct name for each runtime theme registered with the same <see cref="ThemeManager"/>.
		/// </summary>
		public string Name { get; set; }

		/// <summary>
		/// Gets or sets the built-in palette that the file's colors are layered on. Defaults to
		/// <see cref="VsThemeBasePalette.None"/>. A VS2022 base also selects the VS2022 control templates.
		/// </summary>
		public VsThemeBasePalette BasePalette { get; set; }

		/// <inheritdoc />
		/// <exception cref="InvalidOperationException">Thrown when <see cref="Path"/> is not set.</exception>
		public override object ProvideValue(IServiceProvider serviceProvider)
		{
			if (IsInDesignMode(serviceProvider))
			{
				return null;
			}

			if (string.IsNullOrWhiteSpace(Path))
			{
				throw new InvalidOperationException("VsThemeExtension.Path must be set to a .vstheme, .vstheme.gz or .json theme file.");
			}

			var theme = CreateTheme(ResolvePath(Path), BasePalette);
			if (!string.IsNullOrWhiteSpace(Name))
			{
				theme.Name = Name;
			}

			return theme;
		}

		/// <summary>
		/// Resolves a theme path against the application directory.
		/// </summary>
		/// <param name="path">An absolute path, or a path relative to the application directory.</param>
		/// <returns>The absolute path.</returns>
		internal static string ResolvePath(string path)
		{
			if (System.IO.Path.IsPathRooted(path))
			{
				return path;
			}

			var entryAssembly = Assembly.GetEntryAssembly();
			var baseDirectory = entryAssembly != null && !string.IsNullOrEmpty(entryAssembly.Location)
				? System.IO.Path.GetDirectoryName(entryAssembly.Location)
				: AppDomain.CurrentDomain.BaseDirectory;

			return System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDirectory, path));
		}

		/// <summary>
		/// Creates a theme from a theme file, optionally layered on a built-in palette.
		/// </summary>
		/// <param name="fullPath">The absolute path of a <c>.vstheme</c>, <c>.vstheme.gz</c> or <c>.json</c> file.</param>
		/// <param name="basePalette">The built-in base palette.</param>
		/// <returns>The theme.</returns>
		internal static VsTheme CreateTheme(string fullPath, VsThemeBasePalette basePalette)
		{
			var palette = LoadBasePalette(basePalette);
			var genericXamlUri = UsesVs2022Templates(basePalette) ? EmbeddedVsThemeFactory.VS2022GenericXamlUri : null;

			if (fullPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
			{
				return VsTheme.FromJson(fullPath, palette, genericXamlUri);
			}

			return palette == null
				? new VsTheme(fullPath)
				: VsTheme.FromPalette(VsThemeParser.ParseFile(fullPath), palette, genericXamlUri);
		}

		private static bool IsInDesignMode(IServiceProvider serviceProvider)
		{
			var target = (serviceProvider?.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget)?.TargetObject as DependencyObject;
			return DesignerProperties.GetIsInDesignMode(target ?? new DependencyObject());
		}

		private static bool UsesVs2022Templates(VsThemeBasePalette basePalette)
		{
			return basePalette == VsThemeBasePalette.VS2022Dark
				|| basePalette == VsThemeBasePalette.VS2022Light
				|| basePalette == VsThemeBasePalette.VS2022Blue;
		}

		private static VsThemeColorPalette LoadBasePalette(VsThemeBasePalette basePalette)
		{
			switch (basePalette)
			{
				case VsThemeBasePalette.None:
					return null;
				case VsThemeBasePalette.VS2022Dark:
				case VsThemeBasePalette.VS2022Light:
				case VsThemeBasePalette.VS2022Blue:
				case VsThemeBasePalette.VS2015Dark:
				case VsThemeBasePalette.VS2015Light:
				case VsThemeBasePalette.VS2015Blue:
					return EmbeddedVsThemeFactory.LoadPalette(
						"AvalonDock.Themes.Type3New.Resources." + basePalette.ToString().ToLowerInvariant() + ".vstheme");
				default:
					throw new InvalidEnumArgumentException(nameof(basePalette), (int)basePalette, typeof(VsThemeBasePalette));
			}
		}
	}
}