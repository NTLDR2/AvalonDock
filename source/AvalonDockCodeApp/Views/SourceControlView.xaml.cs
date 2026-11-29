using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AvalonDockCodeApp.ViewModels;

namespace AvalonDockCodeApp.Views
{
	/// <summary>
	/// Git source-control view paired with <see cref="SourceControlViewModel"/>.
	/// </summary>
	public partial class SourceControlView : UserControl
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="SourceControlView"/> class.
		/// </summary>
		public SourceControlView()
		{
			InitializeComponent();
		}

		private void OnChangeItemClick(object sender, MouseButtonEventArgs e)
		{
			if (sender is FrameworkElement { DataContext: ChangeItem item } &&
				DataContext is SourceControlViewModel vm)
			{
				vm.OpenFile(item);
			}
		}
	}
}