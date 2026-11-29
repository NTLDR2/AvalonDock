namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Base ViewModel for anchorable tool windows.
	/// </summary>
	/// <remarks>
	/// Defaults to <see cref="CanHide"/> = <see langword="true"/> and <see cref="CanClose"/> = <see langword="false"/>
	/// (matching <c>LayoutAnchorable</c>'s v5 defaults) so clicking the header <c>X</c> button hides the tool into
	/// <c>LayoutRoot.Hidden</c> rather than permanently destroying it.
	/// </remarks>
	public abstract class ToolViewModel : PaneViewModel
	{
		private bool _isVisible = true;
		private bool _canHide = true;
		private bool _canClose;

		/// <summary>
		/// Initializes a new instance of the <see cref="ToolViewModel"/> class.
		/// </summary>
		/// <param name="name">The display name of the tool window.</param>
		protected ToolViewModel(string name)
		{
			Name = name;
			Title = name;
		}

		/// <summary>
		/// Gets the tool name.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// Gets or sets a value indicating whether the tool window is visible.
		/// </summary>
		public bool IsVisible
		{
			get => _isVisible;
			set => SetProperty(ref _isVisible, value);
		}

		/// <summary>
		/// Gets or sets a value indicating whether the user can hide this tool pane into <c>LayoutRoot.Hidden</c>.
		/// </summary>
		public bool CanHide
		{
			get => _canHide;
			set => SetProperty(ref _canHide, value);
		}

		/// <summary>
		/// Gets or sets a value indicating whether closing permanently removes this tool pane instead of hiding it.
		/// </summary>
		public bool CanClose
		{
			get => _canClose;
			set => SetProperty(ref _canClose, value);
		}
	}
}