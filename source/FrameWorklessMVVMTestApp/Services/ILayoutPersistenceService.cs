namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Decouples <see cref="Workspace"/> layout persistence commands from <c>DockingManager</c> view code-behind.
	/// </summary>
	public interface ILayoutPersistenceService
	{
		/// <summary>
		/// Gets a value indicating whether a user-saved layout file currently exists on disk.
		/// </summary>
		bool CanLoadLayout { get; }

		/// <summary>
		/// Gets a value indicating whether an initial startup layout snapshot is available to restore.
		/// </summary>
		bool CanResetLayout { get; }

		/// <summary>
		/// Saves the current docking layout to the user layout file.
		/// </summary>
		void SaveLayout();

		/// <summary>
		/// Loads and applies the user-saved docking layout from disk.
		/// </summary>
		void LoadLayout();

		/// <summary>
		/// Resets the docking layout back to its initial startup arrangement while preserving open documents.
		/// </summary>
		void ResetLayout();

		/// <summary>
		/// Writes a diagnostic dump of the current <c>LayoutRoot</c> hierarchy to <see cref="System.Diagnostics.Trace"/>.
		/// </summary>
		void DumpLayoutToTrace();
	}
}