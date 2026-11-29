using System;
using System.Collections.Generic;
using System.Linq;
using AvalonDock.Core;
using AvalonDock.Themes;

namespace AvalonDock
{
	/// <summary>
	/// Represents the theme Manager.
	/// </summary>
	public class ThemeManager : IThemeManager
	{
		private readonly List<Theme> _themes = new List<Theme>();
		private DockingManager _dockingManager;
		private string _currentThemeName;

		/// <summary>
		/// Initializes a new instance of the <see cref="ThemeManager"/> class.
		/// </summary>
		/// <param name="themes">The themes. Duplicates are skipped by the rules of <see cref="RegisterTheme"/>.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="themes"/> contains <see langword="null"/>.</exception>
		/// <exception cref="ArgumentException">Thrown when a theme in <paramref name="themes"/> has a blank <see cref="Theme.Name"/>.</exception>
		public ThemeManager(IEnumerable<Theme> themes = null)
		{
			if (themes != null)
			{
				foreach (var theme in themes)
					RegisterTheme(theme);
			}
		}

		/// <summary>
		/// Gets the current Theme Name.
		/// </summary>
		public string CurrentThemeName => _currentThemeName;

#pragma warning disable CS3003 // Type not CLS-compliant

		/// <summary>
		/// Gets the available Themes.
		/// </summary>
		public IReadOnlyList<IThemeInfo> AvailableThemes => _themes.Cast<IThemeInfo>().ToList().AsReadOnly();
#pragma warning restore CS3003

		/// <summary>
		/// Occurs when theme Changed.
		/// </summary>
		public event EventHandler ThemeChanged;

		/// <summary>
		/// Executes the attach operation.
		/// </summary>
		/// <param name="dockingManager">The docking Manager.</param>
		public void Attach(DockingManager dockingManager)
		{
			_dockingManager = dockingManager ?? throw new ArgumentNullException(nameof(dockingManager));
		}

		/// <summary>
		/// Registers a theme so it can be applied by name.
		/// </summary>
		/// <remarks>
		/// Themes are identified by <see cref="Theme.Name"/>, compared case-insensitively. If a theme with the same
		/// name is already registered, the call is ignored and the first registration wins. Give runtime themes of
		/// the same class (for example two <c>VsTheme</c> palettes) distinct names to register both.
		/// </remarks>
		/// <param name="theme">The theme.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="theme"/> is <see langword="null"/>.</exception>
		/// <exception cref="ArgumentException">Thrown when <paramref name="theme"/> has a blank <see cref="Theme.Name"/>.</exception>
		public void RegisterTheme(Theme theme)
		{
			if (theme == null) throw new ArgumentNullException(nameof(theme));

			var name = theme.Name;
			if (string.IsNullOrWhiteSpace(name))
				throw new ArgumentException($"Theme '{theme.GetType().FullName}' has no name.", nameof(theme));

			if (!_themes.Any(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)))
				_themes.Add(theme);
		}

		/// <summary>
		/// Executes the apply Theme operation.
		/// </summary>
		/// <param name="themeName">The theme Name.</param>
		/// <returns>true if the operation succeeds; otherwise, false.</returns>
		public bool ApplyTheme(string themeName)
		{
			if (string.IsNullOrWhiteSpace(themeName)) return false;

			var theme = _themes.FirstOrDefault(t =>
				string.Equals(t.Name, themeName, StringComparison.OrdinalIgnoreCase));
			if (theme == null) return false;

			if (_dockingManager != null)
				_dockingManager.Theme = theme;

			_currentThemeName = theme.Name;
			ThemeChanged?.Invoke(this, EventArgs.Empty);
			return true;
		}
	}
}