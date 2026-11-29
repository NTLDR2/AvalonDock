using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using AvalonDock.Core;
using AvalonDockCodeApp.Boilerplate;
using Caliburn.Micro;

namespace AvalonDockCodeApp.ViewModels
{
	/// <summary>
	/// Single text match within a searched file.
	/// </summary>
	public sealed class SearchMatch : PropertyChangedBase
	{
		private string _filePath = string.Empty;
		private string _fileName = string.Empty;
		private int _lineNumber;
		private string _lineText = string.Empty;
		private string _prefix = string.Empty;
		private string _matchText = string.Empty;
		private string _suffix = string.Empty;

		/// <summary>Gets or sets the full file path containing the match.</summary>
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

		/// <summary>Gets or sets the 1-based line number.</summary>
		public int LineNumber
		{
			get => _lineNumber;
			set => Set(ref _lineNumber, value);
		}

		/// <summary>Gets or sets the trimmed line text.</summary>
		public string LineText
		{
			get => _lineText;
			set => Set(ref _lineText, value);
		}

		/// <summary>Gets or sets the text preceding the matched span.</summary>
		public string Prefix
		{
			get => _prefix;
			set => Set(ref _prefix, value);
		}

		/// <summary>Gets or sets the matched text span.</summary>
		public string MatchText
		{
			get => _matchText;
			set => Set(ref _matchText, value);
		}

		/// <summary>Gets or sets the text following the matched span.</summary>
		public string Suffix
		{
			get => _suffix;
			set => Set(ref _suffix, value);
		}
	}

	/// <summary>
	/// Group of <see cref="SearchMatch"/> entries belonging to a single file.
	/// </summary>
	public sealed class SearchFileGroup : PropertyChangedBase
	{
		private string _filePath = string.Empty;
		private string _fileName = string.Empty;
		private int _matchCount;
		private bool _isExpanded = true;
		private ObservableCollection<SearchMatch> _matches = new ObservableCollection<SearchMatch>();

		/// <summary>Gets or sets the full file path.</summary>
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

		/// <summary>Gets or sets the number of matches in this file.</summary>
		public int MatchCount
		{
			get => _matchCount;
			set => Set(ref _matchCount, value);
		}

		/// <summary>Gets or sets a value indicating whether the group node is expanded.</summary>
		public bool IsExpanded
		{
			get => _isExpanded;
			set => Set(ref _isExpanded, value);
		}

		/// <summary>Gets or sets the matches found in this file.</summary>
		public ObservableCollection<SearchMatch> Matches
		{
			get => _matches;
			set => Set(ref _matches, value);
		}
	}

	/// <summary>
	/// Workspace text/regex search toolbox screen hosted in <see cref="DockZone.LeftTop"/>.
	/// </summary>
	public sealed class SearchViewModel : ToolboxScreen
	{
		private readonly Dispatcher _dispatcher;
		private CancellationTokenSource _searchCts = new CancellationTokenSource();
		private Action<string>? _openFileCallback;
		private string _rootPath = string.Empty;
		private string _searchText = string.Empty;
		private bool _matchCase;
		private bool _wholeWord;
		private bool _useRegex;
		private string _includeFilter = string.Empty;
		private string _excludeFilter = string.Empty;
		private string _statusText = "Ready";
		private int _totalMatches;
		private int _totalFiles;
		private ObservableCollection<SearchFileGroup> _results = new ObservableCollection<SearchFileGroup>();

		/// <summary>
		/// Initializes a new instance of the <see cref="SearchViewModel"/> class.
		/// </summary>
		public SearchViewModel()
		{
			Id = "Search";
			Title = "Search";
			ToolTipText = "Search (Ctrl+Shift+F)";
			Shortcut = "Ctrl+Shift+F";
			Zone = DockZone.LeftTop;
			Icon = ToolboxIcons.Search;
			_dispatcher = Dispatcher.CurrentDispatcher;
		}

		/// <summary>Gets or sets the active search query string.</summary>
		public string SearchText
		{
			get => _searchText;
			set
			{
				if (Set(ref _searchText, value))
				{
					OnSearchTextChanged(value);
				}
			}
		}

		/// <summary>Gets or sets a value indicating whether matching is case-sensitive.</summary>
		public bool MatchCase
		{
			get => _matchCase;
			set => Set(ref _matchCase, value);
		}

		/// <summary>Gets or sets a value indicating whether whole-word boundaries are enforced.</summary>
		public bool WholeWord
		{
			get => _wholeWord;
			set => Set(ref _wholeWord, value);
		}

		/// <summary>Gets or sets a value indicating whether <see cref="SearchText"/> is evaluated as a regular expression.</summary>
		public bool UseRegex
		{
			get => _useRegex;
			set => Set(ref _useRegex, value);
		}

