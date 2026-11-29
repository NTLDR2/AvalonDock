// WPF STA tests intentionally resume on TestHost's DispatcherSynchronizationContext after every await.
#pragma warning disable CA2007

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AvalonDock;
using AvalonDock.Controls;
using AvalonDock.Layout;
using AvalonDock.FrameWorklessMVVMTestApp;
using AvalonDock.FrameWorklessMVVMTestApp.Dialogs;
using AvalonDock.FrameWorklessMVVMTestApp.Services;
using AvalonDock.Themes.Type1Legacy;
using AvalonDockTest.TestHelpers;
using NUnit.Framework;
using static AvalonDockTest.FrameWorklessMVVMTestAppTestHarness;

namespace AvalonDockTest
{
	/// <summary>
	/// Pure-BCL headless unit tests for <c>FrameWorklessMVVMTestApp</c> ViewModels, commands, and service seams
	/// (<see cref="ViewModelBase"/>, <see cref="RelayCommand"/>, <see cref="FileViewModel"/>,
	/// <see cref="FileStatsViewModel"/>, <see cref="RecentFilesToolViewModel"/>, <see cref="AboutViewModel"/>,
	/// and <see cref="Workspace"/>) with zero <see cref="Window"/> instantiation.
	/// </summary>
	[TestFixture]
	public class FrameWorklessMVVMTestAppViewModelTests
	{
		private string _tempDir;

		[SetUp]
		public void SetUp()
		{
			_tempDir = CreateIsolatedTempDirectory();
		}

		[TearDown]
		public void TearDown()
		{
			TryDeleteDirectory(_tempDir);
		}

		[Test]
		public void ViewModelBase_And_RelayCommand_NotifyDeterministically()
		{
			var sample = new SampleViewModel();
			var changedProperties = new List<string>();
			sample.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

			Assert.That(sample.SetName("Alpha"), Is.True);
			Assert.That(sample.SetName("Alpha"), Is.False);
			Assert.That(sample.SetName("Beta"), Is.True);
			Assert.That(changedProperties, Is.EqualTo(new[] { "Name", "Name" }));

			var allowExecute = false;
			var executionCount = 0;
			var canExecuteEvents = 0;
			var command = new RelayCommand(() => executionCount++, () => allowExecute);
			command.CanExecuteChanged += (_, __) => canExecuteEvents++;

			Assert.That(command.CanExecute(null), Is.False);
			allowExecute = true;
			command.RaiseCanExecuteChanged();
			Assert.That(canExecuteEvents, Is.EqualTo(1));
			Assert.That(command.CanExecute(null), Is.True);
			command.Execute(null);
			Assert.That(executionCount, Is.EqualTo(1));

			var capturedArg = string.Empty;
			var typedEvents = 0;
			var typedCommand = new RelayCommand<string>(
				value => capturedArg = value,
				value => !string.IsNullOrWhiteSpace(value));
			typedCommand.CanExecuteChanged += (_, __) => typedEvents++;

			Assert.That(typedCommand.CanExecute(string.Empty), Is.False);
			Assert.That(typedCommand.CanExecute("Ready"), Is.True);
			typedCommand.Execute("Ready");
			typedCommand.RaiseCanExecuteChanged();
			Assert.That(capturedArg, Is.EqualTo("Ready"));
			Assert.That(typedEvents, Is.EqualTo(1));
		}

		[Test]
		public void FileLifecycle_SaveAndSaveAs_PreservesBufferUpdatesPathClearsTargetDirtyAndUpdatesTitle()
		{
			var fileDialogs = new FakeFileDialogService();
			var closePrompts = new FakeDocumentClosePromptService();
			var aboutDialogs = new FakeAboutDialogService();
			var workspace = new Workspace(fileDialogs, closePrompts, aboutDialogService: aboutDialogs);

			Assert.That(workspace.Files, Is.Empty);
			Assert.That(workspace.Tools, Has.Count.EqualTo(2));
			Assert.That(workspace.SelectedTheme.Id, Is.EqualTo(ThemeOption.DefaultThemeId));

			var doc1 = workspace.CreateNewDocument();
			Assert.That(doc1.ContentId, Is.EqualTo("untitled://1"));
			Assert.That(doc1.Title, Is.EqualTo("Noname 1"));
			Assert.That(doc1.IsDirty, Is.False);
			Assert.That(doc1.SaveCommand.CanExecute(null), Is.True);
			Assert.That(doc1.SaveAsCommand.CanExecute(null), Is.True);

			doc1.TextContent = "Line 1\nLine 2";
			Assert.That(doc1.IsDirty, Is.True);
			Assert.That(doc1.Title, Is.EqualTo("Noname 1*"));

			// Cancelling SaveFileDialog leaves path, ContentId, and IsDirty intact (D-10).
			fileDialogs.NextSavePath = null;
			Assert.That(workspace.Save(doc1), Is.False);
			Assert.That(doc1.FilePath, Is.Null);
			Assert.That(doc1.ContentId, Is.EqualTo("untitled://1"));
			Assert.That(doc1.IsDirty, Is.True);

			// Saving with full path updates FilePath, ContentId, Title, and clears IsDirty (D-06, D-09).
			var firstPath = Path.Combine(_tempDir, "First.txt");
			fileDialogs.NextSavePath = firstPath;
			Assert.That(workspace.Save(doc1), Is.True);
			Assert.That(doc1.FilePath, Is.EqualTo(Path.GetFullPath(firstPath)));
			Assert.That(doc1.ContentId, Is.EqualTo(Path.GetFullPath(firstPath)));
			Assert.That(doc1.IsDirty, Is.False);
			Assert.That(doc1.Title, Is.EqualTo("First.txt"));
			Assert.That(doc1.SaveCommand.CanExecute(null), Is.False);
			Assert.That(doc1.SaveAsCommand.CanExecute(null), Is.True);

			// Regression D-07: Save As overwriting an existing disk file must write new TextContent, never clobbering with old bytes.
			var existingPath = Path.Combine(_tempDir, "Existing.txt");
			File.WriteAllText(existingPath, "OLD STALE DISK CONTENT");
			doc1.TextContent = "FRESH IN-MEMORY CONTENT";
			fileDialogs.NextSavePath = existingPath;

			Assert.That(workspace.Save(doc1, saveAsFlag: true), Is.True);
			Assert.That(doc1.TextContent, Is.EqualTo("FRESH IN-MEMORY CONTENT"));
			Assert.That(File.ReadAllText(existingPath), Is.EqualTo("FRESH IN-MEMORY CONTENT"));
			Assert.That(doc1.Title, Is.EqualTo("Existing.txt"));
			Assert.That(doc1.IsDirty, Is.False);

			// Regression D-08: Saving a dirty background tab clears fileToSave.IsDirty without touching ActiveDocument.IsDirty.
			var doc2 = workspace.CreateNewDocument();
			doc1.TextContent = "Background edit";
			doc2.TextContent = "Active dirty edit";
			Assert.That(workspace.ActiveDocument, Is.SameAs(doc2));
			Assert.That(workspace.Save(doc1), Is.True);
			Assert.That(doc1.IsDirty, Is.False);
			Assert.That(doc2.IsDirty, Is.True);
		}

