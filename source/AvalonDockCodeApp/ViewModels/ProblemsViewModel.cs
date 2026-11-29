using AvalonDock.Core;
using AvalonDockCodeApp.Boilerplate;

namespace AvalonDockCodeApp.ViewModels
{
	/// <summary>
	/// Problems panel toolbox screen hosted in <see cref="DockZone.BottomLeft"/>.
	/// </summary>
	public sealed class ProblemsViewModel : ToolboxScreen
	{
		private string _status = "No problems detected";

		/// <summary>
		/// Initializes a new instance of the <see cref="ProblemsViewModel"/> class.
		/// </summary>
		public ProblemsViewModel()
		{
			Id = "Problems";
			Title = "Problems";
			ToolTipText = "Problems (Ctrl+Shift+M)";
			Shortcut = "Ctrl+Shift+M";
			Zone = DockZone.BottomLeft;
			Icon = ToolboxIcons.Problems;
		}

		/// <summary>Gets or sets the status summary message.</summary>
		public string Status
		{
			get => _status;
			set => Set(ref _status, value);
		}
	}
}