		/// <summary>Gets or sets the comma-separated file inclusion pattern filter.</summary>
		public string IncludeFilter
		{
			get => _includeFilter;
			set => Set(ref _includeFilter, value);
		}

		/// <summary>Gets or sets the comma-separated directory exclusion filter.</summary>
		public string ExcludeFilter
		{
			get => _excludeFilter;
			set => Set(ref _excludeFilter, value);
		}

		/// <summary>Gets or sets the status summary text.</summary>
		public string StatusText
		{
			get => _statusText;
			set => Set(ref _statusText, value);
		}

		/// <summary>Gets or sets the total number of matches found.</summary>
		public int TotalMatches
		{
			get => _totalMatches;
			set => Set(ref _totalMatches, value);
		}

		/// <summary>Gets or sets the total number of files containing matches.</summary>
		public int TotalFiles
		{
			get => _totalFiles;
			set => Set(ref _totalFiles, value);
		}

		/// <summary>Gets or sets the grouped search results.</summary>
		public ObservableCollection<SearchFileGroup> Results
		{
			get => _results;
			set => Set(ref _results, value);
		}

		/// <summary>Sets the root workspace directory to search within.</summary>
		/// <param name="path">Root directory path.</param>
		public void SetRootPath(string path) => _rootPath = path;

		/// <summary>Sets the callback invoked when a search result match is clicked.</summary>
		/// <param name="callback">Delegate receiving the file path to open.</param>
		public void SetOpenFileCallback(Action<string> callback) => _openFileCallback = callback;

		/// <summary>Executes an asynchronous search across the current workspace folder.</summary>
		/// <returns>A task representing the asynchronous search operation.</returns>
		public async Task SearchAsync()
		{
			_searchCts.Cancel();
			_searchCts.Dispose();
			_searchCts = new CancellationTokenSource();
			var token = _searchCts.Token;

			if (string.IsNullOrWhiteSpace(SearchText) || string.IsNullOrEmpty(_rootPath))
			{
				Results.Clear();
				TotalMatches = 0;
				TotalFiles = 0;
				StatusText = string.IsNullOrEmpty(_rootPath)
					? "No folder open"
					: "Ready";
				return;
			}

			StatusText = "Searching...";
			Results.Clear();
			TotalMatches = 0;
			TotalFiles = 0;

			var searchText = SearchText;
			var matchCase = MatchCase;
			var wholeWord = WholeWord;
			var useRegex = UseRegex;
			var includeFilter = IncludeFilter;
			var excludeFilter = ExcludeFilter;
			var rootPath = _rootPath;

			try
			{
				await Task.Run(
					() =>
					{
						var files = GetSearchableFiles(rootPath, includeFilter, excludeFilter);
						var fileCount = 0;
						var matchCount = 0;

						foreach (var filePath in files)
						{
							if (token.IsCancellationRequested)
							{
								return;
							}

							var matches = SearchFile(filePath, searchText, matchCase, wholeWord, useRegex);
							if (matches.Count > 0)
							{
								fileCount++;
								matchCount += matches.Count;

								var group = new SearchFileGroup
								{
									FilePath = filePath,
									FileName = Path.GetFileName(filePath),
									MatchCount = matches.Count,
									Matches = new ObservableCollection<SearchMatch>(matches)
								};

								_dispatcher.Invoke(() =>
								{
									Results.Add(group);
									TotalFiles = fileCount;
									TotalMatches = matchCount;
								});
							}

							if (matchCount > 5000)
							{
								break;
							}
						}

						_dispatcher.Invoke(() =>
						{
							StatusText = matchCount == 0
								? "No results found"
								: $"{matchCount} results in {fileCount} files";
						});
					},
					token);
			}
			catch (OperationCanceledException)
			{
			}
		}

		/// <summary>Opens the file associated with a clicked <see cref="SearchMatch"/>.</summary>
		/// <param name="match">The clicked search match.</param>
		public void OpenMatch(SearchMatch? match)
		{
			if (match != null)
			{
				_openFileCallback?.Invoke(match.FilePath);
			}
		}

		/// <summary>Clears the active query and resets search results.</summary>
		public void ClearSearch()
		{
			SearchText = string.Empty;
			Results.Clear();
			TotalMatches = 0;
			TotalFiles = 0;
			StatusText = "Ready";
		}

		private static string[] GetSearchableFiles(
			string rootPath, string includeFilter, string excludeFilter)
		{
			var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
			{
				".cs", ".xaml", ".xml", ".json", ".csproj", ".sln",
				".props", ".targets", ".md", ".txt", ".js", ".ts",
				".css", ".html", ".htm", ".py", ".config", ".yml", ".yaml"
			};

			var includePatterns = string.IsNullOrWhiteSpace(includeFilter)
				? Array.Empty<string>()
				: includeFilter.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
					.Select(s => s.Trim())
					.Where(s => s.Length > 0)
					.ToArray();

			var excludeDirs = string.IsNullOrWhiteSpace(excludeFilter)
				? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
					{ "bin", "obj", ".git", ".vs", "node_modules", "packages" }
				: new HashSet<string>(
					excludeFilter.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
						.Select(s => s.Trim())
						.Where(s => s.Length > 0),
					StringComparer.OrdinalIgnoreCase);

			var files = new List<string>();
			CollectFiles(rootPath, extensions, excludeDirs, includePatterns, files);
			return files.ToArray();
		}

