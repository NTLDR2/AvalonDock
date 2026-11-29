namespace AvalonDockTest
{
	using System;
	using System.Linq;
	using System.Reflection;
	using System.Windows;
	using System.Windows.Controls;
	using System.Windows.Threading;

	using NUnit.Framework;

	using AvalonDock;
	using AvalonDock.Controls;
	using AvalonDock.Layout;
	using AvalonDock.Themes;
	using AvalonDock.Themes.Type1Legacy;
	using AvalonDock.Themes.Type2Hybrid;
	using AvalonDock.Themes.Type3New;

	/// <summary>
	/// Every theme host (<see cref="DockingManager"/>, floating windows, overlay windows, the navigator window and
	/// detached windows) must hold exactly one theme dictionary: the active theme's. Switching themes must not
	/// leak dictionaries, leave stale ones behind, or remove dictionaries the application merged itself.
	/// </summary>
	[TestFixture]
	[Apartment(System.Threading.ApartmentState.STA)]
	public class ThemeHostDictionaryTests
	{
		private static readonly Func<Theme>[] ThemeSequence =
		{
			() => new VS2022DarkTheme(),
			() => new VS2022LightTheme(),
			() => new ExpressionDarkTheme(),
			() => new MetroTheme(),
			() => new Vs2013DarkTheme(),
			() => new VisualStudio2010BlueTheme(),
		};

		private Window _host;
		private DockingManager _manager;

		[SetUp]
		public void SetUp()
		{
			_manager = new DockingManager();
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
			_host.Show();
			Pump();
		}

		[TearDown]
		public void TearDown()
		{
			foreach (var floating in _manager.FloatingWindows.ToList())
			{
				floating.Close();
			}

			_host.Close();
		}

		[Test]
		public void DockingManagerOverlay_HoldsOnlyTheActiveTheme_AndNothingAfterThemeIsCleared()
		{
			_manager.Theme = ThemeSequence[0]();
			typeof(DockingManager).GetMethod("CreateOverlayWindow", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_manager, new object[] { null });
			var overlay = GetField<Window>(_manager, typeof(DockingManager), "_overlayWindow");

			foreach (var create in ThemeSequence)
			{
				var theme = create();
				_manager.Theme = theme;
				AssertHoldsOnly(overlay.Resources, theme, "DockingManager overlay");
				AssertHoldsOnly(_manager.Resources, theme, "DockingManager");
			}

			_manager.Theme = null;
			Assert.That(overlay.Resources.MergedDictionaries, Is.Empty, "Clearing the theme must remove it from the overlay.");
			Assert.That(_manager.Resources.MergedDictionaries, Is.Empty);
		}

		[Test]
		public void FloatingDocumentWindowOverlay_FollowsThemeSwitches()
		{
			_manager.Theme = new VS2022DarkTheme();
			var document = AddDocument();
			document.Float();
			Pump();
			var floating = _manager.FloatingWindows.OfType<LayoutDocumentFloatingWindowControl>().Single();
			typeof(LayoutDocumentFloatingWindowControl).GetMethod("CreateOverlayWindow", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(floating, new object[] { null });
			var overlay = GetField<Window>(floating, typeof(LayoutDocumentFloatingWindowControl), "_overlayWindow");

			foreach (var create in ThemeSequence)
			{
				var theme = create();
				_manager.Theme = theme;
				AssertHoldsOnly(floating.Resources, theme, "floating document window");
				AssertHoldsOnly(overlay.Resources, theme, "floating document window overlay");
			}
		}

		[Test]
		public void NavigatorWindow_HoldsOnlyTheActiveTheme()
		{
			_manager.Theme = new ExpressionDarkTheme();
			AddDocument();
			var ctor = typeof(NavigatorWindow).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).First();
			var navigator = (NavigatorWindow)ctor.Invoke(new object[] { _manager });
			try
			{
				typeof(DockingManager).GetField("_navigatorWindow", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_manager, navigator);
				foreach (var create in ThemeSequence)
				{
					var theme = create();
					_manager.Theme = theme;
					AssertHoldsOnly(navigator.Resources, theme, "navigator window");
				}
			}
			finally
			{
				typeof(DockingManager).GetField("_navigatorWindow", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_manager, null);
				navigator.Close();
			}
		}

		[Test]
		public void ThemeSwitch_KeepsApplicationDictionaryWithSameSource()
		{
			var expression = new ExpressionDarkTheme();
			var appOwned = new ResourceDictionary { Source = expression.GetResourceUri() };
			_manager.Resources.MergedDictionaries.Add(appOwned);

			_manager.Theme = expression;
			_manager.Theme = new VS2022DarkTheme();

			Assert.That(_manager.Resources.MergedDictionaries.Contains(appOwned), Is.True, "An application dictionary that shares the theme's Source must not be removed.");
			Assert.That(_manager.Resources.MergedDictionaries.Count, Is.EqualTo(2));
		}

		[Test]
		public void DictionaryTheme_IsSharedByAllHosts()
		{
			var theme = new VS2022DarkTheme();
			_manager.Theme = theme;
			var document = AddDocument();
			document.Float();
			Pump();
			var floating = _manager.FloatingWindows.OfType<LayoutDocumentFloatingWindowControl>().Single();
			typeof(DockingManager).GetMethod("CreateOverlayWindow", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_manager, new object[] { null });
			var overlay = GetField<Window>(_manager, typeof(DockingManager), "_overlayWindow");

			Assert.That(_manager.Resources.MergedDictionaries.Single(), Is.SameAs(theme.ThemeResourceDictionary));
			Assert.That(floating.Resources.MergedDictionaries.Single(), Is.SameAs(theme.ThemeResourceDictionary));
			Assert.That(overlay.Resources.MergedDictionaries.Single(), Is.SameAs(theme.ThemeResourceDictionary));
		}

		private static void AssertHoldsOnly(ResourceDictionary resources, Theme theme, string host)
		{
			Assert.That(resources.MergedDictionaries.Count, Is.EqualTo(1), $"{host} should hold exactly one theme dictionary after switching to {theme.Name}.");
			var merged = resources.MergedDictionaries[0];
			if (theme is DictionaryTheme dictionaryTheme)
			{
				Assert.That(merged, Is.SameAs(dictionaryTheme.ThemeResourceDictionary), $"{host} should hold {theme.Name}'s dictionary.");
			}
			else
			{
				Assert.That(merged.Source?.OriginalString, Does.EndWith(theme.GetResourceUri().OriginalString), $"{host} should hold {theme.Name}'s dictionary.");
			}
		}

		private static T GetField<T>(object instance, Type declaringType, string name)
			where T : class
		{
			var value = declaringType.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance) as T;
			Assert.That(value, Is.Not.Null, $"{declaringType.Name}.{name} is null.");
			return value!;
		}

		private static void Pump()
		{
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}

		private LayoutDocument AddDocument()
		{
			var pane = _manager.Layout.Descendents().OfType<LayoutDocumentPane>().First();
			var document = new LayoutDocument { Title = "Doc", Content = new TextBlock() };
			pane.Children.Add(document);
			Pump();
			return document;
		}
	}
}