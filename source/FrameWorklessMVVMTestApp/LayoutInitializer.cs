using System.Linq;
using AvalonDock.Layout;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Routes newly imported ViewModel anchorables into dedicated named XAML <see cref="LayoutAnchorablePane"/>s:
	/// <see cref="RecentFilesToolViewModel"/> docks into <c>RecentFilesPane</c> (left), while <see cref="FileStatsViewModel"/>
	/// and other tools dock into <c>ToolsPane</c> (bottom).
	/// </summary>
	public class LayoutInitializer : ILayoutUpdateStrategy
	{
		/// <summary>
		/// Name of the left-side anchorable pane hosting <see cref="RecentFilesToolViewModel"/>.
		/// </summary>
		public const string RecentFilesPaneName = "RecentFilesPane";

		/// <summary>
		/// Name of the bottom anchorable pane hosting <see cref="FileStatsViewModel"/>.
		/// </summary>
		public const string ToolsPaneName = "ToolsPane";

		/// <inheritdoc/>
		public bool BeforeInsertAnchorable(LayoutRoot layout, LayoutAnchorable anchorableToShow, ILayoutContainer destinationContainer)
		{
			if (layout == null || anchorableToShow == null)
			{
				return false;
			}

			// If AvalonDock is inserting into a floating window, let the manager proceed normally.
			if (destinationContainer != null &&
				destinationContainer.FindParent<LayoutFloatingWindow>() != null)
			{
				return false;
			}

			var targetPaneName = anchorableToShow.Content is RecentFilesToolViewModel
				? RecentFilesPaneName
				: ToolsPaneName;

			var panes = layout.Descendents().OfType<LayoutAnchorablePane>().ToList();
			var targetPane = panes.FirstOrDefault(p => p.Name == targetPaneName)
				?? panes.FirstOrDefault(p => p.Name == ToolsPaneName);
			if (targetPane != null)
			{
				targetPane.Children.Add(anchorableToShow);
				return true;
			}

			return false;
		}

		/// <inheritdoc/>
		public void AfterInsertAnchorable(LayoutRoot layout, LayoutAnchorable anchorableShown)
		{
		}

		/// <inheritdoc/>
		public bool BeforeInsertDocument(LayoutRoot layout, LayoutDocument anchorableToShow, ILayoutContainer destinationContainer)
		{
			return false;
		}

		/// <inheritdoc/>
		public void AfterInsertDocument(LayoutRoot layout, LayoutDocument anchorableShown)
		{
		}
	}
}