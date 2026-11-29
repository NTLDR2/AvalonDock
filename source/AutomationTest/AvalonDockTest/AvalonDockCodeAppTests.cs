// WPF STA tests intentionally resume on TestHost's DispatcherSynchronizationContext after every await.
#pragma warning disable CA2007

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Xml.Linq;
using AvalonDock;
using AvalonDock.Controls;
using AvalonDock.Core;
using AvalonDock.Layout;
using AvalonDock.Mvvm;
using AvalonDock.Serializer.Xml;
using AvalonDockCodeApp.ViewModels;
using AvalonDockCodeApp.Views;
using AvalonDockTest.TestHelpers;
using Caliburn.Micro;
using NUnit.Framework;
using static AvalonDockTest.CaliburnTestHarness;

namespace AvalonDockTest
{
	/// <summary>
	/// Hosted WPF STA integration tests for <c>AvalonDockCodeApp</c> (<c>Caliburn.Micro 6.0.15-beta</c> +
	/// <see cref="ToggleDockingManager"/> + <see cref="DockLayoutService"/>).
	/// </summary>
	[TestFixture]
	public class AvalonDockCodeAppTests : AutomationTestBase
	{
		private Func<Type, ILog> _savedGetLog;
		private Func<Type, string, object> _savedGetInstance;
		private Func<Type, IEnumerable<object>> _savedGetAllInstances;
		private Action<object> _savedBuildUp;
		private Func<Type, DependencyObject, object, Type> _savedLocateTypeForModelType;
		private List<Assembly> _savedAssemblies;

		[OneTimeSetUp]
		public async Task CodeAppOneTimeSetUp()
		{
			await TestHost.SwitchToAppThread();

			_savedGetLog = LogManager.GetLog;
			_savedGetInstance = IoC.GetInstance;
			_savedGetAllInstances = IoC.GetAllInstances;
			_savedBuildUp = IoC.BuildUp;
			_savedLocateTypeForModelType = ViewLocator.LocateTypeForModelType;
			_savedAssemblies = AssemblySource.Instance.ToList();

			var codeAppAssembly = typeof(AvalonDockCodeApp.Bootstrapper).Assembly;
			if (!AssemblySource.Instance.Contains(codeAppAssembly))
			{
				AssemblySource.Instance.Add(codeAppAssembly);
			}
		}

		[OneTimeTearDown]
		public async Task CodeAppOneTimeTearDown()
		{
			await TestHost.SwitchToAppThread();

			if (_savedGetLog != null)
				LogManager.GetLog = _savedGetLog;
			if (_savedGetInstance != null)
				IoC.GetInstance = _savedGetInstance;
			if (_savedGetAllInstances != null)
				IoC.GetAllInstances = _savedGetAllInstances;
			if (_savedBuildUp != null)
				IoC.BuildUp = _savedBuildUp;
			if (_savedLocateTypeForModelType != null)
				ViewLocator.LocateTypeForModelType = _savedLocateTypeForModelType;

			if (_savedAssemblies != null)
			{
				AssemblySource.Instance.Clear();
				AssemblySource.Instance.AddRange(_savedAssemblies);
			}
		}

		[Test]
		public async Task Bootstrapper_RegistersFiveToolboxesAndResolvesShellSingleton()
		{
			await TestHost.SwitchToAppThread();

			_ = new AvalonDockCodeApp.Bootstrapper();
			try
			{
				var toolboxes = IoC.GetAll<IToolbox>().ToList();
				Assert.That(toolboxes, Has.Count.EqualTo(5), "Bootstrapper must register all 5 IToolbox singletons.");
				Assert.That(
					toolboxes.Select(t => t.Title).ToArray(),
					Is.EqualTo(new[] { "Explorer", "Search", "Source Control", "Problems", "Terminal" }));

				var shell1 = IoC.Get<ShellViewModel>();
				var shell2 = IoC.Get<ShellViewModel>();
				Assert.That(shell1, Is.SameAs(shell2));
				Assert.That(shell1.DisplayName, Is.EqualTo("AvalonDock Code — Toggle Docking Demo"));
			}
			finally
			{
				foreach (var d in IoC.GetAll<IToolbox>().OfType<IDisposable>())
				{
					d.Dispose();
				}
			}
		}

