using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Minimal framework-neutral base class implementing <see cref="INotifyPropertyChanged"/> using pure .NET BCL types.
	/// </summary>
	public abstract class ViewModelBase : INotifyPropertyChanged
	{
		/// <inheritdoc/>
		public event PropertyChangedEventHandler PropertyChanged;

		/// <summary>
		/// Raises the <see cref="PropertyChanged"/> event for the specified property name.
		/// </summary>
		/// <param name="propertyName">The name of the property that changed (populated automatically via <see cref="CallerMemberNameAttribute"/>).</param>
		protected virtual void RaisePropertyChanged([CallerMemberName] string propertyName = null)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}

		/// <summary>
		/// Assigns <paramref name="field"/> to <paramref name="value"/> and raises <see cref="PropertyChanged"/> when the value changes.
		/// </summary>
		/// <typeparam name="T">The property value type.</typeparam>
		/// <param name="field">Reference to the backing field.</param>
		/// <param name="value">The new value to assign.</param>
		/// <param name="propertyName">The property name (populated automatically via <see cref="CallerMemberNameAttribute"/>).</param>
		/// <returns><see langword="true"/> if the backing field changed; otherwise, <see langword="false"/>.</returns>
		protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
		{
			if (EqualityComparer<T>.Default.Equals(field, value))
			{
				return false;
			}

			field = value;
			RaisePropertyChanged(propertyName);
			return true;
		}
	}
}