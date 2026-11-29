using System;
using System.Linq;
using AvalonDock.Controls;
using AvalonDock.Layout;

namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Pure-WPF synchronizer keeping <see cref="DockingManager"/> document tabs,
	/// <see cref="RecentFilesToolViewModel.SelectedOpenDocument"/>, and <see cref="Workspace.ActiveDocument"/>
	/// in three-way lockstep across docked panes, split document groups, and floating windows.
	/// </summary>
	public sealed class DocumentActivationSynchronizer : IDisposable
	{
		private readonly DockingManager _dockingManager;
		private readonly Workspace _workspace;
		private bool _isDisposed;

		/// <summary>
		/// Initializes a new instance of the <see cref="DocumentActivationSynchronizer"/> class.
		/// </summary>
		/// <param name="dockingManager">The target <see cref="DockingManager"/>.</param>
		/// <param name="workspace">The owning <see cref="Workspace"/> ViewModel.</param>
		public DocumentActivationSynchronizer(DockingManager dockingManager, Workspace workspace)
		{
			_dockingManager = dockingManager ?? throw new ArgumentNullException(nameof(dockingManager));
			_workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));

			_workspace.DocumentActivationRequested += OnDocumentActivationRequested;
			_dockingManager.ActiveContentChanged += OnDockingManagerActiveContentChanged;
		}

		/// <inheritdoc/>
		public void Dispose()
		{
			if (_isDisposed)
			{
				return;
			}

			_isDisposed = true;
			_workspace.DocumentActivationRequested -= OnDocumentActivationRequested;
			_dockingManager.ActiveContentChanged -= OnDockingManagerActiveContentChanged;
			GC.SuppressFinalize(this);
		}

		private void OnDocumentActivationRequested(object sender, FileViewModel document)
		{
			if (_isDisposed || document == null)
			{
				return;
			}

			var layoutDocument = _dockingManager.Layout?
				.Descendents()
				.OfType<LayoutDocument>()
				.FirstOrDefault(d => ReferenceEquals(d.Content, document));

			if (layoutDocument != null)
			{
				layoutDocument.IsSelected = true;
				layoutDocument.IsActive = true;
			}

			if (!ReferenceEquals(_dockingManager.ActiveContent, document))
			{
				_dockingManager.ActiveContent = document;
			}

			if (layoutDocument != null)
			{
				var floatingWindow = _dockingManager.FloatingWindows
					.OfType<LayoutDocumentFloatingWindowControl>()
					.FirstOrDefault(fw => fw.Model != null && fw.Model.Descendents().Any(e => ReferenceEquals(e, layoutDocument)));
				if (floatingWindow != null && floatingWindow.IsVisible && floatingWindow.ShowActivated)
				{
					_ = floatingWindow.Activate();
				}
			}
		}

		private void OnDockingManagerActiveContentChanged(object sender, EventArgs e)
		{
			if (_isDisposed)
			{
				return;
			}

			if (_dockingManager.ActiveContent is FileViewModel activeDocument)
			{
				if (!ReferenceEquals(_workspace.ActiveDocument, activeDocument))
				{
					_workspace.ActiveDocument = activeDocument;
				}

				_workspace.RecentFiles.SyncSelectionToActiveDocument();
			}
		}
	}
}