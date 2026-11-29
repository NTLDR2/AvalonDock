using System.Windows;
using System.Windows.Controls;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Selects the content <see cref="DataTemplate"/> rendered for each dockable ViewModel type via
	/// <c>DockingManager.LayoutItemTemplateSelector</c>.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Unlike <c>DockingManager.LayoutItemTemplate</c> (whose <c>DataContext</c> is the inner <c>LayoutItem.View</c>
	/// <see cref="ContentPresenter"/> in non-Generic themes when an outer presenter re-applies <c>ContentTemplate</c>,
	/// but is the ViewModel inside <c>DetachedAnchorableWindow</c>), a <see cref="DataTemplateSelector"/> receives
	/// <c>item = LayoutItem.View</c> on that outer presenter, returns <see langword="null"/>, and is then invoked a
	/// second time by <c>LayoutItem.View</c> itself with <c>item = ViewModel</c> and <c>DataContext = ViewModel</c>
	/// across docked panes, floating windows, and standalone <c>DetachedAnchorableWindow</c>s.
	/// </para>
	/// <para>
	/// As a zero-selector alternative, applications can also leave both <c>LayoutItemTemplate</c> and
	/// <c>LayoutItemTemplateSelector</c> unset and declare implicit <c>&lt;DataTemplate DataType="{x:Type ...}"&gt;</c>
	/// entries in <c>DockingManager.Resources</c> or <c>Window.Resources</c>.
	/// </para>
	/// </remarks>
	public class PanesTemplateSelector : DataTemplateSelector
	{
		/// <summary>
		/// Gets or sets the template used for <see cref="FileViewModel"/> documents.
		/// </summary>
		public DataTemplate FileViewTemplate { get; set; }

		/// <summary>
		/// Gets or sets the template used for the <see cref="FileStatsViewModel"/> tool pane.
		/// </summary>
		public DataTemplate FileStatsViewTemplate { get; set; }

		/// <summary>
		/// Gets or sets the template used for the <see cref="RecentFilesToolViewModel"/> tool pane.
		/// </summary>
		public DataTemplate RecentFilesViewTemplate { get; set; }

		/// <inheritdoc/>
		public override DataTemplate SelectTemplate(object item, DependencyObject container)
		{
			if (item is FileViewModel)
			{
				return FileViewTemplate;
			}

			if (item is FileStatsViewModel)
			{
				return FileStatsViewTemplate;
			}

			if (item is RecentFilesToolViewModel)
			{
				return RecentFilesViewTemplate;
			}

			return base.SelectTemplate(item, container);
		}
	}
}