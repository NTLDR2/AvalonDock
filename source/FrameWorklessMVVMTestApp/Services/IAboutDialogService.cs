namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Decouples <see cref="Workspace.ShowAboutCommand"/> from direct <c>Window.ShowDialog()</c> calls.
	/// </summary>
	public interface IAboutDialogService
	{
		/// <summary>
		/// Displays the modal <c>What's This App About...</c> dialog.
		/// </summary>
		void ShowAboutDialog();
	}
}