// BOILERPLATE - exists only because no Caliburn.Micro <-> AvalonDock base class library ships today.
// Sample-internal; not a supported API. Planned Phase 3 BCL (ROADMAP.md) will replace this folder.
namespace AvalonDockCodeApp.Boilerplate
{
	/// <summary>
	/// Base class for screens hosted as AvalonDock documents in the tabbed editor area.
	/// </summary>
	public abstract class DocumentScreen : DockableScreen
	{
		private string _toolTip = string.Empty;

		/// <summary>
		/// Gets or sets the document tab tooltip text.
		/// </summary>
		public string ToolTip
		{
			get => _toolTip;
			set => Set(ref _toolTip, value ?? string.Empty);
		}
	}
}