namespace AvalonDockTest
{
	using System;
	using System.Collections.Generic;
	using System.Linq;
	using System.Reflection;
	using System.Windows;
	using System.Windows.Controls;
	using System.Windows.Media;
	using System.Windows.Media.Imaging;

	using NUnit.Framework;

	using AvalonDock;
	using AvalonDock.Themes;
	using AvalonDock.Themes.Type1Legacy;
	using AvalonDock.Themes.Type1Legacy.Controls;
	using AvalonDock.Themes.Type2Hybrid;
	using AvalonDock.Themes.Type3New;

	/// <summary>
	/// Guards that every built-in theme and every constant drawing resource AvalonDock creates in code is frozen.
	/// </summary>
	/// <remarks>
	/// A frozen <see cref="Freezable"/> is immutable: WPF keeps no list of the elements using it, raises no change
	/// notifications for it, and lets it be used from any thread. Theme dictionaries are loaded through their pack
	/// URIs (compiled BAML), exactly as <see cref="DockingManager"/> loads them, because <c>po:Freeze</c> is only
	/// honoured in compiled XAML.
	/// </remarks>
	[TestFixture]
	[Apartment(System.Threading.ApartmentState.STA)]
	public class ThemeFreezeComplianceTests
	{
		private static IEnumerable<TestCaseData> AllBuiltInThemes()
		{
			yield return new TestCaseData((Func<Theme>)(() => new GenericTheme())).SetName("Generic");
			yield return new TestCaseData((Func<Theme>)(() => new AeroTheme())).SetName("Aero");
			yield return new TestCaseData((Func<Theme>)(() => new ExpressionDarkTheme())).SetName("ExpressionDark");
			yield return new TestCaseData((Func<Theme>)(() => new ExpressionLightTheme())).SetName("ExpressionLight");
			yield return new TestCaseData((Func<Theme>)(() => new MetroTheme())).SetName("Metro");
			yield return new TestCaseData((Func<Theme>)(() => new VisualStudio2010BlueTheme())).SetName("VisualStudio2010-Blue");
			yield return new TestCaseData((Func<Theme>)(() => new Vs2013BlueTheme())).SetName("Vs2013Blue");
			yield return new TestCaseData((Func<Theme>)(() => new Vs2013DarkTheme())).SetName("Vs2013Dark");
			yield return new TestCaseData((Func<Theme>)(() => new Vs2013LightTheme())).SetName("Vs2013Light");
			yield return new TestCaseData((Func<Theme>)(() => new VS2015BlueTheme())).SetName("VS2015Blue");
			yield return new TestCaseData((Func<Theme>)(() => new VS2015DarkTheme())).SetName("VS2015Dark");
			yield return new TestCaseData((Func<Theme>)(() => new VS2015LightTheme())).SetName("VS2015Light");
			yield return new TestCaseData((Func<Theme>)(() => new VS2022BlueTheme())).SetName("VS2022Blue");
			yield return new TestCaseData((Func<Theme>)(() => new VS2022DarkTheme())).SetName("VS2022Dark");
			yield return new TestCaseData((Func<Theme>)(() => new VS2022LightTheme())).SetName("VS2022Light");
			yield return new TestCaseData((Func<Theme>)(() => new VS2026BlueTheme())).SetName("VS2026Blue");
			yield return new TestCaseData((Func<Theme>)(() => new VS2026DarkTheme())).SetName("VS2026Dark");
			yield return new TestCaseData((Func<Theme>)(() => new VS2026LightTheme())).SetName("VS2026Light");
		}

		private static IEnumerable<TestCaseData> ThemesWithOverlayButtons()
		{
			yield return new TestCaseData((Func<DictionaryTheme>)(() => new Vs2013DarkTheme())).SetName("Type2Hybrid_Vs2013Dark");
			yield return new TestCaseData((Func<DictionaryTheme>)(() => new VS2015DarkTheme())).SetName("Type3New_VS2015Dark");
			yield return new TestCaseData((Func<DictionaryTheme>)(() => new VS2022DarkTheme())).SetName("Type3New_VS2022Dark");
		}

