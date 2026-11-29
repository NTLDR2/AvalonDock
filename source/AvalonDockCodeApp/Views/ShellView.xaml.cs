using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using AvalonDock;
using AvalonDock.Core;
using AvalonDock.Serializer.Xml;
using AvalonDock.Themes;
using AvalonDock.Themes.Type3New;
using AvalonDockCodeApp.ViewModels;

namespace AvalonDockCodeApp.Views
{
	/// <summary>
	/// Root shell window hosting <see cref="ToggleDockingManager"/> and layout persistence menus.
	/// </summary>
	public partial class ShellView : Window
	{
		/// <summary>Title of the tool window that the "unknown toolbox" layout carries.</summary>
		public const string UnknownToolboxTitle = "Ghost Toolbox";

		/// <summary>Content id of that tool window, which no toolbox of this application answers to.</summary>
		private const string UnknownToolboxContentId = "ghostToolbox";

		private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
		private const int DWMWA_CAPTION_COLOR = 35;

		/// <summary>
		/// Initializes a new instance of the <see cref="ShellView"/> class.
		/// </summary>
		public ShellView()
		{
			EnsureApplicationResources();
			InitializeComponent();

			dockManager.ButtonSize = 28;
			dockManager.DefaultDockWidth = 280;
			dockManager.DefaultDockHeight = 220;
			dockManager.LayoutPriority = DockLayoutPriority.BottomFullWidth;

			ContentRendered += (_, _) => UpdateTitleBarColor();
		}

		/// <summary>Applies dark or light chrome brushes to the shared application resource dictionary.</summary>
		/// <param name="isDark">Whether to apply the dark color palette.</param>
		public void ApplyAppThemePalette(bool isDark) => SetAppThemeResources(isDark);

		private static string LayoutFilePath =>
			Path.Combine(AppContext.BaseDirectory, "ToggleDockLayout.config");

		private static string UnknownToolboxLayoutFilePath =>
			Path.Combine(AppContext.BaseDirectory, "ToggleDockLayout.Unknown.config");

		[DllImport("dwmapi.dll", PreserveSig = true)]
		private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

		private static bool IsDarkBrush(Brush brush)
		{
			if (brush is SolidColorBrush scb)
			{
				var c = scb.Color;
				var luminance = (0.299 * c.R) + (0.587 * c.G) + (0.114 * c.B);
				return luminance < 128;
			}

			return true;
		}

		private static SolidColorBrush Brush(string hex)
		{
			var color = (Color)ColorConverter.ConvertFromString(hex);
			var brush = new SolidColorBrush(color);
			brush.Freeze();
			return brush;
		}

		private void OnLayoutPriorityChanged(object sender, RoutedEventArgs e)
		{
			menuBottomFullWidth.IsChecked = sender == menuBottomFullWidth;
			menuSidesFullHeight.IsChecked = sender == menuSidesFullHeight;
			menuDefaultPriority.IsChecked = sender == menuDefaultPriority;

			if (menuBottomFullWidth.IsChecked)
			{
				dockManager.LayoutPriority = DockLayoutPriority.BottomFullWidth;
			}
			else if (menuSidesFullHeight.IsChecked)
			{
				dockManager.LayoutPriority = DockLayoutPriority.SidesFullHeight;
			}
			else
			{
				dockManager.LayoutPriority = DockLayoutPriority.Default;
			}
		}

		private void OnThemeChanged(object sender, RoutedEventArgs e)
		{
			menuVs2026Dark.IsChecked = sender == menuVs2026Dark;
			menuVs2026Light.IsChecked = sender == menuVs2026Light;

			Theme theme;
			bool isDark;

			if (sender == menuVs2026Light)
			{
				theme = new VS2026LightTheme();
				isDark = false;
			}
			else
			{
				theme = new VS2026DarkTheme();
				isDark = true;
			}

			dockManager.Theme = theme;
			SetAppThemeResources(isDark);
			UpdateThemeColors();
		}

		private static void EnsureApplicationResources()
		{
			var appResources = Application.Current?.Resources;
			if (appResources == null || appResources.Contains("AvalonDockCodeAppResourcesLoaded"))
			{
				return;
			}

			appResources.MergedDictionaries.Add(new ResourceDictionary
			{
				Source = new Uri("pack://application:,,,/AvalonDockCodeApp;component/Views/AppResources.xaml", UriKind.Absolute)
			});
		}

