using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AvalonDock.Core;
using AvalonDock.Layout;
using AvalonDock.Serializer.Xml;

namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Persists, restores, and resets <see cref="DockingManager"/> XML layouts via <see cref="XmlLayoutSerializer"/>,
	/// reconnecting registered <see cref="ToolViewModel"/> panes and open/disk-backed <see cref="FileViewModel"/> documents.
	/// </summary>
	public sealed class WpfLayoutPersistenceService : ILayoutPersistenceService, IDisposable
	{
		/// <summary>
		/// File name used for automatic startup/exit session layout persistence.
		/// </summary>
		public const string AutoLayoutFileName = "AutoLayout.xml";

		/// <summary>
		/// File name used for explicit user <c>Layout -&gt; Save / Load</c> commands.
		/// </summary>
		public const string UserLayoutFileName = "SavedLayout.xml";

		private readonly DockingManager _dockingManager;
		private readonly Workspace _workspace;
		private MemoryStream _defaultLayoutSnapshot;
		private bool _isInitialized;
		private bool _isDisposed;

		/// <summary>
		/// Initializes a new instance of the <see cref="WpfLayoutPersistenceService"/> class.
		/// </summary>
		/// <param name="dockingManager">The target <see cref="DockingManager"/>.</param>
		/// <param name="workspace">The bound <see cref="Workspace"/> ViewModel.</param>
		/// <param name="storageDirectory">
		/// Optional directory path for layout XML files; defaults to
		/// <c>%LOCALAPPDATA%\AvalonDock\FrameWorklessMVVMTestApp</c> when <see langword="null"/>.
		/// </param>
		public WpfLayoutPersistenceService(
			DockingManager dockingManager,
			Workspace workspace,
			string storageDirectory = null)
		{
			_dockingManager = dockingManager ?? throw new ArgumentNullException(nameof(dockingManager));
			_workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));

			StorageDirectory = string.IsNullOrWhiteSpace(storageDirectory)
				? GetDefaultStorageDirectory()
				: Path.GetFullPath(storageDirectory);
		}

		/// <summary>
		/// Gets the directory where <see cref="AutoLayoutFilePath"/> and <see cref="UserLayoutFilePath"/> are stored.
		/// </summary>
		public string StorageDirectory { get; }

		/// <summary>
		/// Gets the full file path of the automatic startup/exit layout file.
		/// </summary>
		public string AutoLayoutFilePath => Path.Combine(StorageDirectory, AutoLayoutFileName);

		/// <summary>
		/// Gets the full file path of the explicit user-saved layout file.
		/// </summary>
		public string UserLayoutFilePath => Path.Combine(StorageDirectory, UserLayoutFileName);

		/// <inheritdoc/>
		public bool CanLoadLayout => File.Exists(UserLayoutFilePath);

		/// <inheritdoc/>
		public bool CanResetLayout => _defaultLayoutSnapshot != null && _defaultLayoutSnapshot.Length > 0;

		/// <summary>
		/// Returns the default per-user storage directory (<c>%LOCALAPPDATA%\AvalonDock\FrameWorklessMVVMTestApp</c>).
		/// </summary>
		/// <returns>The default storage directory path.</returns>
		public static string GetDefaultStorageDirectory()
		{
			var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			if (string.IsNullOrWhiteSpace(localAppData))
			{
				localAppData = Path.GetTempPath();
			}

			return Path.Combine(localAppData, "AvalonDock", "FrameWorklessMVVMTestApp");
		}

		/// <summary>
		/// Captures the pristine initial layout snapshot into memory, optionally restores <see cref="AutoLayoutFilePath"/>,
		/// and seeds the welcome document when no documents are open.
		/// </summary>
		/// <param name="restoreAutoLayout">Whether to auto-restore <see cref="AutoLayoutFilePath"/> if present on disk.</param>
		public void InitializeOnLoaded(bool restoreAutoLayout = true)
		{
			if (_isInitialized || _isDisposed)
			{
				return;
			}

			_isInitialized = true;

			_defaultLayoutSnapshot?.Dispose();
			_defaultLayoutSnapshot = new MemoryStream();
			new XmlLayoutSerializer(_dockingManager).Serialize(_defaultLayoutSnapshot);

			if (restoreAutoLayout && File.Exists(AutoLayoutFilePath))
			{
				TryDeserializeFile(AutoLayoutFilePath, deleteCorruptFile: true);
			}

			_workspace.SeedWelcomeDocumentIfEmpty();
		}

		/// <summary>
		/// Saves the automatic session layout to <see cref="AutoLayoutFilePath"/> during window close
		/// (prior to floating and detached window teardown).
		/// </summary>
		public void SaveAutoLayout()
		{
			SaveToFileSafe(AutoLayoutFilePath);
		}

		/// <inheritdoc/>
		public void SaveLayout()
		{
			SaveToFileSafe(UserLayoutFilePath);
		}

		/// <inheritdoc/>
		public void LoadLayout()
		{
			if (!File.Exists(UserLayoutFilePath))
			{
				return;
			}

			TryDeserializeFile(UserLayoutFilePath, deleteCorruptFile: false);
		}

		/// <inheritdoc/>
		public void ResetLayout()
		{
			if (!CanResetLayout || _isDisposed)
			{
				return;
			}

			_defaultLayoutSnapshot.Position = 0;
			DeserializeFromStream(_defaultLayoutSnapshot);
		}

		/// <inheritdoc/>
		public void DumpLayoutToTrace()
		{
#if TRACE
			_dockingManager.Layout?.ConsoleDump(0);
#endif
		}

		/// <inheritdoc/>
		public void Dispose()
		{
			if (_isDisposed)
			{
				return;
			}

			_isDisposed = true;
			_defaultLayoutSnapshot?.Dispose();
			_defaultLayoutSnapshot = null;
			GC.SuppressFinalize(this);
		}

		private void SaveToFileSafe(string filePath)
		{
			if (_isDisposed || string.IsNullOrWhiteSpace(filePath))
			{
				return;
			}

			try
			{
				var directory = Path.GetDirectoryName(filePath);
				if (!string.IsNullOrEmpty(directory))
				{
					Directory.CreateDirectory(directory);
				}

				new XmlLayoutSerializer(_dockingManager).Serialize(filePath);
			}
			catch (Exception ex) when (
				ex is IOException ||
				ex is UnauthorizedAccessException ||
				ex is InvalidOperationException)
			{
				Trace.TraceWarning($"FrameWorklessMVVMTestApp failed to save layout '{filePath}': {ex.Message}");
			}
		}

		private void TryDeserializeFile(string filePath, bool deleteCorruptFile)
		{
			if (_isDisposed || !File.Exists(filePath))
			{
				return;
			}

			try
			{
				using (var fileStream = File.OpenRead(filePath))
				{
					DeserializeFromStream(fileStream);
				}
			}
			catch (Exception ex) when (
				ex is IOException ||
				ex is UnauthorizedAccessException ||
				ex is InvalidOperationException ||
				ex is FormatException)
			{
				Trace.TraceWarning($"FrameWorklessMVVMTestApp failed to restore layout '{filePath}': {ex.Message}");
				if (deleteCorruptFile)
				{
					TryDeleteFileQuietly(filePath);
				}
			}
		}

		private static void TryDeleteFileQuietly(string filePath)
		{
			try
			{
				File.Delete(filePath);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				Trace.TraceWarning($"FrameWorklessMVVMTestApp could not delete corrupt layout '{filePath}': {ex.Message}");
			}
		}

		private void DeserializeFromStream(Stream stream)
		{
			var serializer = new XmlLayoutSerializer(_dockingManager);
			serializer.LayoutSerializationCallback += OnLayoutSerializationCallback;
			serializer.Deserialize(stream);
			ReattachMissingOpenDocuments();
		}

		private void OnLayoutSerializationCallback(object sender, LayoutSerializationCallbackEventArgs args)
		{
			var contentId = args.Model?.ContentId;
			if (string.IsNullOrWhiteSpace(contentId))
			{
				args.Content = null;
				return;
			}

			// 1. Reconnect registered ToolViewModels (FileStatsTool, RecentFilesTool, etc.) by ContentId.
			var matchingTool = _workspace.Tools.FirstOrDefault(t =>
				string.Equals(t.ContentId, contentId, StringComparison.Ordinal));
			if (matchingTool != null)
			{
				args.Content = matchingTool;
				return;
			}

			// 2. Reconnect already-open FileViewModels (preserving any unsaved in-memory edits).
			var existingDocument = _workspace.Files.FirstOrDefault(d =>
				string.Equals(d.ContentId, contentId, StringComparison.OrdinalIgnoreCase));
			if (existingDocument != null)
			{
				args.Content = existingDocument;
				return;
			}

			// 3. Reopen disk-backed documents whose saved file path still exists on disk.
			if (!contentId.StartsWith("untitled://", StringComparison.OrdinalIgnoreCase) &&
				File.Exists(contentId))
			{
				args.Content = _workspace.Open(contentId);
				return;
			}

			// 4. Leave unresolved items null so LayoutSerializerBase (UnresolvedContentHandling.Remove) drops them cleanly.
			args.Content = null;
		}

		private void ReattachMissingOpenDocuments()
		{
			var layout = _dockingManager.Layout;
			if (layout == null)
			{
				return;
			}

			var hostedContents = new HashSet<object>(
				layout.Descendents()
					.OfType<LayoutDocument>()
					.Where(d => d.Content != null)
					.Select(d => d.Content));

			var missingDocuments = _workspace.Files
				.Where(doc => !hostedContents.Contains(doc))
				.ToList();

			if (missingDocuments.Count > 0)
			{
				var targetPane = layout.Descendents().OfType<LayoutDocumentPane>().FirstOrDefault();
				if (targetPane != null)
				{
					foreach (var missingDoc in missingDocuments)
					{
						targetPane.Children.Add(new LayoutDocument { Content = missingDoc });
					}
				}
			}

			var activeLayoutDoc = layout.Descendents()
				.OfType<LayoutDocument>()
				.FirstOrDefault(d => d.IsActive && d.Content is FileViewModel)
				?? layout.Descendents()
					.OfType<LayoutDocument>()
					.FirstOrDefault(d => d.IsSelected && d.Content is FileViewModel)
				?? layout.Descendents()
					.OfType<LayoutDocument>()
					.FirstOrDefault(d => d.Content is FileViewModel);

			if (activeLayoutDoc?.Content is FileViewModel activeFileVm)
			{
				_workspace.ActivateDocument(activeFileVm);
			}
			else if (_workspace.Files.Count == 0)
			{
				_workspace.ActiveDocument = null;
			}
		}
	}
}