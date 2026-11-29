using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using AvalonDock.Core;
using AvalonDockCodeApp.Boilerplate;
using Caliburn.Micro;

namespace AvalonDockCodeApp.ViewModels
{
	/// <summary>
	/// Git working-tree or index change classification.
	/// </summary>
	public enum FileChangeKind
	{
		Modified,
		Added,
		Deleted,
		Untracked,
		Renamed
	}

	/// <summary>
	/// Represents a staged or unstaged Git file change in <see cref="SourceControlViewModel"/>.
	/// </summary>
	public sealed class ChangeItem : PropertyChangedBase
	{
		private string _filePath = string.Empty;
		private string _fileName = string.Empty;
		private FileChangeKind _kind;
		private bool _isStaged;

		/// <summary>Gets or sets the full path to the changed file.</summary>
		public string FilePath
		{
			get => _filePath;
			set => Set(ref _filePath, value);
		}

		/// <summary>Gets or sets the short file name.</summary>
		public string FileName
		{
			get => _fileName;
			set => Set(ref _fileName, value);
		}

		/// <summary>Gets or sets the change classification.</summary>
		public FileChangeKind Kind
		{
			get => _kind;
			set
			{
				if (Set(ref _kind, value))
				{
					NotifyOfPropertyChange(nameof(KindLabel));
				}
			}
		}

		/// <summary>Gets or sets a value indicating whether the change is staged in the Git index.</summary>
		public bool IsStaged
		{
			get => _isStaged;
			set => Set(ref _isStaged, value);
		}

		/// <summary>Gets the single-letter Git status badge for <see cref="Kind"/>.</summary>
		public string KindLabel => Kind switch
		{
			FileChangeKind.Modified => "M",
			FileChangeKind.Added => "A",
			FileChangeKind.Deleted => "D",
			FileChangeKind.Untracked => "U",
			FileChangeKind.Renamed => "R",
			_ => "?"
		};
	}

	/// <summary>
	/// Git source-control toolbox screen hosted in <see cref="DockZone.LeftBottom"/>.
	/// </summary>
	public sealed class SourceControlViewModel : ToolboxScreen
	{
		private Action<string>? _openFileCallback;
		private string _rootPath = string.Empty;
		private string _status = "Not a git repository";
		private string _branchName = string.Empty;
		private string _commitMessage = string.Empty;
		private ObservableCollection<ChangeItem> _stagedChanges = new ObservableCollection<ChangeItem>();
		private ObservableCollection<ChangeItem> _unstagedChanges = new ObservableCollection<ChangeItem>();
		private bool _isGitRepo;

		/// <summary>
		/// Initializes a new instance of the <see cref="SourceControlViewModel"/> class.
		/// </summary>
		public SourceControlViewModel()
		{
			Id = "Git";
			Title = "Source Control";
			ToolTipText = "Source Control (Ctrl+Shift+G)";
			Shortcut = "Ctrl+Shift+G";
			Zone = DockZone.LeftBottom;
			Icon = ToolboxIcons.Git;
		}

		/// <summary>Gets or sets the human-readable repository status line.</summary>
		public string Status
		{
			get => _status;
			set => Set(ref _status, value);
		}

		/// <summary>Gets or sets the active Git branch name.</summary>
		public string BranchName
		{
			get => _branchName;
			set => Set(ref _branchName, value);
		}

		/// <summary>Gets or sets the commit message input text.</summary>
		public string CommitMessage
		{
			get => _commitMessage;
			set => Set(ref _commitMessage, value);
		}

		/// <summary>Gets or sets the staged Git index changes.</summary>
		public ObservableCollection<ChangeItem> StagedChanges
		{
			get => _stagedChanges;
			set => Set(ref _stagedChanges, value);
		}

		/// <summary>Gets or sets the unstaged working-tree changes.</summary>
		public ObservableCollection<ChangeItem> UnstagedChanges
		{
			get => _unstagedChanges;
			set => Set(ref _unstagedChanges, value);
		}

		/// <summary>Gets or sets a value indicating whether the active folder is inside a Git repository.</summary>
		public bool IsGitRepo
		{
			get => _isGitRepo;
			set => Set(ref _isGitRepo, value);
		}

		/// <summary>Sets the workspace root directory and refreshes Git status.</summary>
		/// <param name="path">Workspace directory path.</param>
		public void SetRootPath(string path)
		{
			_rootPath = path;
			RefreshGitStatus();
		}

		/// <summary>Sets the callback invoked when a changed file item is clicked.</summary>
		/// <param name="callback">Delegate receiving the full file path.</param>
		public void SetOpenFileCallback(Action<string> callback) => _openFileCallback = callback;

		/// <summary>Refreshes branch and working-tree change lists via <c>git status</c>.</summary>
		public void RefreshGitStatus()
		{
			StagedChanges.Clear();
			UnstagedChanges.Clear();

			if (string.IsNullOrEmpty(_rootPath) || !Directory.Exists(_rootPath))
			{
				IsGitRepo = false;
				Status = "No folder open";
				BranchName = string.Empty;
				return;
			}

			var gitDir = FindGitRoot(_rootPath);
			if (gitDir == null)
			{
				IsGitRepo = false;
				Status = "Not a git repository";
				BranchName = string.Empty;
				return;
			}

			IsGitRepo = true;
			BranchName = GetCurrentBranch(gitDir);

			var changes = GetGitStatus(gitDir);
			foreach (var change in changes)
			{
				if (change.IsStaged)
				{
					StagedChanges.Add(change);
				}
				else
				{
					UnstagedChanges.Add(change);
				}
			}

			Status = StagedChanges.Count == 0 && UnstagedChanges.Count == 0
				? "No changes"
				: $"{StagedChanges.Count} staged, {UnstagedChanges.Count} changes";
		}

