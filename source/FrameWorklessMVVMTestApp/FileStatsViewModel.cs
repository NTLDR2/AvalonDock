using System;
using System.ComponentModel;
using System.IO;
using AvalonDock.FrameWorklessMVVMTestApp.Services;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Tool ViewModel displaying live file and text buffer statistics for the currently active document.
	/// </summary>
	public class FileStatsViewModel : ToolViewModel
	{
		/// <summary>
		/// Stable serialization <c>ContentId</c> for the File Stats tool pane.
		/// </summary>
		public const string ToolContentId = "FileStatsTool";

		private readonly Workspace _workspace;
		private FileViewModel _observedDocument;
		private DateTime _lastModified;
		private long _fileSize;
		private string _fileName = string.Empty;
		private string _filePath = string.Empty;
		private int _lineCount;
		private int _characterCount;
		private string _statusText = "No active document";

		/// <summary>
		/// Initializes a new instance of the <see cref="FileStatsViewModel"/> class.
		/// </summary>
		/// <param name="workspace">The owning workspace ViewModel whose <see cref="Workspace.ActiveDocument"/> is observed.</param>
		public FileStatsViewModel(Workspace workspace)
			: base("File Stats")
		{
			_workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
			ContentId = ToolContentId;
			IconSource = PackIconHelper.TryLoadFrozenIcon("Images/property-blue.png");

			_workspace.ActiveDocumentChanged += OnActiveDocumentChanged;
			AttachToActiveDocument();
		}

		/// <summary>
		/// Gets or sets the size of the active disk file in bytes (<c>0</c> when unsaved).
		/// </summary>
		public long FileSize
		{
			get => _fileSize;
			protected set => SetProperty(ref _fileSize, value);
		}

		/// <summary>
		/// Gets or sets the last-write timestamp of the active disk file.
		/// </summary>
		public DateTime LastModified
		{
			get => _lastModified;
			protected set => SetProperty(ref _lastModified, value);
		}

		/// <summary>
		/// Gets or sets the base file name of the active document.
		/// </summary>
		public string FileName
		{
			get => _fileName;
			protected set => SetProperty(ref _fileName, value);
		}

		/// <summary>
		/// Gets or sets the parent directory path of the active document.
		/// </summary>
		public string FilePath
		{
			get => _filePath;
			protected set => SetProperty(ref _filePath, value);
		}

		/// <summary>
		/// Gets or sets the live line count of the active document's in-memory text buffer.
		/// </summary>
		public int LineCount
		{
			get => _lineCount;
			protected set => SetProperty(ref _lineCount, value);
		}

		/// <summary>
		/// Gets or sets the live character count of the active document's in-memory text buffer.
		/// </summary>
		public int CharacterCount
		{
			get => _characterCount;
			protected set => SetProperty(ref _characterCount, value);
		}

		/// <summary>
		/// Gets or sets a human-readable summary of the active document's persistence state.
		/// </summary>
		public string StatusText
		{
			get => _statusText;
			protected set => SetProperty(ref _statusText, value);
		}

		/// <summary>
		/// Unsubscribes this tool ViewModel from workspace and active-document events.
		/// </summary>
		public void Detach()
		{
			_workspace.ActiveDocumentChanged -= OnActiveDocumentChanged;
			if (_observedDocument != null)
			{
				_observedDocument.PropertyChanged -= OnObservedDocumentPropertyChanged;
				_observedDocument = null;
			}
		}

		private static int ComputeLineCount(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return 0;
			}

			int lines = 1;
			for (int i = 0; i < text.Length; i++)
			{
				if (text[i] == '\n')
				{
					lines++;
				}
			}

			return lines;
		}

		private void OnActiveDocumentChanged(object sender, EventArgs e)
		{
			AttachToActiveDocument();
		}

		private void AttachToActiveDocument()
		{
			var nextDocument = _workspace.ActiveDocument;
			if (!ReferenceEquals(_observedDocument, nextDocument))
			{
				if (_observedDocument != null)
				{
					_observedDocument.PropertyChanged -= OnObservedDocumentPropertyChanged;
				}

				_observedDocument = nextDocument;
				if (_observedDocument != null)
				{
					_observedDocument.PropertyChanged += OnObservedDocumentPropertyChanged;
				}
			}

			RefreshStats();
		}

		private void OnObservedDocumentPropertyChanged(object sender, PropertyChangedEventArgs e)
		{
			if (string.IsNullOrEmpty(e.PropertyName) ||
				e.PropertyName == nameof(FileViewModel.FilePath) ||
				e.PropertyName == nameof(FileViewModel.IsDirty) ||
				e.PropertyName == nameof(FileViewModel.TextContent) ||
				e.PropertyName == nameof(FileViewModel.Title))
			{
				RefreshStats();
			}
		}

		private void RefreshStats()
		{
			var activeDoc = _observedDocument;
			if (activeDoc == null)
			{
				FileSize = 0;
				LastModified = DateTime.MinValue;
				FileName = string.Empty;
				FilePath = string.Empty;
				LineCount = 0;
				CharacterCount = 0;
				StatusText = "No active document";
				return;
			}

			var text = activeDoc.TextContent ?? string.Empty;
			CharacterCount = text.Length;
			LineCount = ComputeLineCount(text);

			if (!string.IsNullOrEmpty(activeDoc.FilePath) && File.Exists(activeDoc.FilePath))
			{
				var fi = new FileInfo(activeDoc.FilePath);
				FileSize = fi.Length;
				LastModified = fi.LastWriteTime;
				FileName = fi.Name;
				FilePath = fi.Directory?.FullName ?? string.Empty;
				StatusText = activeDoc.IsDirty ? "Modified (unsaved changes)" : "Saved on disk";
			}
			else
			{
				FileSize = 0;
				LastModified = DateTime.MinValue;
				FileName = activeDoc.BaseFileName;
				FilePath = "(Unsaved in-memory buffer)";
				StatusText = activeDoc.IsDirty ? "Modified (unsaved buffer)" : "Unsaved buffer";
			}
		}
	}
}