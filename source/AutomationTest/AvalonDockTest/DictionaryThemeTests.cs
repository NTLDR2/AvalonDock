namespace AvalonDockTest
{
	using System;
	using System.Reflection;
	using System.Windows;

	using NUnit.Framework;

	using AvalonDock.Themes;
	using AvalonDock.Themes.Type2Hybrid;
	using AvalonDock.Themes.Type3New;

	/// <summary>
	/// <see cref="DictionaryTheme"/> must never hand out a <see langword="null"/> dictionary, and the built-in
	/// dictionary themes must not build their dictionary until it is first read.
	/// </summary>
	[TestFixture]
	[Apartment(System.Threading.ApartmentState.STA)]
	public class DictionaryThemeTests
	{
		private static readonly FieldInfo BackingField =
			typeof(DictionaryTheme).GetField("_themeResourceDictionary", BindingFlags.Instance | BindingFlags.NonPublic);

		private static readonly Func<DictionaryTheme>[] BuiltInDictionaryThemes =
		{
			() => new Vs2013BlueTheme(),
			() => new Vs2013DarkTheme(),
			() => new Vs2013LightTheme(),
			() => new VS2015BlueTheme(),
			() => new VS2015DarkTheme(),
			() => new VS2015LightTheme(),
			() => new VS2022BlueTheme(),
			() => new VS2022DarkTheme(),
			() => new VS2022LightTheme(),
			() => new VS2026BlueTheme(),
			() => new VS2026DarkTheme(),
			() => new VS2026LightTheme(),
		};

		[OneTimeSetUp]
		public void RegisterPackScheme()
		{
			// The built-in VS dictionaries merge pack:// Generic.xaml URIs. Running Application's static
			// constructor registers the pack scheme without creating a second Application instance.
			System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
		}

		[Test]
		public void ParameterlessBase_WithoutOverride_ThrowsInvalidOperationOnFirstRead()
		{
			var theme = new NoFactoryTheme();

			var ex = Assert.Throws<InvalidOperationException>(() => _ = theme.ThemeResourceDictionary);
			Assert.That(ex.Message, Does.Contain(nameof(NoFactoryTheme)).And.Contain("CreateResourceDictionary"));
		}

		[Test]
		public void DictionaryConstructor_WithNull_ThrowsArgumentNull()
		{
			Assert.Throws<ArgumentNullException>(() => _ = new NullDictionaryTheme());
		}

		[Test]
		public void FactoryReturningNull_ThrowsInvalidOperationOnFirstRead()
		{
			var theme = new CountingTheme(returnNull: true);

			Assert.Throws<InvalidOperationException>(() => _ = theme.ThemeResourceDictionary);
		}

		[Test]
		public void Factory_IsCalledOnceOnFirstRead_AndCachesTheInstance()
		{
			var theme = new CountingTheme(returnNull: false);
			Assert.That(theme.CreateCount, Is.Zero, "The constructor must not build the dictionary.");

			var first = theme.ThemeResourceDictionary;
			var second = theme.ThemeResourceDictionary;

			Assert.Multiple(() =>
			{
				Assert.That(theme.CreateCount, Is.EqualTo(1));
				Assert.That(first, Is.Not.Null);
				Assert.That(second, Is.SameAs(first));
			});
		}

		[TestCaseSource(nameof(BuiltInDictionaryThemes))]
		public void BuiltInTheme_BuildsDictionaryLazily(Func<DictionaryTheme> createTheme)
		{
			Assert.That(BackingField, Is.Not.Null, "DictionaryTheme backing field was renamed; update this test.");

			var theme = createTheme();
			Assert.That(BackingField.GetValue(theme), Is.Null, $"{theme.GetType().Name} built its dictionary in the constructor.");

			var dictionary = theme.ThemeResourceDictionary;

			Assert.Multiple(() =>
			{
				Assert.That(dictionary, Is.Not.Null);
				Assert.That(dictionary.Count + dictionary.MergedDictionaries.Count, Is.GreaterThan(0));
				Assert.That(theme.ThemeResourceDictionary, Is.SameAs(dictionary));
			});
		}

		private sealed class NoFactoryTheme : DictionaryTheme
		{
		}

		private sealed class NullDictionaryTheme : DictionaryTheme
		{
			public NullDictionaryTheme()
				: base(null)
			{
			}
		}

		private sealed class CountingTheme : DictionaryTheme
		{
			private readonly bool _returnNull;

			public CountingTheme(bool returnNull)
			{
				_returnNull = returnNull;
			}

			public int CreateCount { get; private set; }

			protected override ResourceDictionary CreateResourceDictionary()
			{
				CreateCount++;
				return _returnNull ? null : new ResourceDictionary();
			}
		}
	}
}