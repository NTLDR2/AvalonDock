namespace AvalonDockTest
{
	using System;
	using System.Collections.Generic;
	using System.Linq;
	using System.Windows;

	using NUnit.Framework;

	using AvalonDock;
	using AvalonDock.Themes;
	using AvalonDock.Themes.Type1Legacy;
	using AvalonDock.Themes.Type3New;

	/// <summary>
	/// <see cref="Theme.Name"/> defaults and overrides, and <see cref="ThemeManager"/> name-based registration.
	/// </summary>
	[TestFixture]
	[Apartment(System.Threading.ApartmentState.STA)]
	public class ThemeNamingTests
	{
		[OneTimeSetUp]
		public void RegisterPackScheme()
		{
			// VsTheme dictionaries merge a pack:// Generic.xaml URI.
			System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
		}

		[TestCase(typeof(VS2022DarkTheme), "VS2022Dark")]
		[TestCase(typeof(ExpressionDarkTheme), "ExpressionDark")]
		[TestCase(typeof(GenericTheme), "Generic")]
		[TestCase(typeof(VisualStudio2010BlueTheme), "VisualStudio2010-Blue")]
		[TestCase(typeof(ThemeAlphaTheme), "ThemeAlpha")]
		public void DefaultName_StripsOnlyOneTrailingThemeSuffix(Type themeType, string expected)
		{
			var theme = (Theme)Activator.CreateInstance(themeType, nonPublic: true);

			Assert.That(theme.Name, Is.EqualTo(expected));
		}

		[Test]
		public void Name_CanBeSet_AndBlankRestoresDefault()
		{
			var theme = new VisualStudio2010BlueTheme { Name = "Corporate Blue" };
			Assert.That(theme.Name, Is.EqualTo("Corporate Blue"));

			theme.Name = "   ";
			Assert.That(theme.Name, Is.EqualTo("VisualStudio2010-Blue"));

			theme.Name = null;
			Assert.That(theme.Name, Is.EqualTo("VisualStudio2010-Blue"));
		}

		[Test]
		public void TwoVsThemesWithDistinctNames_BothRegister_AndApplyPicksTheRightOne()
		{
			var ocean = new VsTheme(EmptyPalette()) { Name = "Ocean" };
			var forest = new VsTheme(EmptyPalette()) { Name = "Forest" };

			var manager = new ThemeManager(new Theme[] { ocean });
			manager.RegisterTheme(forest);

			Assert.That(manager.AvailableThemes.Select(t => t.Name), Is.EqualTo(new[] { "Ocean", "Forest" }));

			Assert.Multiple(() =>
			{
				Assert.That(manager.ApplyTheme("forest"), Is.True);
				Assert.That(manager.CurrentThemeName, Is.EqualTo("Forest"));
				Assert.That(manager.ApplyTheme("OCEAN"), Is.True);
				Assert.That(manager.CurrentThemeName, Is.EqualTo("Ocean"));
			});
		}

		[Test]
		public void Constructor_SkipsSameNameDuplicates_FirstWins()
		{
			var first = new VS2022DarkTheme();
			var duplicate = new VS2022DarkTheme();
			var sameNameDifferentType = new VsTheme(EmptyPalette()) { Name = "vs2022dark" };

			var manager = new ThemeManager(new Theme[] { first, duplicate, sameNameDifferentType, new MetroTheme() });

			Assert.That(manager.AvailableThemes, Has.Count.EqualTo(2));
			Assert.That(manager.AvailableThemes[0], Is.SameAs(first));
		}

		[Test]
		public void RegisterTheme_SkipsSameNameDuplicates_FirstWins()
		{
			var first = new VsTheme(EmptyPalette()) { Name = "Custom" };
			var manager = new ThemeManager();

			manager.RegisterTheme(first);
			manager.RegisterTheme(new VsTheme(EmptyPalette()) { Name = "CUSTOM" });
			manager.RegisterTheme(new VsTheme(EmptyPalette()) { Name = "Other" });

			Assert.That(manager.AvailableThemes.Select(t => t.Name), Is.EqualTo(new[] { "Custom", "Other" }));
			Assert.That(manager.AvailableThemes[0], Is.SameAs(first));
		}

		[Test]
		public void NullTheme_Throws()
		{
			Assert.Multiple(() =>
			{
				Assert.Throws<ArgumentNullException>(() => new ThemeManager().RegisterTheme(null));
				Assert.Throws<ArgumentNullException>(() => _ = new ThemeManager(new Theme[] { new MetroTheme(), null }));
			});
		}

		[Test]
		public void BlankName_Throws()
		{
			var blank = new BlankNameTheme();

			Assert.Multiple(() =>
			{
				Assert.Throws<ArgumentException>(() => new ThemeManager().RegisterTheme(blank));
				Assert.Throws<ArgumentException>(() => _ = new ThemeManager(new Theme[] { blank }));
			});
		}

		private static VsThemeColorPalette EmptyPalette()
		{
			return new VsThemeColorPalette(new Dictionary<string, VsThemeColorEntry>());
		}

		/// <summary>A class whose name starts with "Theme"; only the trailing suffix may be stripped.</summary>
		private sealed class ThemeAlphaTheme : Theme
		{
			public override Uri GetResourceUri() => null;
		}

		private sealed class BlankNameTheme : Theme
		{
			public override string Name => " ";

			public override Uri GetResourceUri() => null;
		}
	}
}