		[Test]
		public void CloseConfirmation_SaveDiscardAndCancel_HonorsPromptAndSaveDialogOutcome()
		{
			var fileDialogs = new FakeFileDialogService();
			var closePrompts = new FakeDocumentClosePromptService();
			var workspace = new Workspace(fileDialogs, closePrompts, aboutDialogService: new FakeAboutDialogService());

			var doc = workspace.CreateNewDocument();
			doc.TextContent = "Unsaved notes";

			// 1. Cancel vetoes close.
			closePrompts.Responses.Enqueue(ClosePromptResult.Cancel);
			Assert.That(workspace.Close(doc), Is.False);
			Assert.That(workspace.Files, Contains.Item(doc));

			// 2. Save + cancelled SaveFileDialog vetoes close and preserves dirty state.
			closePrompts.Responses.Enqueue(ClosePromptResult.Save);
			fileDialogs.NextSavePath = null;
			Assert.That(workspace.Close(doc), Is.False);
			Assert.That(workspace.Files, Contains.Item(doc));
			Assert.That(doc.IsDirty, Is.True);

			// 3. Save + valid path writes disk file and closes tab.
			var savedPath = Path.Combine(_tempDir, "SavedOnClose.txt");
			closePrompts.Responses.Enqueue(ClosePromptResult.Save);
			fileDialogs.NextSavePath = savedPath;
			Assert.That(workspace.Close(doc), Is.True);
			Assert.That(workspace.Files, Is.Empty);
			Assert.That(File.ReadAllText(savedPath), Is.EqualTo("Unsaved notes"));

			// 4. ConfirmCloseAllDocuments vetoes if any dirty prompt cancels, and leaves Files populated when approved for exit save.
			var a = workspace.CreateNewDocument();
			var b = workspace.CreateNewDocument();
			a.TextContent = "Dirty A";
			b.TextContent = "Dirty B";

			closePrompts.Responses.Enqueue(ClosePromptResult.Discard);
			closePrompts.Responses.Enqueue(ClosePromptResult.Cancel);
			Assert.That(workspace.ConfirmCloseAllDocuments(), Is.False);

			closePrompts.Responses.Enqueue(ClosePromptResult.Discard);
			closePrompts.Responses.Enqueue(ClosePromptResult.Discard);
			Assert.That(workspace.ConfirmCloseAllDocuments(), Is.True);
			Assert.That(workspace.Files, Has.Count.EqualTo(2));
		}

		[Test]
		public void FileStatsRecentFilesAndAboutViewModels_TrackWorkspaceStateDeterministically()
		{
			var fileDialogs = new FakeFileDialogService();
			var closePrompts = new FakeDocumentClosePromptService();
			var aboutDialogs = new FakeAboutDialogService();
			var workspace = new Workspace(fileDialogs, closePrompts, aboutDialogService: aboutDialogs);

			Assert.That(workspace.FileStats.StatusText, Is.EqualTo("No active document"));
			Assert.That(workspace.FileStats.LineCount, Is.EqualTo(0));

			var doc = workspace.CreateNewDocument();
			doc.TextContent = "Alpha\nBeta";
			Assert.That(workspace.FileStats.LineCount, Is.EqualTo(2));
			Assert.That(workspace.FileStats.CharacterCount, Is.EqualTo(10));
			Assert.That(workspace.FileStats.StatusText, Is.EqualTo("Modified (unsaved buffer)"));

			var savedPath = Path.Combine(_tempDir, "StatsDoc.txt");
			fileDialogs.NextSavePath = savedPath;
			Assert.That(workspace.Save(doc), Is.True);
			Assert.That(workspace.FileStats.StatusText, Is.EqualTo("Saved on disk"));
			Assert.That(workspace.FileStats.FileSize, Is.GreaterThan(0));
			Assert.That(workspace.FileStats.FileName, Is.EqualTo("StatsDoc.txt"));
			Assert.That(workspace.FileStats.FilePath, Is.EqualTo(Path.GetFullPath(_tempDir)));

			// Case-insensitive MRU deduplication + reopen + clear in RecentFilesToolViewModel.
			workspace.RecentFiles.RecordFile(savedPath.ToUpperInvariant());
			Assert.That(workspace.RecentFiles.RecentFiles, Has.Count.EqualTo(1));

			Assert.That(workspace.Close(doc), Is.True);
			Assert.That(workspace.FileStats.StatusText, Is.EqualTo("No active document"));

			workspace.RecentFiles.OpenRecentFileCommand.Execute(savedPath);
			Assert.That(workspace.Files, Has.Count.EqualTo(1));
			Assert.That(workspace.ActiveDocument.FilePath, Is.EqualTo(Path.GetFullPath(savedPath)));

			var secondDoc = workspace.CreateNewDocument();
			workspace.RecentFiles.ActivateDocumentCommand.Execute(workspace.Files[0]);
			Assert.That(workspace.ActiveDocument, Is.Not.SameAs(secondDoc));

			workspace.RecentFiles.ClearRecentFilesCommand.Execute(null);
			Assert.That(workspace.RecentFiles.RecentFiles, Is.Empty);
			Assert.That(workspace.RecentFiles.ClearRecentFilesCommand.CanExecute(null), Is.False);

			// AboutViewModel (< 300 words) & ShowAboutCommand seam.
			var aboutVm = new AboutViewModel();
			var wordCount = CountWords(aboutVm.AboutText);
			Assert.That(wordCount, Is.GreaterThan(50).And.LessThan(300));
			Assert.That(aboutVm.AboutText, Does.Contain("Mode B"));
			Assert.That(aboutVm.AboutText, Does.Contain("Mode A"));

			workspace.ShowAboutCommand.Execute(null);
			Assert.That(aboutDialogs.DialogCount, Is.EqualTo(1));
		}

