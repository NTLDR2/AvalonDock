using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Loads frozen WPF <see cref="ImageSource"/> icons using valid three-comma assembly pack URIs while remaining safe in headless unit tests.
	/// </summary>
	public static class PackIconHelper
	{
		/// <summary>
		/// Attempts to load and freeze an embedded resource image from <c>FrameWorklessMVVMTestApp</c>.
		/// </summary>
		/// <param name="relativeResourcePath">Project-relative resource path, such as <c>"Images/document.png"</c>.</param>
		/// <returns>A frozen <see cref="ImageSource"/>, or <see langword="null"/> when the <c>pack://</c> URI scheme is not registered.</returns>
		public static ImageSource TryLoadFrozenIcon(string relativeResourcePath)
		{
			if (string.IsNullOrWhiteSpace(relativeResourcePath) || !UriParser.IsKnownScheme("pack"))
			{
				return null;
			}

			try
			{
				var normalizedPath = relativeResourcePath.Replace('\\', '/').TrimStart('/');
				var resourceUri = new Uri($"pack://application:,,,/FrameWorklessMVVMTestApp;component/{normalizedPath}", UriKind.Absolute);

				var bitmap = new BitmapImage();
				bitmap.BeginInit();
				bitmap.UriSource = resourceUri;
				bitmap.CacheOption = BitmapCacheOption.OnLoad;
				bitmap.EndInit();
				bitmap.Freeze();
				return bitmap;
			}
			catch (Exception ex) when (
				ex is UriFormatException ||
				ex is IOException ||
				ex is NotSupportedException ||
				ex is InvalidOperationException)
			{
				return null;
			}
		}
	}
}