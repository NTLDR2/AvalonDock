using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using AvalonDockCodeApp.Boilerplate;

namespace AvalonDockCodeApp.ViewModels
{
	/// <summary>
	/// Document screen representing an open text/code file in the editor area.
	/// </summary>
	public sealed class EditorTabViewModel : DocumentScreen
	{
		private string _filePath = string.Empty;
		private string _content = string.Empty;
		private string _syntaxHighlighting = "Text";
		private ImageSource? _iconSource;

		/// <summary>Gets or sets the full file path displayed in the editor header bar.</summary>
		public string FilePath
		{
			get => _filePath;
			set => Set(ref _filePath, value);
		}

		/// <summary>Gets or sets the text content loaded from disk.</summary>
		public string Content
		{
			get => _content;
			set => Set(ref _content, value);
		}

		/// <summary>Gets or sets the AvalonEdit syntax highlighting definition name.</summary>
		public string SyntaxHighlighting
		{
			get => _syntaxHighlighting;
			set => Set(ref _syntaxHighlighting, value);
		}

		/// <summary>Gets or sets the file-extension icon displayed in the document tab header.</summary>
		public ImageSource? IconSource
		{
			get => _iconSource;
			set => Set(ref _iconSource, value);
		}

		/// <summary>Gets the serialization content identifier (aliases <see cref="DockableScreen.Id"/>).</summary>
		public string ContentId => Id;

		/// <summary>Loads file metadata and text content from <paramref name="path"/>.</summary>
		/// <param name="path">Full path to the file on disk.</param>
		public void LoadFile(string path)
		{
			FilePath = path;
			Title = Path.GetFileName(path);
			Id = path;
			ToolTip = path;
			IconSource = FileIconHelper.GetIconForExtension(Path.GetExtension(path));
			SyntaxHighlighting = GetHighlightingForExtension(Path.GetExtension(path));

			try
			{
				if (IsBinaryFile(path))
				{
					Content = $"[Binary file — {new FileInfo(path).Length:N0} bytes]";
				}
				else
				{
					Content = File.ReadAllText(path);
				}

				IsModified = false;
			}
			catch (Exception ex)
			{
				Content = $"Error loading file: {ex.Message}";
			}
		}

		private static bool IsBinaryFile(string path)
		{
			try
			{
				var buffer = new byte[8192];
				using var stream = File.OpenRead(path);
				var bytesRead = stream.Read(buffer, 0, buffer.Length);
				for (int i = 0; i < bytesRead; i++)
				{
					if (buffer[i] == 0)
					{
						return true;
					}
				}

				return false;
			}
			catch
			{
				return false;
			}
		}

		private static string GetHighlightingForExtension(string ext)
		{
			return ext.ToLowerInvariant() switch
			{
				".cs" => "C#",
				".xml" or ".xaml" or ".csproj" or ".sln" or ".config" or ".props" => "XML",
				".js" => "JavaScript",
				".html" or ".htm" => "HTML",
				".css" => "CSS",
				".json" => "JSON",
				".py" => "Python",
				".md" => "MarkDown",
				".sql" => "TSQL",
				".cpp" or ".c" or ".h" => "C++",
				_ => "Text"
			};
		}
	}

	/// <summary>
	/// Provides frozen file-extension icons as <see cref="DrawingImage"/> instances for tab headers.
	/// </summary>
	public static class FileIconHelper
	{
		/// <summary>Creates a frozen <see cref="ImageSource"/> glyph for a file extension.</summary>
		/// <param name="ext">The file extension (including leading dot).</param>
		/// <returns>A frozen <see cref="ImageSource"/>.</returns>
		public static ImageSource? GetIconForExtension(string ext)
		{
			var color = GetColorForExtension(ext);
			var glyph = GetGlyphForExtension(ext);
			return CreateTextIcon(glyph, color);
		}

		private static ImageSource CreateTextIcon(string text, Color color)
		{
			var brush = new SolidColorBrush(color);
			brush.Freeze();

			var formatted = new FormattedText(
				text,
				CultureInfo.InvariantCulture,
				FlowDirection.LeftToRight,
				new Typeface("Segoe MDL2 Assets"),
				12,
				brush,
				1.0);

			var geometry = formatted.BuildGeometry(new Point(0, 0));
			geometry.Freeze();

			var drawing = new GeometryDrawing(brush, null, geometry);
			drawing.Freeze();

			var image = new DrawingImage(drawing);
			image.Freeze();
			return image;
		}

		private static string GetGlyphForExtension(string ext)
		{
			return ext.ToLowerInvariant() switch
			{
				".cs" => "\uE943",
				".xaml" or ".xml" => "\uE9D5",
				".json" => "\uE9D5",
				".csproj" or ".sln" or ".props" => "\uE90F",
				".md" => "\uE8A5",
				".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".ico" => "\uEB9F",
				_ => "\uE8A5"
			};
		}

		private static Color GetColorForExtension(string ext)
		{
			return ext.ToLowerInvariant() switch
			{
				".cs" => Color.FromRgb(0x6A, 0x9F, 0x55),
				".xaml" => Color.FromRgb(0x56, 0x9C, 0xD6),
				".xml" or ".config" => Color.FromRgb(0xD4, 0x9C, 0x56),
				".json" => Color.FromRgb(0xCE, 0x91, 0x78),
				".csproj" or ".sln" or ".props" => Color.FromRgb(0xB8, 0x86, 0xDB),
				".md" => Color.FromRgb(0x56, 0x9C, 0xD6),
				".js" => Color.FromRgb(0xDC, 0xDC, 0x8B),
				".css" => Color.FromRgb(0x56, 0x9C, 0xD6),
				".html" or ".htm" => Color.FromRgb(0xD4, 0x6B, 0x56),
				_ => Color.FromRgb(0xCC, 0xCC, 0xCC)
			};
		}
	}
}