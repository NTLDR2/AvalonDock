using System;
using System.IO;
using AvalonDock.Core;
using AvalonDock.Mvvm;
using Caliburn.Micro;

namespace AvalonDockCodeApp.ViewModels
{
	/// <summary>
	/// Root shell ViewModel driving the <c>ToggleDockingManager</c> IDE layout via Caliburn.Micro.
	/// </summary>
	public sealed class ShellViewModel : Screen
	{
		private readonly IDockLayoutService _dockService;
		private readonly SideToggleManager _sideToggle;
		private bool _isPrimarySideBarOpen;
		private bool _isBottomPanelOpen;
		private bool _isSecondarySideBarOpen;

		/// <summary>
		/// Initializes a new instance of the <see cref="ShellViewModel"/> class.
		/// </summary>
		/// <param name="dockService">The MVVM dock layout service.</param>
		/// <param name="sideToggle">The sidebar group toggle manager.</param>
		public ShellViewModel(IDockLayoutService dockService, SideToggleManager sideToggle)
		{
			_dockService = dockService ?? throw new ArgumentNullException(nameof(dockService));
			_sideToggle = sideToggle ?? throw new ArgumentNullException(nameof(sideToggle));

			DisplayName = "AvalonDock Code — Toggle Docking Demo";
			_dockService.AnchorableStateChanged += OnAnchorableStateChanged;

			var folderExplorer = FolderExplorer;
			if (folderExplorer != null)
			{
				folderExplorer.SetOpenFileCallback(OpenFile);

				var defaultPath = Path.GetFullPath(
					Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\.."));
				if (Directory.Exists(defaultPath))
				{
					folderExplorer.LoadFolder(defaultPath);
				}
			}

			var search = _dockService.GetAnchorable<SearchViewModel>();
			if (search != null)
			{
				search.SetOpenFileCallback(OpenFile);
				if (folderExplorer != null)
				{
					search.SetRootPath(folderExplorer.RootPath);
				}
			}

			var sourceControl = _dockService.GetAnchorable<SourceControlViewModel>();
			if (sourceControl != null)
			{
				sourceControl.SetOpenFileCallback(OpenFile);
				if (folderExplorer != null)
				{
					sourceControl.SetRootPath(folderExplorer.RootPath);
				}
			}
		}

		/// <summary>Gets the MVVM layout tree bound to <c>DockLayout</c> on the docking manager.</summary>
		public IRootDock DockLayout => _dockService.Layout;

		/// <summary>Gets the layout service used for layout serialization reconnection.</summary>
		public IDockLayoutService LayoutService => _dockService;

		/// <summary>Gets typed access to the folder explorer toolbox.</summary>
		public FolderExplorerViewModel? FolderExplorer => _dockService.GetAnchorable<FolderExplorerViewModel>();

		/// <summary>Gets or sets a value indicating whether the primary (left) sidebar has an open panel.</summary>
		public bool IsPrimarySideBarOpen
		{
			get => _isPrimarySideBarOpen;
			set => Set(ref _isPrimarySideBarOpen, value);
		}

		/// <summary>Gets or sets a value indicating whether the bottom panel area has an open panel.</summary>
		public bool IsBottomPanelOpen
		{
			get => _isBottomPanelOpen;
			set => Set(ref _isBottomPanelOpen, value);
		}

		/// <summary>Gets or sets a value indicating whether the secondary (right) sidebar has an open panel.</summary>
		public bool IsSecondarySideBarOpen
		{
			get => _isSecondarySideBarOpen;
			set => Set(ref _isSecondarySideBarOpen, value);
		}

		/// <summary>Opens or activates an editor document tab for the specified file path.</summary>
		/// <param name="filePath">Full path of the file to open.</param>
		public void OpenFile(string filePath)
		{
			_dockService.OpenOrActivateDocument(
				e => e.FilePath == filePath,
				() =>
				{
					var tab = new EditorTabViewModel();
					tab.LoadFile(filePath);
					return tab;
				});
		}

		/// <summary>Closes the specified editor document tab.</summary>
		/// <param name="tab">The editor tab to close.</param>
		public void CloseEditor(EditorTabViewModel? tab)
		{
			if (tab != null)
			{
				_dockService.CloseDocument(tab);
			}
		}

		/// <summary>Prompts the user to select a workspace folder and loads it across toolboxes.</summary>
		public void OpenFolder()
		{
			using var dialog = new System.Windows.Forms.FolderBrowserDialog
			{
				Description = "Select a folder to open",
				ShowNewFolderButton = false
			};

			if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
				!string.IsNullOrWhiteSpace(dialog.SelectedPath))
			{
				FolderExplorer?.LoadFolder(dialog.SelectedPath);

				var search = _dockService.GetAnchorable<SearchViewModel>();
				search?.SetRootPath(dialog.SelectedPath);

				var sourceControl = _dockService.GetAnchorable<SourceControlViewModel>();
				sourceControl?.SetRootPath(dialog.SelectedPath);
			}
		}

		/// <summary>Toggles the primary (left) sidebar panels.</summary>
		public void TogglePrimarySideBar()
		{
			_sideToggle.Toggle(ToolboxSide.Left);
			NotifyOfPropertyChange(nameof(IsPrimarySideBarOpen));
		}

		/// <summary>Toggles the bottom panels.</summary>
		public void ToggleBottomPanel()
		{
			_sideToggle.Toggle(ToolboxSide.Bottom);
			NotifyOfPropertyChange(nameof(IsBottomPanelOpen));
		}

		/// <summary>Toggles the secondary (right) sidebar panels.</summary>
		public void ToggleSecondarySideBar()
		{
			_sideToggle.Toggle(ToolboxSide.Right);
			NotifyOfPropertyChange(nameof(IsSecondarySideBarOpen));
		}

		private void OnAnchorableStateChanged(object? sender, EventArgs e)
		{
			IsPrimarySideBarOpen = _dockService.IsSideOpen(ToolboxSide.Left);
			IsBottomPanelOpen = _dockService.IsSideOpen(ToolboxSide.Bottom);
			IsSecondarySideBarOpen = _dockService.IsSideOpen(ToolboxSide.Right);
		}
	}
}