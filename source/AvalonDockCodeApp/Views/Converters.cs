using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace AvalonDockCodeApp.Views
{
	/// <summary>
	/// Converts <c>IsDirectory</c> boolean values to Segoe MDL2 Assets glyph characters.
	/// </summary>
	public sealed class FileIconConverter : IValueConverter
	{
		/// <inheritdoc/>
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			return value is true ? "\uE8B7" : "\uE8A5";
		}

		/// <inheritdoc/>
		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
			=> throw new NotSupportedException();
	}

	/// <summary>
	/// Converts <c>IsDirectory</c> boolean values to frozen icon brushes.
	/// </summary>
	public sealed class FileColorConverter : IValueConverter
	{
		private static readonly SolidColorBrush FolderBrush = CreateFrozenBrush(0xDC, 0xB6, 0x7A);
		private static readonly SolidColorBrush FileBrush = CreateFrozenBrush(0xCC, 0xCC, 0xCC);

		/// <inheritdoc/>
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			return value is true ? FolderBrush : FileBrush;
		}

		/// <inheritdoc/>
		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
			=> throw new NotSupportedException();

		private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
		{
			var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
			brush.Freeze();
			return brush;
		}
	}

	/// <summary>
	/// Returns <see cref="Visibility.Collapsed"/> when a bound value is <see langword="null"/>, and <see cref="Visibility.Visible"/> otherwise.
	/// </summary>
	public sealed class NullToCollapsedConverter : IValueConverter
	{
		/// <inheritdoc/>
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			return value == null ? Visibility.Collapsed : Visibility.Visible;
		}

		/// <inheritdoc/>
		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
			=> throw new NotSupportedException();
	}
}