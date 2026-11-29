using System.Linq;
using System.Windows;
using AvalonDock.FrameWorklessMVVMTestApp.Dialogs;

namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// WPF implementation of <see cref="IAboutDialogService"/> that centers <see cref="AboutWindow"/>
	/// over whichever application window (main, floating, or detached) is currently active.
	/// </summary>
	public sealed class WpfAboutDialogService : IAboutDialogService
	{
		/// <inheritdoc/>
		public void ShowAboutDialog()
		{
			var dialog = new AboutWindow(new AboutViewModel());
			var owner = InferActiveOwnerWindow(dialog);
			if (owner != null)
			{
				dialog.Owner = owner;
			}
			else
			{
				dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
			}

			_ = dialog.ShowDialog();
		}

		private static Window InferActiveOwnerWindow(Window dialogWindow)
		{
			var app = Application.Current;
			if (app == null)
			{
				return null;
			}

			var activeWindow = app.Windows
				.OfType<Window>()
				.FirstOrDefault(w => !ReferenceEquals(w, dialogWindow) && w.IsActive && w.IsLoaded);
			if (activeWindow != null)
			{
				return activeWindow;
			}

			if (app.MainWindow != null && !ReferenceEquals(app.MainWindow, dialogWindow) && app.MainWindow.IsLoaded)
			{
				return app.MainWindow;
			}

			return null;
		}
	}
}