namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Decouples ViewModels from modal UI dialogs when closing modified documents.
	/// </summary>
	public interface IDocumentClosePromptService
	{
		/// <summary>
		/// Prompts the user whether to save, discard, or cancel closing a modified document.
		/// </summary>
		/// <param name="documentName">The display name of the modified document.</param>
		/// <returns>The user's <see cref="ClosePromptResult"/> decision.</returns>
		ClosePromptResult PromptSaveBeforeClose(string documentName);
	}
}