		[Test]
		public void ThreeWaySync_ViewModels_EnforceSingleActiveDocumentAndSyncSelectedOpenDocument()
		{
			var fileDialogs = new FakeFileDialogService();
			var closePrompts = new FakeDocumentClosePromptService();
			var workspace = new Workspace(fileDialogs, closePrompts, aboutDialogService: new FakeAboutDialogService());

			var activationRequests = new List<FileViewModel>();
			workspace.DocumentActivationRequested += (_, doc) => activationRequests.Add(doc);

			Assert.That(workspace.HasOpenDocuments, Is.False);
			Assert.That(workspace.RecentFiles.SelectedOpenDocument, Is.Null);

			var doc1 = workspace.CreateNewDocument();
			var doc2 = workspace.CreateNewDocument();
			var doc3 = workspace.CreateNewDocument();
			doc2.TextContent = "Dirty Noname 2";

			Assert.That(workspace.HasOpenDocuments, Is.True);
			AssertSingleActiveViewModelState(workspace, doc3);

			// Switching via FileViewModel.ActivateCommand (used by Window menu items) updates all three states.
			doc2.ActivateCommand.Execute(null);
			AssertSingleActiveViewModelState(workspace, doc2);
			Assert.That(activationRequests.Last(), Is.SameAs(doc2));

			// Re-invoking ActivateCommand on the already-active document still emits DocumentActivationRequested
			// so focus returns to the document tab if a tool pane was previously active.
			var countBeforeRepeat = activationRequests.Count;
			doc2.ActivateCommand.Execute(null);
			Assert.That(activationRequests.Count, Is.EqualTo(countBeforeRepeat + 1));
			AssertSingleActiveViewModelState(workspace, doc2);

			// Closing active and remaining documents keeps <= 1 active flag and resets to 0 when empty.
			closePrompts.Responses.Enqueue(ClosePromptResult.Discard);
			Assert.That(workspace.Close(doc2), Is.True);
			Assert.That(doc2.IsActiveDocument, Is.False);
			AssertSingleActiveViewModelState(workspace, doc3);

			Assert.That(workspace.Close(doc3), Is.True);
			AssertSingleActiveViewModelState(workspace, doc1);

			Assert.That(workspace.Close(doc1), Is.True);
			Assert.That(workspace.HasOpenDocuments, Is.False);
			Assert.That(workspace.ActiveDocument, Is.Null);
			Assert.That(workspace.RecentFiles.SelectedOpenDocument, Is.Null);
			Assert.That(doc1.IsActiveDocument, Is.False);
		}
	}

	/// <summary>
	/// Hosted off-screen STA window integration tests for <c>FrameWorklessMVVMTestApp</c> on <c>net48</c>:
	/// startup routing, <c>ActiveDocumentConverter</c> tool-focus filtering, unified <c>DocumentClosing</c>
	/// and <c>Window.Closing</c> guards, bidirectional <see cref="AnchorableVisibilitySynchronizer"/>
	/// (including <see cref="DetachedAnchorableWindow"/>), live 18-theme switching,
	/// <see cref="WpfLayoutPersistenceService"/> round-trips, and system-default modal dialogs.
	/// </summary>
	[TestFixture]
	public class FrameWorklessMVVMTestAppStaWindowTests : AutomationTestBase
	{
		private string _tempDir;

		[SetUp]
		public void SetUpTempDir()
		{
			_tempDir = CreateIsolatedTempDirectory();
		}

		[TearDown]
		public void TearDownTempDir()
		{
			TryDeleteDirectory(_tempDir);
		}

		[Test]
		public async Task StartupComposition_RoutesBothToolsAppliesVisualStudio2010BlueThemeAndSeedsWelcomeDocument()
		{
			await TestHost.SwitchToAppThread();

			using var bindingErrors = new RecordingTraceListener();
			PresentationTraceSources.Refresh();
			PresentationTraceSources.DataBindingSource.Listeners.Add(bindingErrors);
			PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;

			var workspace = CreateTestWorkspace();
			var mainWin = await ShowMainWindowOffScreenAsync(workspace, _tempDir, persistAutoLayout: false);
			try
			{
				var dockManager = mainWin.DockingManager;
				Assert.That(mainWin.Workspace, Is.SameAs(workspace));
				Assert.That(dockManager.Theme, Is.TypeOf<VisualStudio2010BlueTheme>());
				Assert.That(workspace.Files, Has.Count.EqualTo(1));
				Assert.That(workspace.ActiveDocument.Title, Is.EqualTo("Welcome.md"));
				Assert.That(workspace.ActiveDocument.IsDirty, Is.False);
				Assert.That(workspace.FileStats.IconSource, Is.Not.Null);
				Assert.That(workspace.FileStats.IconSource.IsFrozen, Is.True);

				var panes = dockManager.Layout.Descendents().OfType<LayoutAnchorablePane>().ToList();
				var recentPane = panes.Single(p => p.Name == "RecentFilesPane");
				var toolsPane = panes.Single(p => p.Name == "ToolsPane");

				var recentAnchorable = recentPane.Children.Single();
				var statsAnchorable = toolsPane.Children.Single();
				Assert.That(recentAnchorable.Content, Is.SameAs(workspace.RecentFiles));
				Assert.That(recentAnchorable.ContentId, Is.EqualTo(RecentFilesToolViewModel.ToolContentId));
				Assert.That(statsAnchorable.Content, Is.SameAs(workspace.FileStats));
				Assert.That(statsAnchorable.ContentId, Is.EqualTo(FileStatsViewModel.ToolContentId));

				var statsItem = (LayoutAnchorableItem)dockManager.GetLayoutItemFromModel(statsAnchorable);
				Assert.That(statsItem.CanClose, Is.False);
				Assert.That(statsItem.CanHide, Is.True);

				AssertNoUnexpectedBindingErrors(bindingErrors);
			}
			finally
			{
				PresentationTraceSources.DataBindingSource.Listeners.Remove(bindingErrors);
				mainWin.Close();
			}
		}

