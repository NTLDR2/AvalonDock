using System;
using System.Windows;

namespace AvalonDock.Themes
{
	/// <summary>
	/// Represents the theme.
	/// </summary>
	public abstract class Theme : DependencyObject, Core.IThemeInfo
	{
		private const string ThemeSuffix = "Theme";

		private string _name;

		/// <summary>
		/// Initializes a new instance of the <see cref="Theme"/> class.
		/// </summary>
		public Theme()
		{
		}

		/// <summary>
		/// Gets or sets the theme name used by <see cref="ThemeManager"/> to register and apply themes.
		/// </summary>
		/// <remarks>
		/// Defaults to <see cref="DefaultName"/>. Setting <see langword="null"/>, an empty string or white space
		/// restores the default. Set a distinct name on each runtime theme instance of the same class
		/// (for example two <c>VsTheme</c> palettes) so <see cref="ThemeManager"/> can tell them apart.
		/// </remarks>
		public virtual string Name
		{
			get => _name ?? DefaultName;
			set => _name = string.IsNullOrWhiteSpace(value) ? null : value;
		}

		/// <inheritdoc/>
		Uri Core.IThemeInfo.ResourceUri => GetResourceUri();

		/// <summary>
		/// Gets the name reported by <see cref="Name"/> when no name was set: the class name with one
		/// trailing "Theme" removed (for example <c>"VS2022Dark"</c> for <c>VS2022DarkTheme</c>).
		/// </summary>
		protected virtual string DefaultName
		{
			get
			{
				var typeName = GetType().Name;
				return typeName.Length > ThemeSuffix.Length && typeName.EndsWith(ThemeSuffix, StringComparison.Ordinal)
					? typeName.Substring(0, typeName.Length - ThemeSuffix.Length)
					: typeName;
			}
		}

		/// <summary>
		/// Gets the get Resource Uri.
		/// </summary>
		/// <returns>The requested value.</returns>
		public abstract Uri GetResourceUri();
	}
}