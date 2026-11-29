using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AvalonDockCodeApp.ViewModels;

namespace AvalonDockCodeApp.Views
{
	/// <summary>
	/// Folder tree explorer view paired with <see cref="FolderExplorerViewModel"/>.
	/// </summary>
	public partial class FolderExplorerView : UserControl
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="FolderExplorerView"/> class.
		/// </summary>
		public FolderExplorerView()
		{
			InitializeComponent();
		}

		private void OnTreeViewItemExpanded(object sender, RoutedEventArgs e)
		{
			if (e.OriginalSource is TreeViewItem { DataContext: FileTreeItem item })
			{
				item.LoadChildren();
			}
		}

		private void OnTreeViewItemDoubleClick(object sender, MouseButtonEventArgs e)
		{
			if (e.Handled)
			{
				return;
			}

			if (sender is TreeView tree &&
				tree.SelectedItem is FileTreeItem { IsDirectory: false } item &&
				DataContext is FolderExplorerViewModel vm)
			{
				vm.OpenFile(item);
				e.Handled = true;
			}
		}
	}
}