		[Test]
		public async Task ActiveContentFiltering_FocusingToolPanesPreservesActiveDocument()
		{
			await TestHost.SwitchToAppThread();

			var workspace = CreateTestWorkspace();
			var mainWin = await ShowMainWindowOffScreenAsync(workspace, _tempDir, persistAutoLayout: false);
			try
			{
				var dockManager = mainWin.DockingManager;
				var doc1 = workspace.CreateNewDocument();
				var doc2 = workspace.CreateNewDocument();
				await YieldDispatcherAsync();

				dockManager.ActiveContent = doc1;
				await YieldDispatcherAsync();
				Assert.That(workspace.ActiveDocument, Is.SameAs(doc1));

				dockManager.ActiveContent = doc2;
				await YieldDispatcherAsync();
				Assert.That(workspace.ActiveDocument, Is.SameAs(doc2));

				// Clicking or activating either tool pane must not clear or overwrite Workspace.ActiveDocument.
				dockManager.ActiveContent = workspace.FileStats;
				await YieldDispatcherAsync();
				Assert.That(workspace.ActiveDocument, Is.SameAs(doc2));

				dockManager.ActiveContent = workspace.RecentFiles;
				await YieldDispatcherAsync();
				Assert.That(workspace.ActiveDocument, Is.SameAs(doc2));
			}
			finally
			{
				mainWin.Close();
			}
		}

		[Test]
		public async Task UnifiedClosePipeline_HandlesTabCloseVetoConfirmAndWindowClosingGuard()
		{
			await TestHost.SwitchToAppThread();

			var closePrompts = new FakeDocumentClosePromptService();
			var workspace = CreateTestWorkspace(closePromptService: closePrompts);
			var mainWin = await ShowMainWindowOffScreenAsync(workspace, _tempDir, persistAutoLayout: false);
			try
			{
				var dockManager = mainWin.DockingManager;
				var welcomeDoc = workspace.Files.Single();
				welcomeDoc.TextContent = "Modified buffer";
				await YieldDispatcherAsync();

				var layoutDoc = dockManager.Layout.Descendents().OfType<LayoutDocument>().Single();

				// 1. Tab X close veto (Cancel) leaves document open in both DockingManager and Workspace.Files.
				closePrompts.Responses.Enqueue(ClosePromptResult.Cancel);
				dockManager.GetLayoutItemFromModel(layoutDoc).CloseCommand.Execute(null);
				await YieldDispatcherAsync();
				Assert.That(workspace.Files, Has.Count.EqualTo(1));
				Assert.That(dockManager.Layout.Descendents().OfType<LayoutDocument>().Count(), Is.EqualTo(1));

				// 2. MainWindow.Close() is vetoed when a dirty document's prompt returns Cancel.
				closePrompts.Responses.Enqueue(ClosePromptResult.Cancel);
				mainWin.Close();
				await YieldDispatcherAsync();
				Assert.That(PresentationSource.FromVisual(mainWin), Is.Not.Null);
				Assert.That(workspace.Files, Has.Count.EqualTo(1));

				// 3. Tab X close confirm (Discard) removes document cleanly from both trees.
				closePrompts.Responses.Enqueue(ClosePromptResult.Discard);
				dockManager.GetLayoutItemFromModel(layoutDoc).CloseCommand.Execute(null);
				await YieldDispatcherAsync();
				Assert.That(workspace.Files, Is.Empty);
				Assert.That(dockManager.Layout.Descendents().OfType<LayoutDocument>(), Is.Empty);
			}
			finally
			{
				closePrompts.Responses.Clear();
				mainWin.Close();
			}
		}

		[Test]
		public async Task AnchorableVisibilitySynchronizer_SyncsMenuHideShowAndDetachedWindowBidirectionally()
		{
			await TestHost.SwitchToAppThread();

			var workspace = CreateTestWorkspace();
			var mainWin = await ShowMainWindowOffScreenAsync(workspace, _tempDir, persistAutoLayout: false);
			try
			{
				var dockManager = mainWin.DockingManager;
				var statsAnchorable = dockManager.Layout.Descendents()
					.OfType<LayoutAnchorable>()
					.Single(a => ReferenceEquals(a.Content, workspace.FileStats));

				// 1. ViewModel -> Layout: unchecking menu hides into Layout.Hidden without destroying the singleton tool.
				workspace.FileStats.IsVisible = false;
				await YieldDispatcherAsync();
				Assert.That(statsAnchorable.IsHidden, Is.True);
				Assert.That(statsAnchorable.IsVisible, Is.False);

				workspace.FileStats.IsVisible = true;
				await YieldDispatcherAsync();
				Assert.That(statsAnchorable.IsVisible, Is.True);
				Assert.That(statsAnchorable.IsHidden, Is.False);

				// 2. Layout -> ViewModel: clicking header X (Hide) updates ToolViewModel.IsVisible.
				statsAnchorable.Hide();
				await YieldDispatcherAsync();
				Assert.That(workspace.FileStats.IsVisible, Is.False);

				statsAnchorable.Show();
				await YieldDispatcherAsync();
				Assert.That(workspace.FileStats.IsVisible, Is.True);

				// 3. AvalonDock v5 DetachedAnchorableWindow ("Window" mode) keeps IsVisible == true while detached.
				dockManager.DetachAnchorableToWindow(statsAnchorable);
				MoveDetachedWindowsOffScreen();
				await YieldDispatcherAsync();

				Assert.That(statsAnchorable.IsDetached, Is.True);
				Assert.That(dockManager.IsDetached(statsAnchorable), Is.True);
				Assert.That(workspace.FileStats.IsVisible, Is.True);

				// Unchecking IsVisible while detached closes the DetachedAnchorableWindow and parks the tool in Hidden.
				workspace.FileStats.IsVisible = false;
				await YieldDispatcherAsync();
				Assert.That(dockManager.IsDetached(statsAnchorable), Is.False);
				Assert.That(statsAnchorable.IsDetached, Is.False);
				Assert.That(statsAnchorable.IsHidden, Is.True);

				workspace.FileStats.IsVisible = true;
				await YieldDispatcherAsync();
				Assert.That(statsAnchorable.IsVisible, Is.True);
			}
			finally
			{
				mainWin.DockingManager.ReattachAllDetachedAnchorables();
				mainWin.Close();
			}
		}