		[TestCaseSource(nameof(AllBuiltInThemes))]
		public void BuiltInTheme_EveryFreezableResource_IsFrozen(Func<Theme> createTheme)
		{
			_ = new Border();
			var theme = createTheme();
			var dictionary = theme is DictionaryTheme dictionaryTheme
				? dictionaryTheme.ThemeResourceDictionary
				: new ResourceDictionary { Source = theme.GetResourceUri() };

			var unfrozen = new List<string>();
			var freezableCount = 0;
			Walk(dictionary, new HashSet<ResourceDictionary>(), (key, value) =>
			{
				if (value is Freezable freezable)
				{
					freezableCount++;
					if (!freezable.IsFrozen)
					{
						unfrozen.Add($"{DescribeKey(key)} ({freezable.GetType().Name})");
					}
				}
			});

			Assert.That(freezableCount, Is.GreaterThan(0), $"{theme.Name} should contain at least one Freezable resource.");
			Assert.That(unfrozen, Is.Empty, $"{theme.Name} has unfrozen resources: {string.Join(", ", unfrozen)}");
		}

		[TestCaseSource(nameof(ThemesWithOverlayButtons))]
		public void OverlayButtons_IconRotateTransforms_AreFrozen(Func<DictionaryTheme> createTheme)
		{
			_ = new Border();
			var dictionary = createTheme().ThemeResourceDictionary;
			var keys = new[] { "DockAnchorableLeft", "DockAnchorableRight", "DockAnchorableBottom" };
			var transforms = new List<Transform>();

			foreach (var key in keys)
			{
				var button = FindResource(dictionary, key) as DependencyObject;
				Assert.That(button, Is.Not.Null, $"Overlay button resource '{key}' was not found.");
				foreach (var element in LogicalDescendants(button).OfType<UIElement>())
				{
					if (element.RenderTransform is RotateTransform rotate)
					{
						transforms.Add(rotate);
					}
				}
			}

			Assert.That(transforms, Is.Not.Empty);
			Assert.That(transforms.All(t => t.IsFrozen), Is.True, "Every overlay button RotateTransform should be frozen.");
		}

		[Test]
		public void ToggleDockDragOverlay_SharedDrawingResources_AreFrozen()
		{
			var overlayType = typeof(DockingManager).Assembly.GetType("AvalonDock.Controls.ToggleDockDragOverlay", throwOnError: true);
			var freezables = StaticFreezables(overlayType);

			Assert.That(freezables.Count, Is.GreaterThanOrEqualTo(9));
			Assert.That(freezables.Where(f => !f.Value.IsFrozen).Select(f => f.Key), Is.Empty);
		}

		[Test]
		public void ToggleDockingManager_SharedDrawingResources_AreFrozen()
		{
			var freezables = StaticFreezables(typeof(ToggleDockingManager));

			Assert.That(freezables.Count, Is.GreaterThanOrEqualTo(3));
			Assert.That(freezables.Where(f => !f.Value.IsFrozen).Select(f => f.Key), Is.Empty);
		}

		[Test]
		public void AeroSplineBorder_CachesFrozenGeometryAndPen_AndRebuildsOnChange()
		{
			AssertSplineBorderCaching(new AeroSplineBorder { Thickness = 1, BottomBorderMargin = 0.5 });
		}

		[Test]
		public void ExpressionSplineBorder_CachesFrozenGeometryAndPen_AndRebuildsOnChange()
		{
			AssertSplineBorderCaching(new ExpressionSplineBorder { Thickness = 1 });
		}

		[Test]
		public void SplineBorder_WithMutableStroke_DoesNotFreezeCallerBrush()
		{
			var stroke = new SolidColorBrush(Colors.Red);
			var border = new AeroSplineBorder { Stroke = stroke, Fill = Brushes.White };

			Render(border);

			Assert.That(stroke.IsFrozen, Is.False, "A caller-owned mutable brush must not be frozen by the control.");
			Assert.That(GetField<Pen>(border, "_strokePen").IsFrozen, Is.False);
			Assert.DoesNotThrow(() => stroke.Color = Colors.Blue);
		}

