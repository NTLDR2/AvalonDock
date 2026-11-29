using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AvalonDockCodeApp.ViewModels;

namespace AvalonDockCodeApp.Views
{
	/// <summary>
	/// Workspace search view paired with <see cref="SearchViewModel"/>.
	/// </summary>
	public partial class SearchView : UserControl
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="SearchView"/> class.
		/// </summary>
		public SearchView()
		{
			InitializeComponent();
		}

		private void OnMatchClick(object sender, MouseButtonEventArgs e)
		{
			if (sender is FrameworkElement { DataContext: SearchMatch match } &&
				DataContext is SearchViewModel vm)
			{
				vm.OpenMatch(match);
			}
		}
	}
}