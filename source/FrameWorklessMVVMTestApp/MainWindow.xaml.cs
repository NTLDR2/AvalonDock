using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AvalonDock.FrameWorklessMVVMTestApp.Services;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Interaction logic for <c>MainWindow.xaml</c>.
	/// </summary>
	public partial class MainWindow : Window
	{
		private readonly DocumentCloseSynchronizer _documentCloseSynchronizer;
		private readonly DocumentActivationSynchronizer _documentActivationSynchronizer;
		private readonly AnchorableVisibilitySynchronizer _anchorableVisibilitySynchronizer;
		private readonly WpfLayoutPersistenceService _layoutPersistenceService;
		private readonly bool _persistAutoLayout;

		/// <summary>
		/// Initializes a new instance of the <see cref="MainWindow"/> class with a default <see cref="FrameWorklessMVVMTestApp.Workspace"/>.
		/// </summary>
		public MainWindow()
			: this(new Workspace())
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="MainWindow"/> class bound to the specified <paramref name="workspace"/>.
		/// </summary>
		/// <param name="workspace">The root workspace ViewModel assigned to <see cref="FrameworkElement.DataContext"/> before <see cref="InitializeComponent"/>.</param>
		/// <param name="layoutStorageDirectory">Optional directory override for layout XML files (used by isolated STA tests).</param>
		/// <param name="persistAutoLayout">Whether to auto-restore on load and auto-save on close (<see langword="true"/> by default).</param>
		public MainWindow(
			Workspace workspace,
			string layoutStorageDirectory = null,
			bool persistAutoLayout = true)
		{
			DataContext = workspace ?? throw new ArgumentNullException(nameof(workspace));
			_persistAutoLayout = persistAutoLayout;

			InitializeComponent();

			_documentCloseSynchronizer = new DocumentCloseSynchronizer(dockManager, workspace);
			_documentActivationSynchronizer = new DocumentActivationSynchronizer(dockManager, workspace);
			_anchorableVisibilitySynchronizer = new AnchorableVisibilitySynchronizer(dockManager);
			_layoutPersistenceService = new WpfLayoutPersistenceService(dockManager, workspace, layoutStorageDirectory);
			workspace.LayoutPersistenceService = _layoutPersistenceService;

			Loaded += MainWindow_Loaded;
			Closing += MainWindow_Closing;
		}

		/// <summary>
		/// Gets the bound <see cref="FrameWorklessMVVMTestApp.Workspace"/> ViewModel.
		/// </summary>
		public Workspace Workspace => DataContext as Workspace;

		/// <summary>
		/// Gets the underlying <see cref="DockingManager"/> control hosted by this window.
		/// </summary>
		public DockingManager DockingManager => dockManager;

		/// <inheritdoc/>
		protected override void OnClosed(EventArgs e)
		{
			_documentCloseSynchronizer.Dispose();
			_documentActivationSynchronizer.Dispose();
			_anchorableVisibilitySynchronizer.Dispose();
			_layoutPersistenceService.Dispose();
			base.OnClosed(e);
		}

		private void MainWindow_Loaded(object sender, RoutedEventArgs e)
		{
			_layoutPersistenceService.InitializeOnLoaded(_persistAutoLayout);
			Workspace?.NotifyLayoutCommandsChanged();
		}

		private void MainWindow_Closing(object sender, CancelEventArgs e)
		{
			if (Workspace != null && !Workspace.ConfirmCloseAllDocuments())
			{
				e.Cancel = true;
				return;
			}

			if (_persistAutoLayout)
			{
				_layoutPersistenceService.SaveAutoLayout();
			}
		}

		private void OnOpenDocumentItemDoubleClick(object sender, MouseButtonEventArgs e)
		{
			if (sender is ListBoxItem listBoxItem && listBoxItem.DataContext is FileViewModel document)
			{
				Workspace?.ActivateDocument(document);
				e.Handled = true;
			}
		}

		private void OnOpenFilesListBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (sender is ListBox listBox && listBox.SelectedItem != null)
			{
				listBox.ScrollIntoView(listBox.SelectedItem);
			}
		}

		private void OnExitClick(object sender, RoutedEventArgs e) => Close();
	}
}