		private void SetAppThemeResources(bool isDark)
		{
			var target = Application.Current?.Resources ?? Resources;
			if (isDark)
			{
				target["AppPanelBg"] = Brush("#252526");
				target["AppEditorBg"] = Brush("#1E1E1E");
				target["AppInputBg"] = Brush("#3C3C3C");
				target["AppInputBarBg"] = Brush("#2D2D2D");
				target["AppText"] = Brush("#CCCCCC");
				target["AppSubText"] = Brush("#808080");
				target["AppDimText"] = Brush("#555555");
				target["AppEditorText"] = Brush("#D4D4D4");
				target["AppLineNumbers"] = Brush("#858585");
				target["AppScrollbarBg"] = Brush("#2B2B2B");
				target["AppSelection"] = Brush("#094771");
			}
			else
			{
				target["AppPanelBg"] = Brush("#F5F5F5");
				target["AppEditorBg"] = Brush("#FFFFFF");
				target["AppInputBg"] = Brush("#FFFFFF");
				target["AppInputBarBg"] = Brush("#E8E8E8");
				target["AppText"] = Brush("#1E1E1E");
				target["AppSubText"] = Brush("#616161");
				target["AppDimText"] = Brush("#999999");
				target["AppEditorText"] = Brush("#1E1E1E");
				target["AppLineNumbers"] = Brush("#858585");
				target["AppScrollbarBg"] = Brush("#E0E0E0");
				target["AppSelection"] = Brush("#B4D8FD");
			}
		}

		private void UpdateThemeColors()
		{
			Dispatcher.BeginInvoke(
				DispatcherPriority.Loaded,
				new Action(() =>
				{
					bool isDark = IsDarkBrush(dockManager.Background);
					Foreground = isDark ? Brushes.White : Brushes.Black;
					UpdateTitleBarColor();
				}));
		}

		private void UpdateTitleBarColor()
		{
			var hwnd = new WindowInteropHelper(this).Handle;
			if (hwnd == IntPtr.Zero)
			{
				return;
			}

			bool isDark = IsDarkBrush(dockManager.Background);
			int darkMode = isDark ? 1 : 0;
			DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

			if (dockManager.Background is SolidColorBrush scb)
			{
				var c = scb.Color;
				int colorRef = c.R | (c.G << 8) | (c.B << 16);
				DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref colorRef, sizeof(int));
			}
		}

		private void OnExit(object sender, RoutedEventArgs e) => Close();

		private void OnSaveLayout(object sender, RoutedEventArgs e)
		{
			new XmlLayoutSerializer(dockManager).Serialize(LayoutFilePath);
		}

		private void OnLoadLayout(object sender, RoutedEventArgs e)
		{
			LoadLayout(LayoutFilePath);
		}

		private void OnLoadLayoutWithUnknownToolbox(object sender, RoutedEventArgs e)
		{
			if (!File.Exists(LayoutFilePath))
			{
				OnSaveLayout(sender, e);
			}

			var document = XDocument.Load(LayoutFilePath);
			var root = document.Root;
			if (root == null)
			{
				return;
			}

			var leftSide = root.Element("LeftSide");
			if (leftSide == null)
			{
				leftSide = new XElement("LeftSide");
				root.Add(leftSide);
			}

			var group = leftSide.Element("LayoutAnchorGroup");
			if (group == null)
			{
				group = new XElement("LayoutAnchorGroup");
				leftSide.Add(group);
			}

			group.Add(new XElement(
				"LayoutAnchorable",
				new XAttribute("Title", UnknownToolboxTitle),
				new XAttribute("ContentId", UnknownToolboxContentId)));

			document.Save(UnknownToolboxLayoutFilePath);
			LoadLayout(UnknownToolboxLayoutFilePath);
		}

		private void LoadLayout(string path)
		{
			if (!File.Exists(path) || DataContext is not ShellViewModel viewModel)
			{
				return;
			}

			var serializer = new XmlLayoutSerializer(dockManager);
			serializer.LayoutSerializationCallback += (_, args) =>
			{
				var toolbox = viewModel.LayoutService.Anchorables
					.OfType<IToolbox>()
					.FirstOrDefault(t => t.Id == args.Model.ContentId);

				if (toolbox != null)
				{
					args.Content = toolbox;
				}
			};

			serializer.Deserialize(path);
		}
	}
}