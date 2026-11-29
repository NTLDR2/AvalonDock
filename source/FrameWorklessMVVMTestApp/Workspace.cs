using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Windows.Input;
using AvalonDock.FrameWorklessMVVMTestApp.Services;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Root application workspace ViewModel coordinating open documents, multiple tool panes, layout commands, and themes without static global state.
	/// </summary>
	public class Workspace : ViewModelBase
	{
		private const string WelcomeDocumentText =
			"# Welcome to FrameWorklessMVVMTestApp (AvalonDock v5)\n\n" +
			"CAUTION: Going FrameWorkless (without Caliburn.Micro, CommunityToolkit.Mvvm, or AvalonDock.Mvvm)\n" +
			"is ONLY for bold software engineers who deliberately choose to own all MVVM/docking plumbing\n" +
			"directly on pure .NET Framework 4.8 BCL (INotifyPropertyChanged + ICommand) and WPF.\n\n" +
			"Six core AvalonDock v5 concepts demonstrated here:\n\n" +
			"1. DocumentsSource & AnchorablesSource bound to observable ViewModel collections.\n" +
			"2. LayoutItemTemplateSelector (PanesTemplateSelector) resolving views per ViewModel type.\n" +
			"3. LayoutItemContainerStyleSelector (PanesStyleSelector) bridging ViewModel metadata to LayoutItems.\n" +
			"4. Three-way sync across AvalonDock tabs, active-blue Open Documents (double-click), & dynamic Window menu.\n" +
			"5. ILayoutUpdateStrategy (LayoutInitializer) routing multiple tools into named panes.\n" +
			"6. XmlLayoutSerializer (Save / Load / Reset Layout) + live 18-theme switching (defaulting to VS 2010).\n\n" +
			"Try opening several tabs (Ctrl+N), cycling tabs or picking from the Window menu (watch Open Documents\n" +
			"track in active blue, or double-click an Open Documents item to switch), or pressing F1 (Help -> About)!";

		private readonly IFileDialogService _fileDialogService;
		private readonly IDocumentClosePromptService _closePromptService;
		private readonly IAboutDialogService _aboutDialogService;
		private readonly ObservableCollection<FileViewModel> _files = new ObservableCollection<FileViewModel>();
		private readonly ObservableCollection<ToolViewModel> _tools = new ObservableCollection<ToolViewModel>();
		private ILayoutPersistenceService _layoutPersistenceService;
		private ReadOnlyObservableCollection<FileViewModel> _readOnlyFiles;
		private ReadOnlyObservableCollection<ToolViewModel> _readOnlyTools;
		private FileViewModel _activeDocument;
		private FileStatsViewModel _fileStats;
		private RecentFilesToolViewModel _recentFiles;
		private RelayCommand _openCommand;
		private RelayCommand _newCommand;
		private RelayCommand<FileViewModel> _activateDocumentCommand;
		private RelayCommand _closeActiveDocumentCommand;
		private RelayCommand _saveLayoutCommand;
		private RelayCommand _loadLayoutCommand;
		private RelayCommand _resetLayoutCommand;
		private RelayCommand _dumpLayoutCommand;
		private RelayCommand _showAboutCommand;
		private ThemeOption _selectedTheme;
		private int _nextUntitledNumber = 1;

		/// <summary>
		/// Initializes a new instance of the <see cref="Workspace"/> class.
		/// </summary>
		/// <param name="fileDialogService">Optional file dialog service (defaults to <see cref="WpfFileDialogService"/>).</param>
		/// <param name="closePromptService">Optional dirty-close confirmation service (defaults to <see cref="WpfDocumentClosePromptService"/>).</param>
		/// <param name="layoutPersistenceService">Optional layout persistence service wired by the host window.</param>
		/// <param name="aboutDialogService">Optional About dialog service (defaults to <see cref="WpfAboutDialogService"/>).</param>
		public Workspace(
			IFileDialogService fileDialogService = null,
			IDocumentClosePromptService closePromptService = null,
			ILayoutPersistenceService layoutPersistenceService = null,
			IAboutDialogService aboutDialogService = null)
		{
			_fileDialogService = fileDialogService ?? new WpfFileDialogService();
			_closePromptService = closePromptService ?? new WpfDocumentClosePromptService();
			_layoutPersistenceService = layoutPersistenceService;
			_aboutDialogService = aboutDialogService ?? new WpfAboutDialogService();
			_files.CollectionChanged += OnFilesCollectionChanged;

			Themes = ThemeOption.CreateBuiltInCatalog();
			SelectedTheme = Themes.FirstOrDefault(t => t.Id == ThemeOption.DefaultThemeId) ?? Themes.First();
		}

		/// <summary>
		/// Raised whenever <see cref="ActiveDocument"/> changes.
		/// </summary>
		public event EventHandler ActiveDocumentChanged;

		/// <summary>
		/// Raised when a caller explicitly requests focusing a document in the docking host
		/// (even when <see cref="ActiveDocument"/> already points to that document while a tool pane holds focus).
		/// </summary>
		public event EventHandler<FileViewModel> DocumentActivationRequested;

		/// <summary>
		/// Gets or sets the layout persistence service supplied by the host view.
		/// </summary>
		public ILayoutPersistenceService LayoutPersistenceService
		{
			get => _layoutPersistenceService;
			set
			{
				if (SetProperty(ref _layoutPersistenceService, value))
				{
					NotifyLayoutCommandsChanged();
				}
			}
		}

		/// <summary>
		/// Gets the read-only observable collection of open document ViewModels.
		/// </summary>
		public ReadOnlyObservableCollection<FileViewModel> Files =>
			_readOnlyFiles ?? (_readOnlyFiles = new ReadOnlyObservableCollection<FileViewModel>(_files));

		/// <summary>
		/// Gets a value indicating whether at least one document is currently open in <see cref="Files"/>.
		/// </summary>
		public bool HasOpenDocuments => _files.Count > 0;

		/// <summary>
		/// Gets the read-only observable collection of registered tool window ViewModels.
		/// </summary>
		public ReadOnlyObservableCollection<ToolViewModel> Tools
		{
			get
			{
				if (_readOnlyTools == null)
				{
					_tools.Add(FileStats);
					_tools.Add(RecentFiles);
					_readOnlyTools = new ReadOnlyObservableCollection<ToolViewModel>(_tools);
				}

				return _readOnlyTools;
			}
		}

		/// <summary>
		/// Gets the File Stats tool ViewModel.
		/// </summary>
		public FileStatsViewModel FileStats =>
			_fileStats ?? (_fileStats = new FileStatsViewModel(this));

		/// <summary>
		/// Gets the Recent &amp; Open Files tool ViewModel.
		/// </summary>
		public RecentFilesToolViewModel RecentFiles =>
			_recentFiles ?? (_recentFiles = new RecentFilesToolViewModel(this));

		/// <summary>
		/// Gets the command that opens an existing file from disk.
		/// </summary>
		public ICommand OpenCommand =>
			_openCommand ?? (_openCommand = new RelayCommand(p => OnOpen(p), p => CanOpen(p)));

		/// <summary>
		/// Gets the command that creates a new untitled document.
		/// </summary>
		public ICommand NewCommand =>
			_newCommand ?? (_newCommand = new RelayCommand(p => OnNew(p), p => CanNew(p)));

		/// <summary>
		/// Gets the command that activates a specified <see cref="FileViewModel"/> across the docking manager,
		/// the <c>Open Documents</c> list, and the <c>Window</c> menu.
		/// </summary>
		public ICommand ActivateDocumentCommand =>
			_activateDocumentCommand ?? (_activateDocumentCommand = new RelayCommand<FileViewModel>(
				ActivateDocument,
				doc => doc != null && _files.Contains(doc)));

		/// <summary>
		/// Gets the command that closes <see cref="ActiveDocument"/> (prompting if modified).
		/// </summary>
		public ICommand CloseActiveDocumentCommand =>
			_closeActiveDocumentCommand ?? (_closeActiveDocumentCommand = new RelayCommand(OnCloseActiveDocument, CanCloseActiveDocument));

		/// <summary>
		/// Gets the command that saves the current docking layout to the user layout file.
		/// </summary>
		public ICommand SaveLayoutCommand =>
			_saveLayoutCommand ?? (_saveLayoutCommand = new RelayCommand(OnSaveLayout, CanSaveLayout));

		/// <summary>
		/// Gets the command that restores the user-saved docking layout from disk.
		/// </summary>
		public ICommand LoadLayoutCommand =>
			_loadLayoutCommand ?? (_loadLayoutCommand = new RelayCommand(OnLoadLayout, CanLoadLayout));

		/// <summary>
		/// Gets the command that resets the docking layout back to its initial startup arrangement.
		/// </summary>
		public ICommand ResetLayoutCommand =>
			_resetLayoutCommand ?? (_resetLayoutCommand = new RelayCommand(OnResetLayout, CanResetLayout));

		/// <summary>
		/// Gets the command that writes a diagnostic dump of the current layout tree to <c>Trace</c>.
		/// </summary>
		public ICommand DumpLayoutCommand =>
			_dumpLayoutCommand ?? (_dumpLayoutCommand = new RelayCommand(OnDumpLayout, CanDumpLayout));

		/// <summary>
		/// Gets the command that opens the modal <c>What's This App About...</c> dialog.
		/// </summary>
		public ICommand ShowAboutCommand =>
			_showAboutCommand ?? (_showAboutCommand = new RelayCommand(OnShowAbout));

		/// <summary>
		/// Gets or sets the currently active document ViewModel.
		/// </summary>
		public FileViewModel ActiveDocument
		{
			get => _activeDocument;
			set
			{
				var normalized = value != null && _files.Contains(value) ? value : null;
				if (SetProperty(ref _activeDocument, normalized))
				{
					SyncActiveDocumentFlags();
					_closeActiveDocumentCommand?.RaiseCanExecuteChanged();
					_activateDocumentCommand?.RaiseCanExecuteChanged();
					ActiveDocumentChanged?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					SyncActiveDocumentFlags();
				}
			}
		}

		/// <summary>
		/// Gets the catalog of all 18 built-in AvalonDock v5.1.0 themes across <c>Type1Legacy</c>, <c>Type2Hybrid</c>, and <c>Type3New</c>.
		/// </summary>
		public IReadOnlyList<ThemeOption> Themes { get; }

		/// <summary>
		/// Gets or sets the currently selected AvalonDock theme descriptor (defaults to <c>VS 2010</c>).
		/// </summary>
		public ThemeOption SelectedTheme
		{
			get => _selectedTheme;
			set => SetProperty(ref _selectedTheme, value);
		}

		/// <summary>
		/// Refreshes <c>CanExecute</c> states for all layout persistence commands.
		/// </summary>
		public void NotifyLayoutCommandsChanged()
		{
			_saveLayoutCommand?.RaiseCanExecuteChanged();
			_loadLayoutCommand?.RaiseCanExecuteChanged();
			_resetLayoutCommand?.RaiseCanExecuteChanged();
			_dumpLayoutCommand?.RaiseCanExecuteChanged();
		}

		/// <summary>
		/// Seeds a clean welcome document when the workspace currently has no open documents.
		/// </summary>
		public void SeedWelcomeDocumentIfEmpty()
		{
			if (_files.Count > 0)
			{
				return;
			}

			var welcomeDoc = new FileViewModel(
				this,
				untitledNumber: 0,
				initialText: WelcomeDocumentText,
				customUntitledName: "Welcome.md");
			_files.Add(welcomeDoc);
			ActiveDocument = welcomeDoc;
		}

		/// <summary>
		/// Creates a new untitled document, adds it to <see cref="Files"/>, and makes it active.
		/// </summary>
		/// <returns>The newly created <see cref="FileViewModel"/>.</returns>
		public FileViewModel CreateNewDocument()
		{
			var document = new FileViewModel(this, _nextUntitledNumber++);
			_files.Add(document);
			ActivateDocument(document);
			return document;
		}

		/// <summary>
		/// Activates the specified open document across the docking manager, <c>Open Documents</c> list, and <c>Window</c> menu,
		/// restoring document focus even when a tool pane previously held focus.
		/// </summary>
		/// <param name="document">The open <see cref="FileViewModel"/> to activate.</param>
		public void ActivateDocument(FileViewModel document)
		{
			if (document == null || !_files.Contains(document))
			{
				return;
			}

			ActiveDocument = document;
			_recentFiles?.SyncSelectionToActiveDocument();
			DocumentActivationRequested?.Invoke(this, document);
		}

		/// <summary>
		/// Confirms whether <paramref name="fileToClose"/> can close, prompting via <see cref="IDocumentClosePromptService"/>
		/// (and saving if requested) when <see cref="FileViewModel.IsDirty"/> is <see langword="true"/>.
		/// </summary>
		/// <param name="fileToClose">The document ViewModel being closed.</param>
		/// <returns><see langword="true"/> if closing should proceed; <see langword="false"/> if cancelled.</returns>
		public bool ConfirmCanClose(FileViewModel fileToClose)
		{
			if (fileToClose == null)
			{
				throw new ArgumentNullException(nameof(fileToClose));
			}

			if (!fileToClose.IsDirty)
			{
				return true;
			}

			var promptResult = _closePromptService.PromptSaveBeforeClose(fileToClose.BaseFileName);
			if (promptResult == ClosePromptResult.Cancel)
			{
				return false;
			}

			if (promptResult == ClosePromptResult.Save && !Save(fileToClose))
			{
				return false;
			}

			return true;
		}

		/// <summary>
		/// Removes an already-approved document from <see cref="Files"/> and updates <see cref="ActiveDocument"/> if needed.
		/// </summary>
		/// <param name="closedFile">The document ViewModel that has closed.</param>
		/// <returns><see langword="true"/> if the document was present and removed; otherwise, <see langword="false"/>.</returns>
		public bool RemoveClosedDocument(FileViewModel closedFile)
		{
			if (closedFile == null)
			{
				throw new ArgumentNullException(nameof(closedFile));
			}

			var wasActive = ReferenceEquals(ActiveDocument, closedFile);
			var removed = _files.Remove(closedFile);
			if (removed && wasActive)
			{
				ActiveDocument = _files.LastOrDefault();
			}

			return removed;
		}

		/// <summary>
		/// Confirms whether every modified document in <see cref="Files"/> may close before application shutdown,
		/// leaving open documents in <see cref="Files"/> so exit layout serialization can record their positions.
		/// </summary>
		/// <returns><see langword="true"/> if shutdown may proceed; <see langword="false"/> if the user cancelled any prompt.</returns>
		public bool ConfirmCloseAllDocuments()
		{
			var dirtyDocuments = _files.Where(f => f.IsDirty).ToList();
			foreach (var dirtyDocument in dirtyDocuments)
			{
				if (!ConfirmCanClose(dirtyDocument))
				{
					return false;
				}
			}

			return true;
		}

		/// <summary>
		/// Prompts to save unsaved changes via <see cref="IDocumentClosePromptService"/> if needed and removes the document from <see cref="Files"/>.
		/// </summary>
		/// <param name="fileToClose">The document ViewModel to close.</param>
		/// <returns><see langword="true"/> if the document was closed; <see langword="false"/> if the user cancelled.</returns>
		public bool Close(FileViewModel fileToClose)
		{
			if (fileToClose == null)
			{
				throw new ArgumentNullException(nameof(fileToClose));
			}

			return ConfirmCanClose(fileToClose) && RemoveClosedDocument(fileToClose);
		}

		/// <summary>
		/// Saves the specified document to disk using <see cref="IFileDialogService"/> when a target path is required.
		/// </summary>
		/// <param name="fileToSave">The document ViewModel to save.</param>
		/// <param name="saveAsFlag">Whether to force prompting for a new target file path.</param>
		/// <returns><see langword="true"/> if the file was written to disk; <see langword="false"/> if cancelled.</returns>
		public bool Save(FileViewModel fileToSave, bool saveAsFlag = false)
		{
			if (fileToSave == null)
			{
				throw new ArgumentNullException(nameof(fileToSave));
			}

			var targetPath = fileToSave.FilePath;
			if (string.IsNullOrEmpty(targetPath) || saveAsFlag)
			{
				var defaultName = !string.IsNullOrEmpty(fileToSave.FilePath)
					? Path.GetFileName(fileToSave.FilePath)
					: $"{fileToSave.BaseFileName}.txt";
				var initialDir = !string.IsNullOrEmpty(fileToSave.FilePath)
					? Path.GetDirectoryName(fileToSave.FilePath)
					: null;

				var selectedPath = _fileDialogService.ShowSaveFileDialog(defaultName, initialDir);
				if (string.IsNullOrWhiteSpace(selectedPath))
				{
					return false;
				}

				targetPath = selectedPath;
			}

			var normalizedPath = Path.GetFullPath(targetPath);
			var parentDir = Path.GetDirectoryName(normalizedPath);
			if (!string.IsNullOrEmpty(parentDir))
			{
				Directory.CreateDirectory(parentDir);
			}

			// Write in-memory TextContent to disk BEFORE updating FilePath metadata so Save As
			// overwriting an existing file never clobbers the user's new edits.
			File.WriteAllText(normalizedPath, fileToSave.TextContent ?? string.Empty);
			fileToSave.ApplySavedPath(normalizedPath);
			RecentFiles.RecordFile(normalizedPath);
			return true;
		}

		/// <summary>
		/// Returns an already-open document matching <paramref name="filepath"/> (case-insensitive) or opens it from disk.
		/// </summary>
		/// <param name="filepath">The file path to open.</param>
		/// <returns>The opened or existing <see cref="FileViewModel"/>.</returns>
		public FileViewModel Open(string filepath)
		{
			if (string.IsNullOrWhiteSpace(filepath))
			{
				throw new ArgumentException("File path cannot be null or whitespace.", nameof(filepath));
			}

			var fullPath = Path.GetFullPath(filepath);
			var existing = _files.FirstOrDefault(fm =>
				!string.IsNullOrEmpty(fm.FilePath) &&
				string.Equals(fm.FilePath, fullPath, StringComparison.OrdinalIgnoreCase));
			if (existing != null)
			{
				RecentFiles.RecordFile(fullPath);
				return existing;
			}

			var fileViewModel = new FileViewModel(this, fullPath);
			_files.Add(fileViewModel);
			RecentFiles.RecordFile(fullPath);
			return fileViewModel;
		}

		private bool CanOpen(object parameter) => true;

		private void OnOpen(object parameter)
		{
			var selectedPath = _fileDialogService.ShowOpenFileDialog();
			if (!string.IsNullOrWhiteSpace(selectedPath))
			{
				var fileViewModel = Open(selectedPath);
				ActivateDocument(fileViewModel);
			}
		}

		private void OnFilesCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
		{
			if (e.OldItems != null)
			{
				foreach (var item in e.OldItems)
				{
					if (item is FileViewModel removedFile)
					{
						removedFile.IsActiveDocument = false;
					}
				}
			}

			if (_activeDocument != null && !_files.Contains(_activeDocument))
			{
				ActiveDocument = _files.LastOrDefault();
			}
			else
			{
				SyncActiveDocumentFlags();
			}

			RaisePropertyChanged(nameof(HasOpenDocuments));
			_activateDocumentCommand?.RaiseCanExecuteChanged();
		}

		private void SyncActiveDocumentFlags()
		{
			for (int i = 0; i < _files.Count; i++)
			{
				var file = _files[i];
				file.IsActiveDocument = ReferenceEquals(file, _activeDocument);
			}
		}

		private bool CanNew(object parameter) => true;

		private void OnNew(object parameter) => _ = CreateNewDocument();

		private bool CanCloseActiveDocument() => ActiveDocument != null;

		private void OnCloseActiveDocument()
		{
			if (ActiveDocument != null)
			{
				_ = Close(ActiveDocument);
			}
		}

		private bool CanSaveLayout() => LayoutPersistenceService != null;

		private void OnSaveLayout()
		{
			LayoutPersistenceService?.SaveLayout();
			NotifyLayoutCommandsChanged();
		}

		private bool CanLoadLayout() => LayoutPersistenceService?.CanLoadLayout == true;

		private void OnLoadLayout()
		{
			LayoutPersistenceService?.LoadLayout();
			NotifyLayoutCommandsChanged();
		}

		private bool CanResetLayout() => LayoutPersistenceService?.CanResetLayout == true;

		private void OnResetLayout()
		{
			LayoutPersistenceService?.ResetLayout();
			NotifyLayoutCommandsChanged();
		}

		private bool CanDumpLayout() => LayoutPersistenceService != null;

		private void OnDumpLayout() => LayoutPersistenceService?.DumpLayoutToTrace();

		private void OnShowAbout() => _aboutDialogService?.ShowAboutDialog();
	}
}