		[Test]
		public async Task ShellView_PopulatesSixZoneBarsOpensTerminalByDefaultAndResolvesCaliburnViews()
		{
			await TestHost.SwitchToAppThread();

			var explorer = new FolderExplorerViewModel();
			var search = new SearchViewModel();
			var git = new SourceControlViewModel();
			using var terminal = new TerminalViewModel();
			var problems = new ProblemsViewModel();

			var toolboxes = new IToolbox[] { explorer, search, git, problems, terminal };
			var dockService = new DockLayoutService(toolboxes);
			dockService.Layout.AllowFloatingWindows = true;
			dockService.Layout.AllowDetachedWindows = true;
			var sideToggle = new SideToggleManager(dockService);
			var shellVm = new ShellViewModel(dockService, sideToggle);

			var windowManager = new TestableWindowManager();
			var window = await ShowOffScreenAsync(windowManager, shellVm, isDialog: false);
			try
			{
				await YieldDispatcherAsync();

				Assert.That(window, Is.TypeOf<ShellView>());
				Assert.That(window.Title, Is.EqualTo("AvalonDock Code — Toggle Docking Demo"));

				var dockManager = (ToggleDockingManager)window.FindName("dockManager");
				Assert.That(dockManager, Is.Not.Null);

				Assert.That(terminal.IsOpen, Is.True);
				Assert.That(shellVm.IsBottomPanelOpen, Is.True, "IsBottomPanelOpen must reflect Terminal opening by default.");
				Assert.That(explorer.IsOpen, Is.False);
				Assert.That(search.IsOpen, Is.False);
				Assert.That(git.IsOpen, Is.False);
				Assert.That(problems.IsOpen, Is.False);

				AvalonDockCodeAppTestHarness.VerifySidebarBarsAndUiaPeers(dockManager);
				await AvalonDockCodeAppWindowingHarness.VerifyDetachedUnopenedToolboxAndToggleButtonsAsync(
					(ShellView)window, shellVm, dockManager, problems);

				Assert.That(
					WalkVisuals(dockManager).OfType<TerminalView>(),
					Is.Not.Empty,
					"Caliburn ViewLocator must materialize TerminalView for docked TerminalViewModel.");

				shellVm.TogglePrimarySideBar();
				await YieldDispatcherAsync();
				Assert.That(explorer.IsOpen, Is.True);
				Assert.That(shellVm.IsPrimarySideBarOpen, Is.True);
				Assert.That(WalkVisuals(dockManager).OfType<FolderExplorerView>(), Is.Not.Empty);

				await AvalonDockCodeAppTestHarness.VerifyOpenAndCloseEditorTabAsync(shellVm, dockManager);
				await AvalonDockCodeAppTestHarness.VerifyXmlRoundTripAndUnknownToolboxAsync(
					dockManager, dockService, explorer, terminal);
			}
			finally
			{
				window.Close();
			}
		}
	}

	internal static class AvalonDockCodeAppTestHarness
	{
		private static readonly string[] OrderedBarIds =
		{
			"ToggleDockBar_LeftTop",
			"ToggleDockBar_LeftBottom",
			"ToggleDockBar_RightTop",
			"ToggleDockBar_RightBottom",
			"ToggleDockBar_BottomLeft",
			"ToggleDockBar_BottomRight"
		};

		private static readonly string[] ExpectedTitles =
		{
			"Explorer",
			"Search",
			"Source Control",
			"Problems",
			"Terminal"
		};