		[Test]
		public async Task All18BuiltInThemes_SwitchLiveWithoutExceptions()
		{
			await TestHost.SwitchToAppThread();

			var workspace = CreateTestWorkspace();
			var mainWin = await ShowMainWindowOffScreenAsync(workspace, _tempDir, persistAutoLayout: false);
			try
			{
				var dockManager = mainWin.DockingManager;
				Assert.That(workspace.Themes, Has.Count.EqualTo(18));

				foreach (var themeOption in workspace.Themes)
				{
					workspace.SelectedTheme = themeOption;
					await YieldDispatcherAsync();

					Assert.That(dockManager.Theme, Is.SameAs(themeOption.Theme), $"Failed applying theme '{themeOption.Id}'.");
				}
			}
			finally
			{
				mainWin.Close();
			}
		}

		[Test]
		public async Task XmlLayoutPersistence_RoundTripsSaveLoadResetAndRecoversFromCorruptAutoLayout()
		{
			await TestHost.SwitchToAppThread();

			var savedNotePath = Path.Combine(_tempDir, "PersistedNote.txt");
			File.WriteAllText(savedNotePath, "Saved disk note");

			var workspace = CreateTestWorkspace();
			var mainWin = await ShowMainWindowOffScreenAsync(workspace, _tempDir, persistAutoLayout: false);
			try
			{
				var dockManager = mainWin.DockingManager;
				var diskDoc = workspace.Open(savedNotePath);
				workspace.ActiveDocument = diskDoc;

				var unsavedDoc = workspace.CreateNewDocument();
				unsavedDoc.TextContent = "In-memory unsaved draft";
				workspace.RecentFiles.IsVisible = false;
				await YieldDispatcherAsync();

				Assert.That(workspace.SaveLayoutCommand.CanExecute(null), Is.True);
				workspace.SaveLayoutCommand.Execute(null);

				var userLayoutPath = Path.Combine(_tempDir, WpfLayoutPersistenceService.UserLayoutFileName);
				Assert.That(File.Exists(userLayoutPath), Is.True);
				Assert.That(workspace.LoadLayoutCommand.CanExecute(null), Is.True);

				// Close the saved disk document and re-show RecentFiles, then LoadLayout to verify rehydration.
				Assert.That(workspace.Close(diskDoc), Is.True);
				workspace.RecentFiles.IsVisible = true;
				await YieldDispatcherAsync();

				workspace.LoadLayoutCommand.Execute(null);
				await YieldDispatcherAsync();

				Assert.That(
					workspace.Files.Any(f => string.Equals(f.FilePath, savedNotePath, StringComparison.OrdinalIgnoreCase)),
					Is.True,
					"LoadLayout must reopen saved disk-backed documents via LayoutSerializationCallback.");
				Assert.That(workspace.RecentFiles.IsVisible, Is.False);

				// Unsaved buffer absent from SavedLayout.xml or created after save must stay hosted without data loss.
				Assert.That(workspace.Files, Contains.Item(unsavedDoc));
				Assert.That(unsavedDoc.TextContent, Is.EqualTo("In-memory unsaved draft"));
				Assert.That(
					dockManager.Layout.Descendents().OfType<LayoutDocument>().Any(d => ReferenceEquals(d.Content, unsavedDoc)),
					Is.True,
					"ReattachMissingOpenDocuments must keep unsaved open documents hosted in LayoutDocumentPane.");

				// ResetLayout restores both tools to visible while preserving open documents.
				Assert.That(workspace.ResetLayoutCommand.CanExecute(null), Is.True);
				workspace.ResetLayoutCommand.Execute(null);
				await YieldDispatcherAsync();
				Assert.That(workspace.RecentFiles.IsVisible, Is.True);
				Assert.That(workspace.FileStats.IsVisible, Is.True);
				Assert.That(
					dockManager.Layout.Descendents().OfType<LayoutDocument>().Any(d => ReferenceEquals(d.Content, unsavedDoc)),
					Is.True);
			}
			finally
			{
				workspace.Files.ToList().ForEach(f => f.IsDirty = false);
				mainWin.Close();
			}

			// Corrupt AutoLayout.xml recovery on startup + clean AutoLayout.xml write on close.
			var corruptDir = Path.Combine(_tempDir, "CorruptSession");
			Directory.CreateDirectory(corruptDir);
			var autoLayoutPath = Path.Combine(corruptDir, WpfLayoutPersistenceService.AutoLayoutFileName);
			File.WriteAllText(autoLayoutPath, "<<<corrupt-xml-payload");

			var recoveredWorkspace = CreateTestWorkspace();
			var recoveredWin = await ShowMainWindowOffScreenAsync(recoveredWorkspace, corruptDir, persistAutoLayout: true);
			try
			{
				Assert.That(File.Exists(autoLayoutPath), Is.False, "Corrupt AutoLayout.xml should be deleted on recovery.");
				Assert.That(recoveredWorkspace.Files, Has.Count.EqualTo(1));
				Assert.That(recoveredWorkspace.Files[0].Title, Is.EqualTo("Welcome.md"));
			}
			finally
			{
				recoveredWin.Close();
			}

			Assert.That(File.Exists(autoLayoutPath), Is.True, "Closing MainWindow with persistAutoLayout=true should write AutoLayout.xml.");
		}

