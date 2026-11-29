using System.Linq;
using System.Windows;
using AvalonDock.FrameWorklessMVVMTestApp.Dialogs;

namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// WPF implementation of <see cref="IDocumentClosePromptService"/> that centers <see cref="SaveChangesWindow"/>
	/// over whichever application window (main or floating) is currently active.
	/// </summary>
	public sealed class WpfDocumentClosePromptService : IDocumentClosePromptService
	{
		/// <inheritdoc/>
		public ClosePromptResult PromptSaveBeforeClose(string documentName)
		{
			var dialog = new SaveChangesWindow(documentName);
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
			return dialog.Result;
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