		/// <summary>Stages a single file in the Git index.</summary>
		/// <param name="item">The file change item to stage.</param>
		public void StageFile(ChangeItem? item)
		{
			if (item == null || string.IsNullOrEmpty(_rootPath))
			{
				return;
			}

			var gitDir = FindGitRoot(_rootPath);
			if (gitDir == null)
			{
				return;
			}

			RunGit(gitDir, $"add \"{item.FilePath}\"");
			RefreshGitStatus();
		}

		/// <summary>Unstages a single file from the Git index.</summary>
		/// <param name="item">The file change item to unstage.</param>
		public void UnstageFile(ChangeItem? item)
		{
			if (item == null || string.IsNullOrEmpty(_rootPath))
			{
				return;
			}

			var gitDir = FindGitRoot(_rootPath);
			if (gitDir == null)
			{
				return;
			}

			RunGit(gitDir, $"reset HEAD \"{item.FilePath}\"");
			RefreshGitStatus();
		}

		/// <summary>Stages all working-tree changes.</summary>
		public void StageAll()
		{
			if (string.IsNullOrEmpty(_rootPath))
			{
				return;
			}

			var gitDir = FindGitRoot(_rootPath);
			if (gitDir == null)
			{
				return;
			}

			RunGit(gitDir, "add -A");
			RefreshGitStatus();
		}

		/// <summary>Unstages all staged changes.</summary>
		public void UnstageAll()
		{
			if (string.IsNullOrEmpty(_rootPath))
			{
				return;
			}

			var gitDir = FindGitRoot(_rootPath);
			if (gitDir == null)
			{
				return;
			}

			RunGit(gitDir, "reset HEAD");
			RefreshGitStatus();
		}

		/// <summary>Commits currently staged changes using <see cref="CommitMessage"/>.</summary>
		public void Commit()
		{
			if (string.IsNullOrWhiteSpace(CommitMessage) || StagedChanges.Count == 0)
			{
				return;
			}

			var gitDir = FindGitRoot(_rootPath);
			if (gitDir == null)
			{
				return;
			}

			RunGit(gitDir, $"commit -m \"{CommitMessage.Replace("\"", "\\\"")}\"");
			CommitMessage = string.Empty;
			RefreshGitStatus();
		}

		/// <summary>Opens the file associated with a clicked <see cref="ChangeItem"/>.</summary>
		/// <param name="item">The clicked change item.</param>
		public void OpenFile(ChangeItem? item)
		{
			if (item != null)
			{
				_openFileCallback?.Invoke(item.FilePath);
			}
		}

		private static string? FindGitRoot(string path)
		{
			var dir = new DirectoryInfo(path);
			while (dir != null)
			{
				if (Directory.Exists(Path.Combine(dir.FullName, ".git")))
				{
					return dir.FullName;
				}

				dir = dir.Parent;
			}

			return null;
		}

		private static string GetCurrentBranch(string gitRoot)
		{
			var result = RunGit(gitRoot, "rev-parse --abbrev-ref HEAD");
			return result.Trim();
		}

		private static List<ChangeItem> GetGitStatus(string gitRoot)
		{
			var output = RunGit(gitRoot, "status --porcelain=v1");
			var items = new List<ChangeItem>();

			foreach (var line in output.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
			{
				if (line.Length < 4)
				{
					continue;
				}

				var indexStatus = line[0];
				var workTreeStatus = line[1];
				var filePath = line.Substring(3).Trim().Trim('"');

				var fullPath = Path.Combine(gitRoot, filePath.Replace('/', Path.DirectorySeparatorChar));
				var fileName = Path.GetFileName(filePath);

				if (indexStatus != ' ' && indexStatus != '?')
				{
					items.Add(new ChangeItem
					{
						FilePath = fullPath,
						FileName = fileName,
						Kind = ParseStatusChar(indexStatus),
						IsStaged = true
					});
				}

				if (workTreeStatus != ' ')
				{
					items.Add(new ChangeItem
					{
						FilePath = fullPath,
						FileName = fileName,
						Kind = workTreeStatus == '?' ? FileChangeKind.Untracked : ParseStatusChar(workTreeStatus),
						IsStaged = false
					});
				}
			}

			return items;
		}

		private static FileChangeKind ParseStatusChar(char c) => c switch
		{
			'M' => FileChangeKind.Modified,
			'A' => FileChangeKind.Added,
			'D' => FileChangeKind.Deleted,
			'R' => FileChangeKind.Renamed,
			_ => FileChangeKind.Modified
		};

		private static string RunGit(string workingDir, string args)
		{
			try
			{
				using var process = new Process
				{
					StartInfo = new ProcessStartInfo
					{
						FileName = "git",
						Arguments = args,
						WorkingDirectory = workingDir,
						UseShellExecute = false,
						RedirectStandardOutput = true,
						RedirectStandardError = true,
						CreateNoWindow = true
					}
				};
				process.Start();
				var output = process.StandardOutput.ReadToEnd();
				process.WaitForExit(5000);
				return output;
			}
			catch
			{
				return string.Empty;
			}
		}
	}
}