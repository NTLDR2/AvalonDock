using System;
using System.Globalization;
using System.Windows.Data;

namespace AvalonDock.FrameWorklessMVVMTestApp.Converters
{
	/// <summary>
	/// Filters <c>DockingManager.ActiveContent</c> bindings so only <see cref="FileViewModel"/> instances update <c>ActiveDocument</c>.
	/// </summary>
	public class ActiveDocumentConverter : IValueConverter
	{
		/// <inheritdoc/>
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			if (value == null || value is FileViewModel)
			{
				return value;
			}

			return Binding.DoNothing;
		}

		/// <inheritdoc/>
		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			if (value is FileViewModel)
			{
				return value;
			}

			return Binding.DoNothing;
		}
	}
}