		[Test]
		public async Task SystemDefaultModalDialogs_SaveChangesAndAboutWindow_HaveZeroLocalFontOrColorOverrides()
		{
			await TestHost.SwitchToAppThread();

			var saveWin = new SaveChangesWindow("Draft.txt");
			await ShowDialogWindowOffScreenAsync(saveWin);
			try
			{
				Assert.That(saveWin.Title, Is.EqualTo("FrameWorklessMVVMTestApp"));
				Assert.That(saveWin.Result, Is.EqualTo(ClosePromptResult.Cancel));

				var messageBlock = (TextBlock)saveWin.FindName("MessageTextBlock");
				Assert.That(messageBlock.Text, Is.EqualTo("Save changes to 'Draft.txt'?"));
				AssertZeroLocalFontColorOverrides(saveWin);
			}
			finally
			{
				saveWin.Close();
			}

			var aboutVm = new AboutViewModel();
			var aboutWin = new AboutWindow(aboutVm);
			await ShowDialogWindowOffScreenAsync(aboutWin);
			try
			{
				Assert.That(aboutWin.Title, Is.EqualTo(aboutVm.WindowTitle));
				var titleBlock = (TextBlock)aboutWin.FindName("AboutTitleTextBlock");
				var bodyBox = (TextBox)aboutWin.FindName("AboutBodyTextBox");
				Assert.That(titleBlock.Text, Is.EqualTo(aboutVm.AboutTitle));
				Assert.That(CountWords(bodyBox.Text), Is.LessThan(300));
				AssertZeroLocalFontColorOverrides(aboutWin);
			}
			finally
			{
				aboutWin.Close();
			}
		}
	}

	/// <summary>
	/// Hosted off-screen STA window integration tests verifying three-way synchronization across
	/// <see cref="DockingManager"/> document tabs, the <c>Open Documents</c> <see cref="ListBox"/>,
	/// and the dynamic <c>_Window</c> menu in <c>FrameWorklessMVVMTestApp</c>.
	/// </summary>
	[TestFixture]
	public class FrameWorklessMVVMTestAppThreeWaySyncStaTests : AutomationTestBase
	{
		private string _tempDir;

		[SetUp]
		public void SetUpTempDir()
		{
			_tempDir = CreateIsolatedTempDirectory();
		}

		[TearDown]
		public void TearDownTempDir()
		{
			TryDeleteDirectory(_tempDir);
		}

		[Test]
		public async Task ThreeWaySync_StaWindow_SynchronizesTabsOpenDocumentsListBoxAndDynamicWindowMenu()
		{
			await TestHost.SwitchToAppThread();

			using var bindingErrors = new RecordingTraceListener();
			PresentationTraceSources.Refresh();
			PresentationTraceSources.DataBindingSource.Listeners.Add(bindingErrors);
			PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;

			var underscorePath = Path.Combine(_tempDir, "Phase_3_Notes.txt");
			File.WriteAllText(underscorePath, "File with underscores in header");

			var workspace = CreateTestWorkspace();
			var mainWin = await ShowMainWindowOffScreenAsync(workspace, _tempDir, persistAutoLayout: false);
			try
			{
				var dockManager = mainWin.DockingManager;
				var windowMenu = (MenuItem)mainWin.FindName("WindowMenu");
				var openFilesListBox = WalkVisuals(dockManager)
					.OfType<ListBox>()
					.Single(lb => lb.Name == "OpenFilesListBox");

				var noname1 = workspace.CreateNewDocument();
				var noname2 = workspace.CreateNewDocument();
				var noname3 = workspace.CreateNewDocument();
				var noname4 = workspace.CreateNewDocument();
				noname4.TextContent = "Testing Noname 4*";
				var underscoreDoc = workspace.Open(underscorePath);
				workspace.ActivateDocument(underscoreDoc);
				await YieldDispatcherAsync();

				windowMenu.UpdateLayout();
				EnsureMenuContainersGenerated(windowMenu);
				await YieldDispatcherAsync();

				Assert.That(windowMenu.IsEnabled, Is.True);
				Assert.That(windowMenu.Items, Has.Count.EqualTo(workspace.Files.Count));
				AssertThreeWayUiState(mainWin, windowMenu, openFilesListBox, underscoreDoc);

				// 1. Switching AvalonDock tab updates OpenFilesListBox (active blue highlight) and Window menu checkmark.
				dockManager.ActiveContent = noname4;
				await YieldDispatcherAsync();
				AssertThreeWayUiState(mainWin, windowMenu, openFilesListBox, noname4);
				AssertSelectedListBoxItemUsesActiveHighlightBrush(openFilesListBox, noname4);

				// 2. Clicking a Window menu item activates that tab; clicking it again after tool focus keeps it checked and restores tab focus.
				var menuItem1 = (MenuItem)windowMenu.ItemContainerGenerator.ContainerFromItem(noname1);
				menuItem1.Command.Execute(null);
				await YieldDispatcherAsync();
				Assert.That(dockManager.ActiveContent, Is.SameAs(noname1));
				AssertThreeWayUiState(mainWin, windowMenu, openFilesListBox, noname1);

				dockManager.ActiveContent = workspace.FileStats;
				await YieldDispatcherAsync();
				menuItem1.Command.Execute(null);
				await YieldDispatcherAsync();
				Assert.That(menuItem1.IsChecked, Is.True);
				Assert.That(dockManager.ActiveContent, Is.SameAs(noname1));

				// 3. Double-clicking a ListBoxItem in OpenFilesListBox switches AvalonDock tab and Window menu checkmark.
				var listBoxItem3 = (ListBoxItem)openFilesListBox.ItemContainerGenerator.ContainerFromItem(noname3);
				var doubleClickArgs = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
				{
					RoutedEvent = Control.MouseDoubleClickEvent,
					Source = listBoxItem3,
				};
				listBoxItem3.RaiseEvent(doubleClickArgs);
				await YieldDispatcherAsync();
				Assert.That(dockManager.ActiveContent, Is.SameAs(noname3));
				AssertThreeWayUiState(mainWin, windowMenu, openFilesListBox, noname3);

				// 4. Single-clicking another row in OpenFilesListBox then returning focus to active editor snaps selection back.
				openFilesListBox.SelectedItem = noname2;
				dockManager.ActiveContent = workspace.RecentFiles;
				await YieldDispatcherAsync();
				dockManager.ActiveContent = noname3;
				await YieldDispatcherAsync();
				AssertThreeWayUiState(mainWin, windowMenu, openFilesListBox, noname3);

				// 5. Side-by-side split LayoutDocumentPanes still display strictly 1 checked item in WindowMenu.
				var primaryDocPane = dockManager.Layout.Descendents().OfType<LayoutDocumentPane>().First();
				var parentGroup = primaryDocPane.Parent as ILayoutDocumentPane;
				if (primaryDocPane.Parent is LayoutPanel docLayoutPanel)
				{
					var docToMove = primaryDocPane.Children.OfType<LayoutDocument>().First(d => ReferenceEquals(d.Content, noname2));
					primaryDocPane.Children.Remove(docToMove);
					var secondaryPane = new LayoutDocumentPane(docToMove);
					docLayoutPanel.Children.Add(secondaryPane);
					docToMove.IsSelected = true;
					await YieldDispatcherAsync();
				}
				else if (parentGroup is LayoutDocumentPaneGroup paneGroup)
				{
					var docToMove = primaryDocPane.Children.OfType<LayoutDocument>().First(d => ReferenceEquals(d.Content, noname2));
					primaryDocPane.Children.Remove(docToMove);
					var secondaryPane = new LayoutDocumentPane(docToMove);
					paneGroup.Children.Add(secondaryPane);
					docToMove.IsSelected = true;
					await YieldDispatcherAsync();
				}

				dockManager.ActiveContent = noname3;
				await YieldDispatcherAsync();
				Assert.That(
					dockManager.Layout.Descendents().OfType<LayoutDocument>().Count(d => d.IsSelected),
					Is.GreaterThanOrEqualTo(2));
				AssertThreeWayUiState(mainWin, windowMenu, openFilesListBox, noname3);

				dockManager.ActiveContent = noname2;
				await YieldDispatcherAsync();
				AssertThreeWayUiState(mainWin, windowMenu, openFilesListBox, noname2);

				// 6. Closing all documents leaves 0 items and disables WindowMenu cleanly.
				foreach (var doc in workspace.Files.ToList())
				{
					doc.IsDirty = false;
					Assert.That(workspace.Close(doc), Is.True);
				}

				await YieldDispatcherAsync();
				Assert.That(windowMenu.Items, Is.Empty);
				Assert.That(windowMenu.IsEnabled, Is.False);
				Assert.That(openFilesListBox.SelectedItem, Is.Null);
				AssertNoUnexpectedBindingErrors(bindingErrors);
			}
			finally
			{
				CloseWindowMenuPopup(mainWin);
				PresentationTraceSources.DataBindingSource.Listeners.Remove(bindingErrors);
				workspace.Files.ToList().ForEach(f => f.IsDirty = false);
				mainWin.Close();
			}
		}
	}