		private static void AssertSplineBorderCaching(Control border)
		{
			var strokeProperty = border.GetType().GetProperty("Stroke");
			var fillProperty = border.GetType().GetProperty("Fill");
			strokeProperty!.SetValue(border, Brushes.DarkGray);
			fillProperty!.SetValue(border, Brushes.White);

			Render(border);
			var fill = GetField<Geometry>(border, "_fillGeometry");
			var outline = GetField<Geometry>(border, "_borderGeometry");
			var pen = GetField<Pen>(border, "_strokePen");

			Assert.That(fill.IsFrozen && outline.IsFrozen && pen.IsFrozen, Is.True, "Cached geometry and pen should be frozen.");

			Render(border);
			Assert.That(GetField<Geometry>(border, "_fillGeometry"), Is.SameAs(fill), "Geometry should be reused between render passes.");
			Assert.That(GetField<Pen>(border, "_strokePen"), Is.SameAs(pen), "Pen should be reused between render passes.");

			border.GetType().GetProperty("Thickness")!.SetValue(border, 2.0);
			Render(border);
			var rebuiltOutline = GetField<Geometry>(border, "_borderGeometry");
			var rebuiltPen = GetField<Pen>(border, "_strokePen");
			Assert.That(rebuiltOutline, Is.Not.SameAs(outline), "Changing Thickness should rebuild the geometry.");
			Assert.That(rebuiltPen, Is.Not.SameAs(pen), "Changing Thickness should rebuild the pen.");
			Assert.That(rebuiltPen.Thickness, Is.EqualTo(2.0));
			Assert.That(rebuiltOutline.IsFrozen && rebuiltPen.IsFrozen, Is.True);

			strokeProperty.SetValue(border, Brushes.Black);
			Render(border);
			Assert.That(GetField<Pen>(border, "_strokePen").Brush, Is.SameAs(Brushes.Black), "Changing Stroke should rebuild the pen.");
		}

		private static void Render(FrameworkElement element)
		{
			element.Measure(new Size(40, 20));
			element.Arrange(new Rect(0, 0, 40, 20));
			var bitmap = new RenderTargetBitmap(40, 20, 96, 96, PixelFormats.Pbgra32);
			bitmap.Render(element);
		}

		private static T GetField<T>(object instance, string name)
			where T : class
		{
			var field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.That(field, Is.Not.Null, $"Field '{name}' not found on {instance.GetType().Name}.");
			var value = field!.GetValue(instance) as T;
			Assert.That(value, Is.Not.Null, $"Field '{name}' on {instance.GetType().Name} is null.");
			return value!;
		}

		private static Dictionary<string, Freezable> StaticFreezables(Type type)
		{
			return type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
				.Where(f => typeof(Freezable).IsAssignableFrom(f.FieldType))
				.ToDictionary(f => f.Name, f => (Freezable)f.GetValue(null)!);
		}

		private static void Walk(ResourceDictionary dictionary, HashSet<ResourceDictionary> visited, Action<object, object> visit)
		{
			if (!visited.Add(dictionary))
			{
				return;
			}

			foreach (var key in dictionary.Keys.Cast<object>().ToList())
			{
				visit(key, dictionary[key]);
			}

			foreach (var merged in dictionary.MergedDictionaries)
			{
				Walk(merged, visited, visit);
			}
		}

		private static object FindResource(ResourceDictionary dictionary, object key)
		{
			if (dictionary.Contains(key))
			{
				return dictionary[key];
			}

			for (var i = dictionary.MergedDictionaries.Count - 1; i >= 0; i--)
			{
				var value = FindResource(dictionary.MergedDictionaries[i], key);
				if (value != null)
				{
					return value;
				}
			}

			return null;
		}

		private static IEnumerable<DependencyObject> LogicalDescendants(DependencyObject root)
		{
			yield return root;
			foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
			{
				foreach (var descendant in LogicalDescendants(child))
				{
					yield return descendant;
				}
			}
		}

		private static string DescribeKey(object key)
		{
			return key is ComponentResourceKey componentKey
				? $"{componentKey.TypeInTargetAssembly?.Name}.{componentKey.ResourceId}"
				: key.ToString() ?? "<null>";
		}
	}
}