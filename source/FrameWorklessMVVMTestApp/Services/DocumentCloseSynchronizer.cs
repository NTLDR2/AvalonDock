using System;
using AvalonDock.Controls;

namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Routes every AvalonDock document close gesture (tab <c>X</c>, middle-click, <c>Close</c>, <c>Close All</c>,
	/// <c>Close All But This</c>, floating window <c>Alt+F4</c>/<c>X</c>, and <c>LayoutDocument.Close()</c>) through
	/// <see cref="Workspace.ConfirmCanClose"/> and <see cref="Workspace.RemoveClosedDocument"/> without overriding
	/// <see cref="LayoutItem.CloseCommand"/>.
	/// </summary>
	public sealed class DocumentCloseSynchronizer : IDisposable
	{
		private readonly DockingManager _dockingManager;
		private readonly Workspace _workspace;
		private bool _isDisposed;

		/// <summary>
		/// Initializes a new instance of the <see cref="DocumentCloseSynchronizer"/> class.
		/// </summary>
		/// <param name="dockingManager">The host <see cref="DockingManager"/> raising close events.</param>
		/// <param name="workspace">The owning <see cref="Workspace"/> ViewModel.</param>
		public DocumentCloseSynchronizer(DockingManager dockingManager, Workspace workspace)
		{
			_dockingManager = dockingManager ?? throw new ArgumentNullException(nameof(dockingManager));
			_workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));

			_dockingManager.DocumentClosing += OnDocumentClosing;
			_dockingManager.DocumentClosed += OnDocumentClosed;
		}

		/// <inheritdoc/>
		public void Dispose()
		{
			if (_isDisposed)
			{
				return;
			}

			_isDisposed = true;
			_dockingManager.DocumentClosing -= OnDocumentClosing;
			_dockingManager.DocumentClosed -= OnDocumentClosed;
			GC.SuppressFinalize(this);
		}

		private void OnDocumentClosing(object sender, DocumentClosingEventArgs e)
		{
			if (!(e.Document?.Content is FileViewModel fileViewModel))
			{
				return;
			}

			if (!_workspace.ConfirmCanClose(fileViewModel))
			{
				e.Cancel = true;
			}
		}

		private void OnDocumentClosed(object sender, DocumentClosedEventArgs e)
		{
			if (e.Document?.Content is FileViewModel fileViewModel)
			{
				_ = _workspace.RemoveClosedDocument(fileViewModel);
			}
		}
	}
}