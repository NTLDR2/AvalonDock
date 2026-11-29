namespace AvalonDockTest
{
	using System;
	using System.Collections.Generic;
	using System.Linq;
	using System.Windows;
	using System.Windows.Controls;
	using System.Windows.Input;
	using System.Windows.Media;
	using System.Windows.Threading;

	using NUnit.Framework;

	using AvalonDock;
	using AvalonDock.Controls;
	using AvalonDock.Layout;
	using AvalonDock.Themes.Type1Legacy;

	/// <summary>
	/// Regression tests for the Expression Dark/Light templates: the auto-hide flyout header must open the anchorable
	/// context menu on right-click (bound to the <see cref="LayoutAnchorableItem"/> that carries the commands), and
	/// a document pane with <see cref="LayoutDocumentPane.ShowHeader"/> set to <see langword="false"/> must hide its
	/// tab strip.
	/// </summary>
	[TestFixture]
	[Apartment(System.Threading.ApartmentState.STA)]
	public class ExpressionThemeTemplateTests
	{
		private Window _host;
		private DockingManager _manager;

		[SetUp]
		public void SetUp()
		{
			_manager = new DockingManager { Theme = new ExpressionDarkTheme() };
			_host = new Window
			{
				Left = -20000,
				Top = -20000,
				Width = 900,
				Height = 600,
				ShowInTaskbar = false,
				ShowActivated = false,
				WindowStyle = WindowStyle.None,
				Content = _manager,
			};
		}

		[TearDown]
		public void TearDown()
		{
			if (_manager.AnchorableContextMenu != null)
			{
				_manager.AnchorableContextMenu.IsOpen = false;
			}

			_host.Close();
		}

		[Test]
		public void AutoHideHeader_RightClick_OpensAnchorableContextMenuForLayoutItem()
		{
			var anchorable = new LayoutAnchorable { Title = "Tool", ContentId = "tool", Content = new TextBlock() };
			var pane = new LayoutAnchorablePane(anchorable);
			_manager.Layout.RootPanel.Children.Add(pane);
			_host.Show();
			Pump();

			var autoHideStyle = (Style)_manager.FindResource(typeof(LayoutAutoHideWindowControl));
			var anchorableStyle = autoHideStyle.Setters.OfType<Setter>()
				.Single(s => s.Property == LayoutAutoHideWindowControl.AnchorableStyleProperty).Value as Style;
			Assert.That(anchorableStyle, Is.Not.Null, "Expression should provide an AnchorableStyle for the auto-hide window.");

			var flyoutHeaderHost = new Window
			{
				Left = -20000,
				Top = -20000,
				Width = 300,
				Height = 200,
				ShowInTaskbar = false,
				ShowActivated = false,
				WindowStyle = WindowStyle.None,
			};
			try
			{
				var control = new LayoutAnchorableControl { Model = anchorable, Style = anchorableStyle };
				flyoutHeaderHost.Content = control;
				flyoutHeaderHost.Show();
				Pump();

				var title = control.Template.FindName("intBd", control) as Border;
				Assert.That(title, Is.Not.Null, "The Expression auto-hide header should contain the 'intBd' title border.");
				var menu = _manager.AnchorableContextMenu;
				Assert.That(menu, Is.Not.Null, "The Expression theme should provide an anchorable context menu.");

				// Right-click the visible title the way WPF delivers it: a tunnelling PreviewMouseUp re-raised as
				// PreviewMouseRightButtonUp on each element along the route.
				title!.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right)
				{
					RoutedEvent = Mouse.PreviewMouseUpEvent,
					Source = title,
				});

				Assert.That(menu!.IsOpen, Is.True, "Right-clicking the auto-hide header should open the anchorable context menu.");
				Assert.That(menu.DataContext, Is.InstanceOf<LayoutAnchorableItem>(), "The menu must be bound to the LayoutAnchorableItem, which carries the Float/Dock/Hide commands.");
				Assert.That(((LayoutAnchorableItem)menu.DataContext).Model, Is.SameAs(anchorable.Content));
			}
			finally
			{
				flyoutHeaderHost.Close();
			}
		}

		[TestCase(true, Visibility.Visible)]
		[TestCase(false, Visibility.Collapsed)]
		public void DocumentPane_ShowHeader_ControlsTabStripVisibility(bool showHeader, Visibility expected)
		{
			var documentPane = _manager.Layout.Descendents().OfType<LayoutDocumentPane>().First();
			documentPane.Children.Add(new LayoutDocument { Title = "Doc", Content = new TextBlock() });
			documentPane.ShowHeader = showHeader;
			_host.Show();
			Pump();

			var paneControl = Descendants(_manager).OfType<LayoutDocumentPaneControl>().First();
			var tabPanel = Descendants(paneControl).OfType<DocumentPaneTabPanel>().First();
			var headerGrid = (Grid)VisualTreeHelper.GetParent(tabPanel);

			Assert.That(headerGrid.Visibility, Is.EqualTo(expected));
		}

		private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
		{
			for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
			{
				var child = VisualTreeHelper.GetChild(root, i);
				yield return child;
				foreach (var descendant in Descendants(child))
				{
					yield return descendant;
				}
			}
		}

		private static void Pump()
		{
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}
	}
}