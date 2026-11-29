using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AvalonDockCodeApp.ViewModels;

namespace AvalonDockCodeApp.Views
{
	/// <summary>
	/// Interactive terminal view paired with <see cref="TerminalViewModel"/>.
	/// </summary>
	public partial class TerminalView : UserControl
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="TerminalView"/> class.
		/// </summary>
		public TerminalView()
		{
			InitializeComponent();
			DataContextChanged += OnDataContextChanged;
		}

		/// <inheritdoc/>
		protected override void OnPreviewKeyDown(KeyEventArgs e)
		{
			if (e.Key == Key.Enter && DataContext is TerminalViewModel vm)
			{
				vm.SendCommand();
				e.Handled = true;
			}

			base.OnPreviewKeyDown(e);
		}

		private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
		{
			if (e.OldValue is TerminalViewModel oldVm)
			{
				oldVm.PropertyChanged -= OnTerminalPropertyChanged;
			}

			if (e.NewValue is TerminalViewModel newVm)
			{
				newVm.PropertyChanged += OnTerminalPropertyChanged;
			}
		}

		private void OnTerminalPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(TerminalViewModel.Output))
			{
				OutputScroller.ScrollToEnd();
			}
		}
	}
}