namespace AvalonDockTest
{
	using System.Linq;
	using System.Reflection;
	using System.Windows;
	using System.Windows.Controls;
	using System.Windows.Media;

	using NUnit.Framework;

	using AvalonDock;
	using AvalonDock.Layout;

	/// <summary>
	/// Exercises the <c>ToggleDockDragOverlay</c> render path, which runs on every mouse move while a toggle-bar
	/// button is dragged. It must draw with its shared frozen brushes and pens and reuse its laid-out zone labels
	/// instead of rebuilding them on each repaint.
	/// </summary>
	[TestFixture]
	[Apartment(System.Threading.ApartmentState.STA)]
	public class ToggleDockDragOverlayRenderTests
	{
		[Test]
		public void Render_DrawsZonesAndReusesCachedLabelText()
		{
			var anchorable = new LayoutAnchorable { Title = "Tool", ContentId = "tool", Content = new TextBlock() };
			var manager = new ToggleDockingManager();
			var host = new Window
			{
				Left = -20000,
				Top = -20000,
				Width = 900,
				Height = 600,
				ShowInTaskbar = false,
				ShowActivated = false,
				WindowStyle = WindowStyle.None,
				Content = manager,
			};

			Window overlay = null;
			try
			{
				host.Show();
				manager.Layout.LeftSide.Children.Add(new LayoutAnchorGroup { Children = { anchorable } });
				manager.UpdateLayout();

				var overlayType = typeof(DockingManager).Assembly.GetType("AvalonDock.Controls.ToggleDockDragOverlay", throwOnError: true);
				var ctor = overlayType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
				overlay = (Window)ctor.Invoke(new object[] { anchorable, manager, new Size(24, 24), manager, host });
				overlayType.GetMethod("BuildDropZones", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(overlay, null);
				var onRender = overlayType.GetMethod("OnRender", BindingFlags.Instance | BindingFlags.NonPublic)!;

				RenderOverlay(overlay, onRender);
				var labelCache = (System.Collections.IDictionary)overlayType.GetField("_labelTextCache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(overlay);
				Assert.That(labelCache.Count, Is.GreaterThan(0), "Labelled drop zones should have been laid out.");
				var firstPass = labelCache.Values.Cast<object>().ToList();

				RenderOverlay(overlay, onRender);
				var secondPass = labelCache.Values.Cast<object>().ToList();
				Assert.That(secondPass.Count, Is.EqualTo(firstPass.Count));
				Assert.That(secondPass.Zip(firstPass, ReferenceEquals).All(same => same), Is.True, "Label text should be reused across repaints, not rebuilt.");
			}
			finally
			{
				overlay?.Close();
				host.Close();
			}
		}

		private static void RenderOverlay(Window overlay, MethodInfo onRender)
		{
			var visual = new DrawingVisual();
			using (var context = visual.RenderOpen())
			{
				onRender.Invoke(overlay, new object[] { context });
			}

			Assert.That(visual.ContentBounds.IsEmpty, Is.False, "The overlay should draw its drop zones.");
		}
	}
}