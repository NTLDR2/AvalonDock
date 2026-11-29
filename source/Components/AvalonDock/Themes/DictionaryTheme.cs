using System;
using System.Windows;

namespace AvalonDock.Themes
{
	/// <summary>
	/// Base class for themes that supply their resources as a <see cref="ResourceDictionary"/> instance
	/// instead of a pack URI.
	/// </summary>
	/// <remarks>
	/// Derived classes either pass a ready dictionary to <see cref="DictionaryTheme(ResourceDictionary)"/>
	/// or call the parameterless constructor and override <see cref="CreateResourceDictionary"/>, which is
	/// invoked once, on the first read of <see cref="ThemeResourceDictionary"/>. The lazy form keeps theme
	/// construction cheap, so theme pickers can instantiate every theme without building every dictionary.
	/// </remarks>
	public abstract class DictionaryTheme : Theme
	{
		private ResourceDictionary _themeResourceDictionary;

		/// <summary>
		/// Initializes a new instance of the <see cref="DictionaryTheme"/> class whose dictionary is built
		/// on first use by <see cref="CreateResourceDictionary"/>.
		/// </summary>
		protected DictionaryTheme()
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="DictionaryTheme"/> class with a ready dictionary.
		/// </summary>
		/// <param name="themeResourceDictionary">The theme resource dictionary.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="themeResourceDictionary"/> is <see langword="null"/>.</exception>
		protected DictionaryTheme(ResourceDictionary themeResourceDictionary)
		{
			_themeResourceDictionary = themeResourceDictionary ?? throw new ArgumentNullException(nameof(themeResourceDictionary));
		}

		/// <summary>
		/// Gets the theme resource dictionary. The dictionary is created on first access and the same
		/// instance is returned afterwards.
		/// </summary>
		/// <exception cref="InvalidOperationException">
		/// Thrown when no dictionary was passed to the constructor and <see cref="CreateResourceDictionary"/>
		/// is not overridden or returns <see langword="null"/>.
		/// </exception>
		public ResourceDictionary ThemeResourceDictionary
		{
			get
			{
				if (_themeResourceDictionary == null)
				{
					_themeResourceDictionary = CreateResourceDictionary()
						?? throw new InvalidOperationException($"{GetType().FullName}.CreateResourceDictionary() returned null.");
				}

				return _themeResourceDictionary;
			}
		}

		/// <inheritdoc/>
		public override Uri GetResourceUri()
		{
			return null;
		}

		/// <summary>
		/// Creates the theme resource dictionary. Called once, on the first read of
		/// <see cref="ThemeResourceDictionary"/>, when no dictionary was passed to the constructor.
		/// </summary>
		/// <returns>The theme resource dictionary. Must not be <see langword="null"/>.</returns>
		/// <exception cref="InvalidOperationException">Thrown by the base implementation, which has nothing to create.</exception>
		protected virtual ResourceDictionary CreateResourceDictionary()
		{
			throw new InvalidOperationException(
				$"{GetType().FullName} must pass a ResourceDictionary to the DictionaryTheme constructor or override CreateResourceDictionary().");
		}
	}
}