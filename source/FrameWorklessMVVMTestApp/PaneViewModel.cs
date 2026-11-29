using System.Windows.Media;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Base ViewModel for dockable document and tool panes.
	/// </summary>
	/// <remarks>
	/// Intentionally omits <c>IsSelected</c> and <c>IsActive</c> style-bound properties: in AvalonDock v5,
	/// <c>LayoutItem.SetDefaultBindings()</c> assigns <c>IsSelected</c> and <c>IsActive</c> as local dependency property
	/// values (<c>BaseValueSource.Local</c>), which shadow two-way <c>Style</c> setters. Active document tracking
	/// is instead driven through <c>DockingManager.ActiveContent</c> + <see cref="Converters.ActiveDocumentConverter"/>.
	/// </remarks>
	public abstract class PaneViewModel : ViewModelBase
	{
		private string _title;
		private string _contentId;

		/// <summary>
		/// Initializes a new instance of the <see cref="PaneViewModel"/> class.
		/// </summary>
		protected PaneViewModel()
		{
		}

		/// <summary>
		/// Gets or sets the display title of the pane.
		/// </summary>
		public string Title
		{
			get => _title;
			set => SetProperty(ref _title, value);
		}

		/// <summary>
		/// Gets or sets the icon displayed in the pane header.
		/// </summary>
		public ImageSource IconSource { get; protected set; }

		/// <summary>
		/// Gets or sets the unique serialization identifier of the pane.
		/// </summary>
		public string ContentId
		{
			get => _contentId;
			set => SetProperty(ref _contentId, value);
		}
	}
}