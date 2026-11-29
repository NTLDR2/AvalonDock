namespace AvalonDockTest
{
	using System;
	using System.ComponentModel;
	using System.IO;
	using System.IO.Compression;
	using System.Linq;
	using System.Windows;
	using System.Windows.Markup;

	using NUnit.Framework;

	using AvalonDock.Themes.Type3New;

	using VsKeys = AvalonDock.Themes.Type3New.Themes.ResourceKeys;

	/// <summary>
	/// <see cref="VsThemeExtension"/> must load every supported file type, honor <c>Name</c> and <c>BasePalette</c>,
	/// fail clearly on a missing <c>Path</c>, stay quiet in the designer, and work without an entry assembly.
	/// </summary>
	[TestFixture]
	[Apartment(System.Threading.ApartmentState.STA)]
	public class VsThemeExtensionTests
	{
		private const string Vs2015DarkResource = "AvalonDock.Themes.Type3New.Resources.vs2015dark.vstheme";

		private string _tempDir;

		[OneTimeSetUp]
		public void RegisterPackScheme()
		{
			// VsTheme dictionaries merge a pack:// Generic.xaml URI.
			System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
		}

		[SetUp]
		public void SetUp()
		{
			_tempDir = Path.Combine(Path.GetTempPath(), "VsThemeExtensionTests_" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(_tempDir);
		}

		[TearDown]
		public void TearDown()
		{
			Directory.Delete(_tempDir, recursive: true);
		}

		[Test]
		public void VsthemeFile_LoadsAndAppliesName()
		{
			var path = WriteFile("custom.vstheme", Vs2015DarkBytes());

			var theme = Provide(new VsThemeExtension { Path = path, Name = "My Dark" });

			Assert.Multiple(() =>
			{
				Assert.That(theme.Name, Is.EqualTo("My Dark"));
				Assert.That(theme.ThemeResourceDictionary[VsKeys.ControlAccentColorKey], Is.Not.Null);
			});
		}

		[Test]
		public void GzipVsthemeFile_Loads()
		{
			var path = WriteFile("custom.vstheme.gz", Gzip(Vs2015DarkBytes()));

			var theme = Provide(new VsThemeExtension { Path = path });

			Assert.Multiple(() =>
			{
				Assert.That(theme.Name, Is.EqualTo("Vs"), "Without Name the default name is kept.");
				Assert.That(
					theme.ThemeResourceDictionary[VsKeys.ControlAccentColorKey],
					Is.EqualTo(new VS2015DarkTheme().ThemeResourceDictionary[VsKeys.ControlAccentColorKey]));
			});
		}

		[Test]
		public void JsonFile_RoutesToJsonParser_AndLayersOnVs2022Base()
		{
			var path = WriteFile(
				"custom.json",
				System.Text.Encoding.UTF8.GetBytes("[ { \"Name\": \"EnvironmentBackground\", \"Background\": \"FF112233\" } ]"));

			var theme = Provide(new VsThemeExtension { Path = path, Name = "Json Theme", BasePalette = VsThemeBasePalette.VS2022Dark });
			var dictionary = theme.ThemeResourceDictionary;

			Assert.Multiple(() =>
			{
				Assert.That(theme.Name, Is.EqualTo("Json Theme"));
				Assert.That(
					dictionary[VsKeys.ControlAccentColorKey],
					Is.EqualTo(new VS2022DarkTheme().ThemeResourceDictionary[VsKeys.ControlAccentColorKey]),
					"Tokens missing from the JSON file must come from the VS2022 Dark base.");
				Assert.That(UsesVs2022Templates(dictionary), Is.True, "A VS2022 base selects the VS2022 control templates.");
			});
		}

		[Test]
		public void Vs2015Base_KeepsClassicTemplates()
		{
			var path = WriteFile("custom.vstheme", Vs2015DarkBytes());

			var theme = Provide(new VsThemeExtension { Path = path, BasePalette = VsThemeBasePalette.VS2015Light });

			Assert.That(UsesVs2022Templates(theme.ThemeResourceDictionary), Is.False);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase("   ")]
		public void MissingPath_ThrowsInvalidOperation(string path)
		{
			Assert.Throws<InvalidOperationException>(() => new VsThemeExtension { Path = path }.ProvideValue(null));
		}

		[Test]
		public void DesignMode_ReturnsNull_WithoutReadingTheFile()
		{
			var target = new DependencyObject();
			DesignerProperties.SetIsInDesignMode(target, true);

			var value = new VsThemeExtension { Path = "does-not-exist.vstheme" }.ProvideValue(new TargetProvider(target));

			Assert.That(value, Is.Null);
		}

		[Test]
		public void RelativePath_WithoutEntryAssembly_ResolvesAgainstAppDomainBaseDirectory()
		{
			var testDirectory = Path.GetDirectoryName(typeof(VsThemeExtensionTests).Assembly.Location);
			var fileName = "VsThemeExtensionTests_" + Guid.NewGuid().ToString("N") + ".vstheme";
			File.WriteAllBytes(Path.Combine(testDirectory, fileName), Vs2015DarkBytes());

			var domain = AppDomain.CreateDomain("VsThemeExtensionTests", null, new AppDomainSetup { ApplicationBase = testDirectory });
			try
			{
				var probe = (SecondaryDomainProbe)domain.CreateInstanceAndUnwrap(
					typeof(SecondaryDomainProbe).Assembly.FullName,
					typeof(SecondaryDomainProbe).FullName);

				Assert.That(probe.LoadThemeName(fileName), Is.EqualTo("Probe"));
			}
			finally
			{
				AppDomain.Unload(domain);
				File.Delete(Path.Combine(testDirectory, fileName));
			}
		}

		private static VsTheme Provide(VsThemeExtension extension)
		{
			var value = extension.ProvideValue(null);
			Assert.That(value, Is.InstanceOf<VsTheme>());
			return (VsTheme)value;
		}

		private static bool UsesVs2022Templates(ResourceDictionary dictionary)
		{
			return dictionary.MergedDictionaries.Any(d =>
				d.Source != null && d.Source.OriginalString.IndexOf("/VS2022/", StringComparison.OrdinalIgnoreCase) >= 0);
		}

		private static byte[] Vs2015DarkBytes()
		{
			return VsThemeResourceLoader.Load(typeof(VsTheme).Assembly, Vs2015DarkResource);
		}

		private static byte[] Gzip(byte[] bytes)
		{
			using (var output = new MemoryStream())
			{
				using (var gzip = new GZipStream(output, CompressionMode.Compress))
				{
					gzip.Write(bytes, 0, bytes.Length);
				}

				return output.ToArray();
			}
		}

		private string WriteFile(string name, byte[] bytes)
		{
			var path = Path.Combine(_tempDir, name);
			File.WriteAllBytes(path, bytes);
			return path;
		}

		/// <summary>Runs <see cref="VsThemeExtension"/> in an AppDomain that has no entry assembly.</summary>
		public sealed class SecondaryDomainProbe : MarshalByRefObject
		{
			/// <summary>Loads a theme from a path relative to the AppDomain base directory and returns its name.</summary>
			/// <param name="relativePath">The relative theme path.</param>
			/// <returns>The theme name.</returns>
			public string LoadThemeName(string relativePath)
			{
				System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
				if (System.Reflection.Assembly.GetEntryAssembly() != null)
				{
					throw new InvalidOperationException("The probe domain unexpectedly has an entry assembly.");
				}

				var theme = (VsTheme)new VsThemeExtension { Path = relativePath, Name = "Probe" }.ProvideValue(null);
				return theme.Name;
			}
		}

		private sealed class TargetProvider : IServiceProvider, IProvideValueTarget
		{
			public TargetProvider(object target)
			{
				TargetObject = target;
			}

			public object TargetObject { get; }

			public object TargetProperty => null;

			public object GetService(Type serviceType)
			{
				return serviceType == typeof(IProvideValueTarget) ? this : null;
			}
		}
	}
}