		internal static void VerifySidebarBarsAndUiaPeers(ToggleDockingManager dockManager)
		{
			var barsById = WalkVisuals(dockManager)
				.OfType<ToggleDockButtonBar>()
				.ToDictionary(AutomationProperties.GetAutomationId);
			Assert.That(OrderedBarIds.All(barsById.ContainsKey), Is.True, "All 6 ToggleDockButtonBars must be created on Loaded.");

			var allButtons = OrderedBarIds
				.SelectMany(id => barsById[id].Items.OfType<ToggleDockButton>())
				.ToList();
			Assert.That(allButtons.Select(b => b.Anchorable?.Title).ToArray(), Is.EqualTo(ExpectedTitles));

			var uiaDataItemNames = new List<string>();
			foreach (var barId in OrderedBarIds)
			{
				var barPeer = UIElementAutomationPeer.CreatePeerForElement(barsById[barId]);
				Assert.That(barPeer, Is.Not.Null, $"ToggleDockButtonBar '{barId}' must expose an AutomationPeer on net48.");
				Assert.That(barPeer.GetAutomationId(), Is.EqualTo(barId));

				var barChildren = barPeer.GetChildren();
				if (barChildren == null)
				{
					continue;
				}

				foreach (var childPeer in barChildren)
				{
					if (childPeer.GetAutomationControlType() == AutomationControlType.DataItem &&
						!string.IsNullOrEmpty(childPeer.GetName()))
					{
						uiaDataItemNames.Add(childPeer.GetName());
						Assert.That(childPeer.GetPattern(PatternInterface.Toggle), Is.Not.Null);
					}
				}
			}

			Assert.That(uiaDataItemNames.ToArray(), Is.EqualTo(ExpectedTitles));
		}

		internal static async Task VerifyOpenAndCloseEditorTabAsync(
			ShellViewModel shellVm,
			ToggleDockingManager dockManager)
		{
			var tempFile = Path.Combine(Path.GetTempPath(), $"AvalonDockCodeTest_{Guid.NewGuid():N}.cs");
			File.WriteAllText(tempFile, "namespace Sample { public class Demo {} }");
			try
			{
				shellVm.OpenFile(tempFile);
				await YieldDispatcherAsync();

				var editorDocs = dockManager.Layout.Descendents().OfType<LayoutDocument>()
					.Where(d => d.Content is EditorTabViewModel)
					.ToList();
				Assert.That(editorDocs, Has.Count.EqualTo(1));
				Assert.That(WalkVisuals(dockManager).OfType<EditorTabView>(), Is.Not.Empty);

				var editorVm = (EditorTabViewModel)editorDocs[0].Content;
				shellVm.CloseEditor(editorVm);
				await YieldDispatcherAsync();
				Assert.That(
					dockManager.Layout.Descendents().OfType<LayoutDocument>().Count(d => d.Content is EditorTabViewModel),
					Is.EqualTo(0));
			}
			finally
			{
				if (File.Exists(tempFile))
				{
					File.Delete(tempFile);
				}
			}
		}

		internal static async Task VerifyXmlRoundTripAndUnknownToolboxAsync(
			ToggleDockingManager dockManager,
			IDockLayoutService dockService,
			IToolbox explorer,
			IToolbox terminal)
		{
			var layoutPath = Path.Combine(Path.GetTempPath(), $"ToggleLayout_{Guid.NewGuid():N}.xml");
			try
			{
				new XmlLayoutSerializer(dockManager).Serialize(layoutPath);
				var serializer = new XmlLayoutSerializer(dockManager);
				serializer.LayoutSerializationCallback += (_, args) =>
				{
					var match = dockService.Anchorables.OfType<IToolbox>()
						.FirstOrDefault(t => t.Id == args.Model.ContentId);
					if (match != null)
					{
						args.Content = match;
					}
				};
				serializer.Deserialize(layoutPath);
				await YieldDispatcherAsync();

				Assert.That(ReadSidebarTitles(dockManager), Is.EquivalentTo(ExpectedTitles));
				Assert.That(explorer.IsOpen, Is.True, "Docked Explorer must remain open after layout reload.");
				Assert.That(terminal.IsOpen, Is.True, "Docked Terminal must remain open after layout reload.");

				var xdoc = XDocument.Load(layoutPath);
				var leftSide = xdoc.Root.Element("LeftSide") ?? new XElement("LeftSide");
				if (leftSide.Parent == null)
				{
					xdoc.Root.Add(leftSide);
				}

				var group = leftSide.Element("LayoutAnchorGroup") ?? new XElement("LayoutAnchorGroup");
				if (group.Parent == null)
				{
					leftSide.Add(group);
				}

				group.Add(new XElement(
					"LayoutAnchorable",
					new XAttribute("Title", ShellView.UnknownToolboxTitle),
					new XAttribute("ContentId", "ghostToolbox")));
				xdoc.Save(layoutPath);

				serializer.Deserialize(layoutPath);
				await YieldDispatcherAsync();

				var afterUnknownTitles = ReadSidebarTitles(dockManager);
				Assert.That(afterUnknownTitles, Does.Not.Contain(ShellView.UnknownToolboxTitle));
				Assert.That(afterUnknownTitles, Is.EquivalentTo(ExpectedTitles));
			}
			finally
			{
				if (File.Exists(layoutPath))
				{
					File.Delete(layoutPath);
				}
			}
		}

