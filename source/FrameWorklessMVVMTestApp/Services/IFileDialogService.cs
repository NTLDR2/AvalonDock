namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Decouples ViewModels from OS open/save file dialogs for headless testability.
	/// </summary>
	public interface IFileDialogService
	{
		/// <summary>
		/// Displays an open-file dialog and returns the selected full file path, or <see langword="null"/> if cancelled.
		/// </summary>
		/// <returns>The selected full file path, or <see langword="null"/>.</returns>
		string ShowOpenFileDialog();

		/// <summary>
		/// Displays a save-file dialog and returns the selected full file path, or <see langword="null"/> if cancelled.
		/// </summary>
		/// <param name="defaultFileName">Optional initial file name suggestion.</param>
		/// <param name="initialDirectory">Optional initial directory path.</param>
		/// <returns>The selected full file path, or <see langword="null"/>.</returns>
		string ShowSaveFileDialog(string defaultFileName = null, string initialDirectory = null);
	}
}