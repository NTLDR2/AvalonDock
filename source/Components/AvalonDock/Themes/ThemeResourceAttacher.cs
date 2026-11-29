using System.Windows;

namespace AvalonDock.Themes
{
	/// <summary>
	/// Attaches the resources of the active <see cref="Theme"/> to a theme host (<see cref="DockingManager"/>,
	/// floating windows, detached windows, the navigator window and overlay windows).
	/// </summary>
	/// <remarks>
	/// Each host remembers the exact <see cref="ResourceDictionary"/> instance it merged. On a theme change that
	/// instance is removed by reference before the new one is added. This replaces the old approach of locating the
	/// previous dictionary from the previous <see cref="Theme"/> object, which leaked dictionaries whenever a caller
	/// did not pass the old theme along, and could remove an application's own dictionary that happened to share
	/// the theme's <see cref="ResourceDictionary.Source"/>.
	/// </remarks>
	internal static class ThemeResourceAttacher
	{
		/// <summary>
		/// Replaces the theme dictionary previously merged into <paramref name="hostResources"/> with the
		/// dictionary of <paramref name="newTheme"/>.
		/// </summary>
		/// <param name="hostResources">The resources of the theme host.</param>
		/// <param name="attached">
		/// The dictionary this host merged earlier, or <see langword="null"/>. Updated to the newly merged
		/// dictionary, or <see langword="null"/> when <paramref name="newTheme"/> is <see langword="null"/>.
		/// </param>
		/// <param name="newTheme">The theme to apply, or <see langword="null"/> to remove theme resources.</param>
		internal static void Apply(ResourceDictionary hostResources, ref ResourceDictionary attached, Theme newTheme)
		{
			if (attached != null)
			{
				hostResources.MergedDictionaries.Remove(attached);
				attached = null;
			}

			if (newTheme == null)
			{
				return;
			}

			attached = newTheme is DictionaryTheme dictionaryTheme
				? dictionaryTheme.ThemeResourceDictionary
				: new ResourceDictionary { Source = newTheme.GetResourceUri() };
			hostResources.MergedDictionaries.Add(attached);
		}
	}
}