		private static string[] ReadSidebarTitles(ToggleDockingManager dockManager)
		{
			var barsById = WalkVisuals(dockManager)
				.OfType<ToggleDockButtonBar>()
				.ToDictionary(AutomationProperties.GetAutomationId);
			return OrderedBarIds
				.SelectMany(id => barsById[id].Items.OfType<ToggleDockButton>())
				.Select(b => b.Anchorable?.Title)
				.ToArray();
		}
	}

	internal static class AvalonDockCodeAppWindowingHarness
	{
		internal static async Task VerifyDetachedUnopenedToolboxAndToggleButtonsAsync(
			ShellView shellView,
			ShellViewModel shellVm,
			ToggleDockingManager dockManager,
			IToolbox problems)
		{
			// 1. Clicking "Toggle Secondary Side Bar" when Right side has 0 toolboxes must snap IsChecked back to false.
			var rightToggleBtn = WalkVisuals(shellView)
				.OfType<System.Windows.Controls.Primitives.ToggleButton>()
				.Single(tb => Equals(tb.ToolTip, "Toggle Secondary Side Bar"));
			rightToggleBtn.SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, true);
			shellVm.ToggleSecondarySideBar();
			await YieldDispatcherAsync();
			Assert.That(rightToggleBtn.IsChecked, Is.False, "Empty secondary sidebar ToggleButton must snap back to unchecked.");

			// 2. Detaching an UNOPENED toolbox ("Problems") into DetachedAnchorableWindow must resolve ProblemsView
			//    via Application.Current.Resources's implicit DockableScreen DataTemplate and Caliburn ViewLocator.
			var problemsAnc = dockManager.Layout.Descendents()
				.OfType<LayoutAnchorable>()
				.Single(a => ReferenceEquals(a.Content, problems));
			dockManager.DetachAnchorableToWindow(problemsAnc);
			await YieldDispatcherAsync();

			var detachedWin = Application.Current.Windows
				.OfType<DetachedAnchorableWindow>()
				.SingleOrDefault(w => ReferenceEquals(w.Model, problemsAnc));
			Assert.That(detachedWin, Is.Not.Null);
			try
			{
				Assert.That(
					WalkVisuals(detachedWin).OfType<ProblemsView>(),
					Is.Not.Empty,
					"DetachedAnchorableWindow must resolve ProblemsView via Application.Resources DockableScreen DataTemplate.");

				// 3. Live light/dark palette switching updates Application.Current.Resources so detached windows stay in sync.
				shellView.ApplyAppThemePalette(isDark: false);
				var lightEditorBrush = Application.Current.Resources["AppEditorBg"] as System.Windows.Media.SolidColorBrush;
				Assert.That(lightEditorBrush?.Color, Is.EqualTo(System.Windows.Media.Colors.White));

				shellView.ApplyAppThemePalette(isDark: true);
				var darkEditorBrush = Application.Current.Resources["AppEditorBg"] as System.Windows.Media.SolidColorBrush;
				Assert.That(darkEditorBrush?.Color.R, Is.EqualTo(0x1E));
			}
			finally
			{
				dockManager.ReattachAnchorable(problemsAnc);
				await YieldDispatcherAsync();
				if (problems.IsOpen)
				{
					problems.IsOpen = false;
					await YieldDispatcherAsync();
				}
			}
		}
	}
}