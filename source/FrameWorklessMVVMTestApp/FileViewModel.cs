using System;
using System.IO;
using System.Windows.Input;
using AvalonDock.FrameWorklessMVVMTestApp.Services;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Document ViewModel representing an open disk-backed or unsaved in-memory text document.
	/// </summary>
	public class FileViewModel : PaneViewModel
	{
		private readonly Workspace _workspace;
		private readonly string _untitledName;
		private string _filePath;
		private string _textContent = string.Empty;
		private bool _isDirty;
		private bool _isActiveDocument;
		private RelayCommand _saveCommand;
		private RelayCommand _saveAsCommand;
		private RelayCommand _activateCommand;

		/// <summary>
		/// Initializes a new instance of the <see cref="FileViewModel"/> class loaded from an existing file on disk.
		/// </summary>
		/// <param name="workspace">The owning workspace ViewModel.</param>
		/// <param name="filePath">The path of the file to load.</param>
		public FileViewModel(Workspace workspace, string filePath)
		{
			_workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
			if (string.IsNullOrWhiteSpace(filePath))
			{
				throw new ArgumentException("File path cannot be null or whitespace.", nameof(filePath));
			}

			var fullPath = Path.GetFullPath(filePath);
			_filePath = fullPath;
			_untitledName = Path.GetFileName(fullPath);
			_textContent = File.Exists(fullPath) ? File.ReadAllText(fullPath) : string.Empty;
			_isDirty = false;
			ContentId = fullPath;
			IconSource = PackIconHelper.TryLoadFrozenIcon("Images/document.png");
			UpdateTitle();
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="FileViewModel"/> class for an untitled or seeded in-memory document.
		/// </summary>
		/// <param name="workspace">The owning workspace ViewModel.</param>
		/// <param name="untitledNumber">Sequential untitled document number.</param>
		/// <param name="initialText">Optional initial buffer text (does not mark the document dirty).</param>
		/// <param name="customUntitledName">Optional custom display name such as <c>"Welcome.md"</c>.</param>
		public FileViewModel(
			Workspace workspace,
			int untitledNumber = 1,
			string initialText = "",
			string customUntitledName = null)
		{
			_workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));

			var safeNumber = untitledNumber > 0 ? untitledNumber : 1;
			_untitledName = string.IsNullOrWhiteSpace(customUntitledName)
				? $"Noname {safeNumber}"
				: customUntitledName;
			_textContent = initialText ?? string.Empty;
			_isDirty = false;
			ContentId = string.IsNullOrWhiteSpace(customUntitledName)
				? $"untitled://{safeNumber}"
				: $"untitled://{customUntitledName.Replace(' ', '_')}";
			UpdateTitle();
		}

		/// <summary>
		/// Gets the backing full file path on disk, or <see langword="null"/> when the document has not yet been saved.
		/// </summary>
		public string FilePath
		{
			get => _filePath;
			private set => SetProperty(ref _filePath, value);
		}

		/// <summary>
		/// Gets the base file name without a dirty indicator asterisk (for example, <c>"notes.txt"</c> or <c>"Noname 1"</c>).
		/// </summary>
		public string BaseFileName =>
			!string.IsNullOrEmpty(FilePath) ? Path.GetFileName(FilePath) : _untitledName;

		/// <summary>
		/// Gets the display file name with a trailing asterisk (<c>*</c>) when <see cref="IsDirty"/> is <see langword="true"/>.
		/// </summary>
		public string FileName =>
			BaseFileName + (IsDirty ? "*" : string.Empty);

		/// <summary>
		/// Gets the tooltip text for the document tab (full disk path when saved, or <see cref="BaseFileName"/> when unsaved).
		/// </summary>
		public string ToolTipText =>
			!string.IsNullOrEmpty(FilePath) ? FilePath : BaseFileName;

		/// <summary>
		/// Gets or sets the editable text content of the document.
		/// </summary>
		public string TextContent
		{
			get => _textContent;
			set
			{
				if (SetProperty(ref _textContent, value ?? string.Empty))
				{
					IsDirty = true;
				}
			}
		}

		/// <summary>
		/// Gets or sets a value indicating whether the document has unsaved edits.
		/// </summary>
		public bool IsDirty
		{
			get => _isDirty;
			set
			{
				if (SetProperty(ref _isDirty, value))
				{
					RaisePropertyChanged(nameof(FileName));
					UpdateTitle();
					_saveCommand?.RaiseCanExecuteChanged();
				}
			}
		}

		/// <summary>
		/// Gets a value indicating whether this document is currently the single active document in <see cref="Workspace"/>.
		/// </summary>
		public bool IsActiveDocument
		{
			get => _isActiveDocument;
			internal set => SetProperty(ref _isActiveDocument, value);
		}

		/// <summary>
		/// Gets the command that saves the document (enabled whenever modified or not yet saved to disk).
		/// </summary>
		public ICommand SaveCommand =>
			_saveCommand ?? (_saveCommand = new RelayCommand(p => OnSave(p), p => CanSave(p)));

		/// <summary>
		/// Gets the command that saves the document to a newly chosen file path (always enabled).
		/// </summary>
		public ICommand SaveAsCommand =>
			_saveAsCommand ?? (_saveAsCommand = new RelayCommand(p => OnSaveAs(p), p => CanSaveAs(p)));

		/// <summary>
		/// Gets the command that activates and focuses this document across all synchronized workspace views.
		/// </summary>
		public ICommand ActivateCommand =>
			_activateCommand ?? (_activateCommand = new RelayCommand(OnActivate));

		/// <summary>
		/// Updates path, <c>ContentId</c>, icon, dirty flag, and tab title after <see cref="Workspace.Save"/> writes <see cref="TextContent"/> to disk,
		/// without re-reading disk bytes over in-memory content.
		/// </summary>
		/// <param name="savedFullPath">The full file path written to disk.</param>
		public void ApplySavedPath(string savedFullPath)
		{
			if (string.IsNullOrWhiteSpace(savedFullPath))
			{
				throw new ArgumentException("Saved path cannot be null or whitespace.", nameof(savedFullPath));
			}

			var normalizedPath = Path.GetFullPath(savedFullPath);
			_ = SetProperty(ref _filePath, normalizedPath, nameof(FilePath));
			ContentId = normalizedPath;

			if (IconSource == null)
			{
				IconSource = PackIconHelper.TryLoadFrozenIcon("Images/document.png");
				RaisePropertyChanged(nameof(IconSource));
			}

			_ = SetProperty(ref _isDirty, false, nameof(IsDirty));
			RaisePropertyChanged(nameof(BaseFileName));
			RaisePropertyChanged(nameof(FileName));
			RaisePropertyChanged(nameof(ToolTipText));
			UpdateTitle();
			_saveCommand?.RaiseCanExecuteChanged();
			_saveAsCommand?.RaiseCanExecuteChanged();
		}

		private void UpdateTitle()
		{
			Title = FileName;
		}

		private bool CanSave(object parameter) => IsDirty || string.IsNullOrEmpty(FilePath);

		private void OnSave(object parameter) => _ = _workspace.Save(this, false);

		private bool CanSaveAs(object parameter) => true;

		private void OnSaveAs(object parameter) => _ = _workspace.Save(this, true);

		private void OnActivate() => _workspace.ActivateDocument(this);
	}
}