using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using AvalonDock.FrameWorklessMVVMTestApp.Services;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Second anchorable tool ViewModel showcasing multi-tool <c>AnchorablesSource</c> support:
	/// keeps its <c>Open Documents</c> selection synchronized in lockstep with <see cref="Workspace.ActiveDocument"/>
	/// alongside recently opened/saved disk files.
	/// </summary>
	public class RecentFilesToolViewModel : ToolViewModel
	{
		/// <summary>
		/// Stable serialization <c>ContentId</c> for the Recent &amp; Open Files tool pane.
		/// </summary>
		public const string ToolContentId = "RecentFilesTool";

		private const int MaxRecentFiles = 20;

		private readonly Workspace _workspace;
		private readonly ObservableCollection<string> _recentFiles = new ObservableCollection<string>();
		private readonly ReadOnlyObservableCollection<string> _readOnlyRecentFiles;
		private readonly RelayCommand<FileViewModel> _activateDocumentCommand;
		private readonly RelayCommand<string> _openRecentFileCommand;
		private readonly RelayCommand _clearRecentFilesCommand;
		private FileViewModel _selectedOpenDocument;

		/// <summary>
		/// Initializes a new instance of the <see cref="RecentFilesToolViewModel"/> class.
		/// </summary>
		/// <param name="workspace">The owning workspace ViewModel.</param>
		public RecentFilesToolViewModel(Workspace workspace)
			: base("Recent & Open Files")
		{
			_workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
			ContentId = ToolContentId;
			IconSource = PackIconHelper.TryLoadFrozenIcon("Images/document.png");

			_readOnlyRecentFiles = new ReadOnlyObservableCollection<string>(_recentFiles);
			_selectedOpenDocument = _workspace.ActiveDocument;
			_activateDocumentCommand = new RelayCommand<FileViewModel>(
				ActivateDocument,
				doc => (doc ?? _selectedOpenDocument) != null);
			_openRecentFileCommand = new RelayCommand<string>(
				OpenRecentFile,
				path => !string.IsNullOrWhiteSpace(path) && File.Exists(path));
			_clearRecentFilesCommand = new RelayCommand(ClearRecentFiles, () => _recentFiles.Count > 0);

			_workspace.ActiveDocumentChanged += OnWorkspaceActiveDocumentChanged;
		}

		/// <summary>
		/// Gets the live read-only observable collection of open documents in the workspace.
		/// </summary>
		public ReadOnlyObservableCollection<FileViewModel> OpenFiles => _workspace.Files;

		/// <summary>
		/// Gets or sets the currently selected item in the <c>Open Documents</c> list, automatically tracking <see cref="Workspace.ActiveDocument"/>.
		/// </summary>
		public FileViewModel SelectedOpenDocument
		{
			get => _selectedOpenDocument;
			set
			{
				if (SetProperty(ref _selectedOpenDocument, value))
				{
					_activateDocumentCommand.RaiseCanExecuteChanged();
				}
			}
		}

		/// <summary>
		/// Gets the most-recently-used file paths opened or saved during the current session.
		/// </summary>
		public ReadOnlyObservableCollection<string> RecentFiles => _readOnlyRecentFiles;

		/// <summary>
		/// Gets the command that activates a selected <see cref="FileViewModel"/> in the docking manager.
		/// </summary>
		public ICommand ActivateDocumentCommand => _activateDocumentCommand;

		/// <summary>
		/// Gets the command that opens (or activates) a recent file path from disk.
		/// </summary>
		public ICommand OpenRecentFileCommand => _openRecentFileCommand;

		/// <summary>
		/// Gets the command that clears the <see cref="RecentFiles"/> history list.
		/// </summary>
		public ICommand ClearRecentFilesCommand => _clearRecentFilesCommand;

		/// <summary>
		/// Synchronizes <see cref="SelectedOpenDocument"/> with <see cref="Workspace.ActiveDocument"/>.
		/// </summary>
		public void SyncSelectionToActiveDocument()
		{
			SelectedOpenDocument = _workspace.ActiveDocument;
		}

		/// <summary>
		/// Unsubscribes this tool ViewModel from workspace events.
		/// </summary>
		public void Detach()
		{
			_workspace.ActiveDocumentChanged -= OnWorkspaceActiveDocumentChanged;
		}

		/// <summary>
		/// Records a full file path at the top of the <see cref="RecentFiles"/> MRU list.
		/// </summary>
		/// <param name="filePath">The file path to record.</param>
		public void RecordFile(string filePath)
		{
			if (string.IsNullOrWhiteSpace(filePath))
			{
				return;
			}

			var fullPath = Path.GetFullPath(filePath);
			for (int i = _recentFiles.Count - 1; i >= 0; i--)
			{
				if (string.Equals(_recentFiles[i], fullPath, StringComparison.OrdinalIgnoreCase))
				{
					_recentFiles.RemoveAt(i);
				}
			}

			_recentFiles.Insert(0, fullPath);
			while (_recentFiles.Count > MaxRecentFiles)
			{
				_recentFiles.RemoveAt(_recentFiles.Count - 1);
			}

			_clearRecentFilesCommand.RaiseCanExecuteChanged();
			_openRecentFileCommand.RaiseCanExecuteChanged();
		}

		private void OnWorkspaceActiveDocumentChanged(object sender, EventArgs e)
		{
			SelectedOpenDocument = _workspace.ActiveDocument;
		}

		private void ActivateDocument(FileViewModel document)
		{
			var target = document ?? _selectedOpenDocument;
			if (target != null)
			{
				_workspace.ActivateDocument(target);
			}
		}

		private void OpenRecentFile(string filePath)
		{
			if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
			{
				var document = _workspace.Open(filePath);
				_workspace.ActivateDocument(document);
			}
		}

		private void ClearRecentFiles()
		{
			_recentFiles.Clear();
			_clearRecentFilesCommand.RaiseCanExecuteChanged();
			_openRecentFileCommand.RaiseCanExecuteChanged();
		}
	}
}