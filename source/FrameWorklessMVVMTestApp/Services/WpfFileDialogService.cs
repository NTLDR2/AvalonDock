using System.IO;
using Microsoft.Win32;

namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// WPF implementation of <see cref="IFileDialogService"/> wrapping <see cref="OpenFileDialog"/> and <see cref="SaveFileDialog"/>.
	/// </summary>
	public sealed class WpfFileDialogService : IFileDialogService
	{
		private const string DefaultFilter =
			"Text & Source Files (*.txt;*.md;*.cs;*.xaml;*.xml)|*.txt;*.md;*.cs;*.xaml;*.xml|All Files (*.*)|*.*";

		/// <inheritdoc/>
		public string ShowOpenFileDialog()
		{
			var dialog = new OpenFileDialog
			{
				CheckFileExists = true,
				RestoreDirectory = true,
				Filter = DefaultFilter,
			};

			return dialog.ShowDialog().GetValueOrDefault() ? dialog.FileName : null;
		}

		/// <inheritdoc/>
		public string ShowSaveFileDialog(string defaultFileName = null, string initialDirectory = null)
		{
			var dialog = new SaveFileDialog
			{
				OverwritePrompt = true,
				RestoreDirectory = true,
				Filter = DefaultFilter,
			};

			if (!string.IsNullOrWhiteSpace(defaultFileName))
			{
				dialog.FileName = defaultFileName;
			}

			if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
			{
				dialog.InitialDirectory = initialDirectory;
			}

			return dialog.ShowDialog().GetValueOrDefault() ? dialog.FileName : null;
		}
	}
}