	internal static class FrameWorklessMVVMTestAppTestHarness
	{
		internal static string CreateIsolatedTempDirectory()
		{
			var path = Path.Combine(
				Path.GetTempPath(),
				"AvalonDock_FrameWorklessMVVMTestAppTests_" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(path);
			return path;
		}

		internal static void TryDeleteDirectory(string directoryPath)
		{
			if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
			{
				return;
			}

			try
			{
				Directory.Delete(directoryPath, recursive: true);
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
		}

		internal static Workspace CreateTestWorkspace(
			IFileDialogService fileDialogService = null,
			IDocumentClosePromptService closePromptService = null,
			IAboutDialogService aboutDialogService = null)
		{
			return new Workspace(
				fileDialogService ?? new FakeFileDialogService(),
				closePromptService ?? new FakeDocumentClosePromptService(),
				aboutDialogService: aboutDialogService ?? new FakeAboutDialogService());
		}

		internal static async Task<MainWindow> ShowMainWindowOffScreenAsync(
			Workspace workspace,
			string storageDirectory,
			bool persistAutoLayout)
		{
			var window = new MainWindow(workspace, storageDirectory, persistAutoLayout)
			{
				WindowStartupLocation = WindowStartupLocation.Manual,
				Left = -10000,
				Top = -10000,
				ShowActivated = false,
			};
			window.Show();
			await YieldDispatcherAsync();
			return window;
		}

		internal static async Task ShowDialogWindowOffScreenAsync(Window window)
		{
			window.WindowStartupLocation = WindowStartupLocation.Manual;
			window.Left = -10000;
			window.Top = -10000;
			window.ShowActivated = false;
			window.Show();
			await YieldDispatcherAsync();
		}

		internal static void MoveDetachedWindowsOffScreen()
		{
			var detachedWindows = Application.Current?.Windows
				.OfType<DetachedAnchorableWindow>()
				.ToList();
			if (detachedWindows == null)
			{
				return;
			}

			foreach (var detached in detachedWindows)
			{
				detached.Left = -10000;
				detached.Top = -10000;
			}
		}

		internal static async Task YieldDispatcherAsync()
		{
			await Dispatcher.Yield(DispatcherPriority.ContextIdle);
		}

		internal static int CountWords(string text)
		{
			if (string.IsNullOrWhiteSpace(text))
			{
				return 0;
			}

			return text
				.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)
				.Length;
		}

		internal static IEnumerable<DependencyObject> WalkVisuals(DependencyObject root)
		{
			if (root == null)
			{
				yield break;
			}

			yield return root;
			var count = VisualTreeHelper.GetChildrenCount(root);
			for (var i = 0; i < count; i++)
			{
				foreach (var child in WalkVisuals(VisualTreeHelper.GetChild(root, i)))
				{
					yield return child;
				}
			}
		}

		internal static void AssertNoUnexpectedBindingErrors(RecordingTraceListener bindingErrors)
		{
			var unexpected = bindingErrors.Lines
				.Where(line => !(line.Contains("Path=TabStripPlacement") && line.Contains("target element is 'TabItem'")))
				.ToList();

			Assert.That(unexpected, Is.Empty, () => "WPF DataBinding errors:\n" + string.Join("\n", unexpected));
		}

		internal static void AssertSingleActiveViewModelState(Workspace workspace, FileViewModel expectedActive)
		{
			Assert.That(workspace.ActiveDocument, Is.SameAs(expectedActive));
			Assert.That(workspace.RecentFiles.SelectedOpenDocument, Is.SameAs(expectedActive));

			var activeFlags = workspace.Files.Where(f => f.IsActiveDocument).ToList();
			Assert.That(activeFlags, Has.Count.EqualTo(1), "Exactly 1 open FileViewModel may have IsActiveDocument == true.");
			Assert.That(activeFlags[0], Is.SameAs(expectedActive));
		}

		internal static void AssertThreeWayUiState(
			MainWindow mainWin,
			MenuItem windowMenu,
			ListBox openFilesListBox,
			FileViewModel expectedActive)
		{
			var workspace = mainWin.Workspace;
			AssertSingleActiveViewModelState(workspace, expectedActive);
			Assert.That(openFilesListBox.SelectedItem, Is.SameAs(expectedActive));

			EnsureMenuContainersGenerated(windowMenu);
			var menuContainers = workspace.Files
				.Select(file => (MenuItem)windowMenu.ItemContainerGenerator.ContainerFromItem(file))
				.ToList();
			Assert.That(menuContainers, Has.All.Not.Null);
			Assert.That(menuContainers.All(mi => !mi.IsCheckable), Is.True, "Window MenuItems must keep IsCheckable == false.");

			var checkedItems = menuContainers.Where(mi => mi.IsChecked).ToList();
			Assert.That(checkedItems, Has.Count.EqualTo(1), "At most 1 Window MenuItem may be checked at any time.");
			Assert.That(checkedItems[0].DataContext, Is.SameAs(expectedActive));
			Assert.That(checkedItems[0].Header, Is.EqualTo(expectedActive.Title));
		}

		internal static void AssertSelectedListBoxItemUsesActiveHighlightBrush(
			ListBox openFilesListBox,
			FileViewModel expectedSelected)
		{
			openFilesListBox.UpdateLayout();
			var selectedContainer = (ListBoxItem)openFilesListBox.ItemContainerGenerator.ContainerFromItem(expectedSelected);
			Assert.That(selectedContainer, Is.Not.Null);
			Assert.That(selectedContainer.IsSelected, Is.True);
			Assert.That(Selector.GetIsSelectionActive(openFilesListBox), Is.False);

			var itemBorder = WalkVisuals(selectedContainer)
				.OfType<Border>()
				.Single(b => b.Name == "ItemBorder");
			var borderBrushColor = (itemBorder.Background as SolidColorBrush)?.Color;
			Assert.That(borderBrushColor, Is.EqualTo(SystemColors.HighlightColor));
		}

		internal static void EnsureMenuContainersGenerated(MenuItem windowMenu)
		{
			windowMenu.ApplyTemplate();
			if (windowMenu.Template?.FindName("PART_Popup", windowMenu) is Popup popup && popup.Child != null)
			{
				popup.Child.Measure(new Size(1000, 1000));
				popup.Child.Arrange(new Rect(0, 0, 1000, 1000));
				popup.Child.UpdateLayout();
			}
		}

		internal static void CloseWindowMenuPopup(MainWindow mainWin)
		{
			if (mainWin?.FindName("WindowMenu") is MenuItem windowMenu && windowMenu.IsSubmenuOpen)
			{
				windowMenu.IsSubmenuOpen = false;
			}
		}

		internal static void AssertZeroLocalFontColorOverrides(Window window)
		{
			var propsToCheck = new[]
			{
				Control.FontFamilyProperty,
				Control.FontSizeProperty,
				Control.FontWeightProperty,
				Control.FontStyleProperty,
				Control.ForegroundProperty,
				Control.BackgroundProperty,
				Control.BorderBrushProperty,
				TextBlock.FontFamilyProperty,
				TextBlock.FontSizeProperty,
				TextBlock.FontWeightProperty,
				TextBlock.ForegroundProperty,
				TextBlock.BackgroundProperty,
				Border.BackgroundProperty,
				Border.BorderBrushProperty,
				Panel.BackgroundProperty,
			};

			var localOverrides = new List<string>();
			foreach (var vis in WalkVisuals(window))
			{
				var isDirectShellElement =
					ReferenceEquals(vis, window)
					|| (vis is Grid && VisualTreeHelper.GetParent(vis) is ContentPresenter)
					|| (vis is TextBlock && VisualTreeHelper.GetParent(vis) is Grid)
					|| (vis is TextBox && VisualTreeHelper.GetParent(vis) is Grid)
					|| vis is StackPanel
					|| vis is Button;

				if (!isDirectShellElement)
				{
					continue;
				}

				foreach (var dp in propsToCheck)
				{
					var valueSource = DependencyPropertyHelper.GetValueSource(vis, dp);
					if (valueSource.BaseValueSource == BaseValueSource.Local)
					{
						localOverrides.Add($"{window.GetType().Name}->{vis.GetType().Name}.{dp.Name}");
					}
				}
			}

			Assert.That(localOverrides, Is.Empty, () => "Local font/color overrides found: " + string.Join(", ", localOverrides));
		}

		internal sealed class SampleViewModel : ViewModelBase
		{
			private string _name = string.Empty;

			public string Name => _name;

			public bool SetName(string value) => SetProperty(ref _name, value, nameof(Name));
		}

		internal sealed class FakeFileDialogService : IFileDialogService
		{
			public string NextOpenPath { get; set; }

			public string NextSavePath { get; set; }

			public string ShowOpenFileDialog() => NextOpenPath;

			public string ShowSaveFileDialog(string defaultFileName = null, string initialDirectory = null) => NextSavePath;
		}

		internal sealed class FakeDocumentClosePromptService : IDocumentClosePromptService
		{
			public Queue<ClosePromptResult> Responses { get; } = new Queue<ClosePromptResult>();

			public ClosePromptResult PromptSaveBeforeClose(string documentName) =>
				Responses.Count > 0 ? Responses.Dequeue() : ClosePromptResult.Discard;
		}

		internal sealed class FakeAboutDialogService : IAboutDialogService
		{
			public int DialogCount { get; private set; }

			public void ShowAboutDialog() => DialogCount++;
		}
	}
}