		private static void CollectFiles(
			string directory,
			HashSet<string> extensions,
			HashSet<string> excludeDirs,
			string[] includePatterns,
			List<string> result)
		{
			try
			{
				foreach (var file in Directory.EnumerateFiles(directory))
				{
					var ext = Path.GetExtension(file);
					if (!extensions.Contains(ext))
					{
						continue;
					}

					if (includePatterns.Length > 0)
					{
						var matched = false;
						foreach (var incl in includePatterns)
						{
							if (file.EndsWith(incl.TrimStart('*'), StringComparison.OrdinalIgnoreCase))
							{
								matched = true;
								break;
							}
						}

						if (!matched)
						{
							continue;
						}
					}

					result.Add(file);
				}

				foreach (var subDir in Directory.EnumerateDirectories(directory))
				{
					var dirName = Path.GetFileName(subDir);
					if (excludeDirs.Contains(dirName))
					{
						continue;
					}

					CollectFiles(subDir, extensions, excludeDirs, includePatterns, result);
				}
			}
			catch (UnauthorizedAccessException)
			{
			}
			catch (IOException)
			{
			}
		}

		private static List<SearchMatch> SearchFile(
			string filePath, string searchText, bool matchCase, bool wholeWord, bool useRegex)
		{
			var matches = new List<SearchMatch>();
			try
			{
				var info = new FileInfo(filePath);
				if (info.Length > 2 * 1024 * 1024)
				{
					return matches;
				}

				var lines = File.ReadAllLines(filePath);
				Regex? regex = null;
				if (useRegex)
				{
					var options = matchCase ? RegexOptions.None : RegexOptions.IgnoreCase;
					try
					{
						regex = new Regex(searchText, options);
					}
					catch (ArgumentException)
					{
						return matches;
					}
				}

				for (int i = 0; i < lines.Length; i++)
				{
					var line = lines[i];
					var comparison = matchCase
						? StringComparison.Ordinal
						: StringComparison.OrdinalIgnoreCase;

					if (useRegex && regex != null)
					{
						var m = regex.Match(line);
						if (m.Success)
						{
							if (wholeWord && !IsWholeWord(line, m.Index, m.Length))
							{
								continue;
							}

							matches.Add(CreateMatch(filePath, i + 1, line, m.Index, m.Length));
						}
					}
					else
					{
						int idx = line.IndexOf(searchText, comparison);
						if (idx >= 0)
						{
							if (wholeWord && !IsWholeWord(line, idx, searchText.Length))
							{
								continue;
							}

							matches.Add(CreateMatch(filePath, i + 1, line, idx, searchText.Length));
						}
					}

					if (matches.Count >= 100)
					{
						break;
					}
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}

			return matches;
		}

		private static SearchMatch CreateMatch(string filePath, int lineNumber, string line, int matchStart, int matchLength)
		{
			var trimmed = line.TrimStart();
			var offset = line.Length - trimmed.Length;
			var adjStart = Math.Max(0, matchStart - offset);
			var adjLength = Math.Min(matchLength, trimmed.Length - adjStart);

			return new SearchMatch
			{
				FilePath = filePath,
				FileName = Path.GetFileName(filePath),
				LineNumber = lineNumber,
				LineText = trimmed,
				Prefix = adjStart > 0 ? trimmed.Substring(0, adjStart) : string.Empty,
				MatchText = adjLength > 0 ? trimmed.Substring(adjStart, adjLength) : string.Empty,
				Suffix = adjStart + adjLength < trimmed.Length ? trimmed.Substring(adjStart + adjLength) : string.Empty
			};
		}

		private static bool IsWholeWord(string text, int start, int length)
		{
			if (start > 0 && char.IsLetterOrDigit(text[start - 1]))
			{
				return false;
			}

			var end = start + length;
			if (end < text.Length && char.IsLetterOrDigit(text[end]))
			{
				return false;
			}

			return true;
		}

		private void OnSearchTextChanged(string value)
		{
			if (!string.IsNullOrEmpty(value) && value.Length >= 2)
			{
				_ = SearchAsync();
			}
			else if (string.IsNullOrEmpty(value))
			{
				Results.Clear();
				TotalMatches = 0;
				TotalFiles = 0;
				StatusText = "Ready";
			}
		}
	}
}