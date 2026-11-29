namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Pure-BCL ViewModel presenting the architectural summary shown in <c>Help -&gt; What's This App About...</c>.
	/// </summary>
	public sealed class AboutViewModel : ViewModelBase
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="AboutViewModel"/> class.
		/// </summary>
		public AboutViewModel()
		{
			WindowTitle = "What's This App About — FrameWorklessMVVMTestApp";
			AboutTitle = "FrameWorklessMVVMTestApp — Pure-BCL Frameworkless AvalonDock v5 Reference";
			AboutText =
				"FrameWorklessMVVMTestApp is the 100% frameworkless MVVM reference sample for AvalonDock 5.1.0 on WPF (.NET Framework 4.8). Originating from Josh Smith's 2009 MSDN MVVM pattern and Adolfo Marinucci's AvalonDock 2.0 rewrite, it uses raw .NET BCL types (INotifyPropertyChanged, ICommand, and ObservableCollection<T>) with zero third-party MVVM frameworks—no Caliburn.Micro, no CommunityToolkit.Mvvm, and no AvalonDock.Mvvm.\r\n\r\n" +
				"CAUTION — For Bold Frameworkless Engineers Only\r\n" +
				"Going frameworkless means owning all low-level docking synchronization yourself and is ONLY for bold software engineers who dare to go frameworkless (or when circumventing Caliburn.Micro to solve a peculiar AvalonDock/WPF edge case).\r\n\r\n" +
				"Six Core AvalonDock v5 Concepts Demonstrated\r\n" +
				"• Collection-Driven Docking: DocumentsSource and AnchorablesSource bind directly to Workspace.Files and Workspace.Tools (FileStatsViewModel and RecentFilesToolViewModel).\r\n" +
				"• ViewModel-to-View Resolution: PanesTemplateSelector resolves views per ViewModel type across docked, floating, and DetachedAnchorableWindow hosts.\r\n" +
				"• Container Metadata Bridging: PanesStyleSelector maps Model.* metadata onto LayoutDocumentItem and LayoutAnchorableItem with CanClose = false on tools.\r\n" +
				"• Three-Way Active Tab Sync: ActiveDocumentConverter and DocumentActivationSynchronizer keep AvalonDock tabs, the active-blue Open Documents list (double-click to switch), and the dynamic 0..N Window menu (at most 1 checkmark) in lockstep.\r\n" +
				"• Layout Routing & Pure-WPF Sync: LayoutInitializer routes tools into named panes, while DocumentCloseSynchronizer and AnchorableVisibilitySynchronizer handle closes and detached/hidden visibility.\r\n" +
				"• Persistence & 18 Themes: WpfLayoutPersistenceService saves, restores, and resets XML layouts in %LOCALAPPDATA%, paired with all 18 built-in themes (VS 2010 default).\r\n\r\n" +
				"Mode B vs. Mode A Note\r\n" +
				"FrameWorklessMVVMTestApp demonstrates Mode B (direct DocumentsSource + AnchorablesSource); for service-driven apps, use AvalonDock.Mvvm Mode A (DockLayout + IDockLayoutService).";
		}

		/// <summary>
		/// Gets the dialog window caption.
		/// </summary>
		public string WindowTitle { get; }

		/// <summary>
		/// Gets the heading displayed above the summary body.
		/// </summary>
		public string AboutTitle { get; }

		/// <summary>
		/// Gets the architectural summary text (kept strictly under 300 words).
		/// </summary>
		public string AboutText { get; }
	}
}