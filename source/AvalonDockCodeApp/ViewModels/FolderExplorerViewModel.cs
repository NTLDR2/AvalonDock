using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using AvalonDock.Core;
using AvalonDockCodeApp.Boilerplate;
using Caliburn.Micro;

namespace AvalonDockCodeApp.ViewModels
{
	/// <summary>
	/// Tree node representing a folder or file inside <see cref="FolderExplorerViewModel"/>.
	/// </summary>
	public sealed class FileTreeItem : PropertyChangedBase
	{
		private string _name = string.Empty;
		private string _fullPath = string.Empty;
		private bool _isDirectory;
		private bool _isExpanded;
		private ObservableCollection<FileTreeItem> _children = new ObservableCollection<FileTreeItem>();

		/// <summary>Gets or sets the display file/folder name.</summary>
		public string Name
		{
			get => _name;
			set => Set(ref _name, value);
		}

		/// <summary>Gets or sets the full filesystem path.</summary>
		public string FullPath
		{
			get => _fullPath;
			set => Set(ref _fullPath, value);
		}

		/// <summary>Gets or sets a value indicating whether this node represents a directory.</summary>
		public bool IsDirectory
		{
			get => _isDirectory;
			set => Set(ref _isDirectory, value);
		}

		/// <summary>Gets or sets a value indicating whether this folder node is expanded.</summary>
		public bool IsExpanded
		{
			get => _isExpanded;
			set => Set(ref _isExpanded, value);
		}

		/// <summary>Gets or sets the child nodes of this directory.</summary>
		public ObservableCollection<FileTreeItem> Children
		{
			get => _children;
			set => Set(ref _children, value);
		}

		/// <summary>Lazily populates <see cref="Children"/> when a directory node is expanded.</summary>
		public void LoadChildren()
		{
			if (!IsDirectory || Children.Count > 0)
			{
				return;
			}

			try
			{
				foreach (var dir in Directory.GetDirectories(FullPath).OrderBy(d => Path.GetFileName(d)))
				{
					Children.Add(
						new FileTreeItem
						{
							Name = Path.GetFileName(dir),
							FullPath = dir,
							IsDirectory = true
						});
				}

				foreach (var file in Directory.GetFiles(FullPath).OrderBy(f => Path.GetFileName(f)))
				{
					Children.Add(
						new FileTreeItem
						{
							Name = Path.GetFileName(file),
							FullPath = file,
							IsDirectory = false
						});
				}
			}
			catch (UnauthorizedAccessException)
			{
			}
			catch (IOException)
			{
			}
		}
	}

	/// <summary>
	/// Folder explorer toolbox screen hosted in <see cref="DockZone.LeftTop"/>.
	/// </summary>
	public sealed class FolderExplorerViewModel : ToolboxScreen
	{
		private Action<string> _openFileCallback = _ => { };
		private string _rootPath = string.Empty;
		private ObservableCollection<FileTreeItem> _rootItems = new ObservableCollection<FileTreeItem>();
		private FileTreeItem? _selectedItem;

		/// <summary>
		/// Initializes a new instance of the <see cref="FolderExplorerViewModel"/> class.
		/// </summary>
		public FolderExplorerViewModel()
		{
			Id = "Explorer";
			Title = "Explorer";
			ToolTipText = "Explorer (Ctrl+Shift+E)";
			Shortcut = "Ctrl+Shift+E";
			Zone = DockZone.LeftTop;
			Icon = ToolboxIcons.Explorer;
		}

		/// <summary>Gets or sets the root folder path currently loaded.</summary>
		public string RootPath
		{
			get => _rootPath;
			set => Set(ref _rootPath, value);
		}

		/// <summary>Gets or sets the top-level folder tree items.</summary>
		public ObservableCollection<FileTreeItem> RootItems
		{
			get => _rootItems;
			set => Set(ref _rootItems, value);
		}

		/// <summary>Gets or sets the currently selected tree item.</summary>
		public FileTreeItem? SelectedItem
		{
			get => _selectedItem;
			set => Set(ref _selectedItem, value);
		}

		/// <summary>Sets the callback invoked when a file node is opened.</summary>
		/// <param name="callback">Delegate receiving the full file path.</param>
		public void SetOpenFileCallback(Action<string> callback)
		{
			_openFileCallback = callback ?? (_ => { });
		}

		/// <summary>Loads the directory hierarchy rooted at <paramref name="path"/>.</summary>
		/// <param name="path">Directory path to load.</param>
		public void LoadFolder(string path)
		{
			RootPath = path;
			RootItems.Clear();

			if (!Directory.Exists(path))
			{
				return;
			}

			var root = new FileTreeItem
			{
				Name = Path.GetFileName(path),
				FullPath = path,
				IsDirectory = true,
				IsExpanded = true
			};
			root.LoadChildren();
			RootItems.Add(root);
		}

		/// <summary>Opens the specified file item in the editor document area.</summary>
		/// <param name="item">The file tree item to open.</param>
		public void OpenFile(FileTreeItem? item)
		{
			if (item is { IsDirectory: false })
			{
				_openFileCallback(item.FullPath);
			}
		}

		/// <summary>Expands a directory tree item by loading its immediate children.</summary>
		/// <param name="item">The folder item to expand.</param>
		public void ExpandItem(FileTreeItem? item)
		{
			item?.LoadChildren();
		}
	}
}