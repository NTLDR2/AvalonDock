namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// User choice returned when prompting to save unsaved changes before closing a dirty document.
	/// </summary>
	public enum ClosePromptResult
	{
		/// <summary>
		/// Abort closing the document (and abort closing the window if shutting down).
		/// </summary>
		Cancel = 0,

		/// <summary>
		/// Save the document first and then proceed with closing if the save succeeds.
		/// </summary>
		Save = 1,

		/// <summary>
		/// Discard unsaved changes and close the document immediately.
		/// </summary>
		Discard = 2,
	}
}