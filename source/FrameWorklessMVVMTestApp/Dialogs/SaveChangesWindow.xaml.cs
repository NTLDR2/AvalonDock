using System.Windows;
using AvalonDock.FrameWorklessMVVMTestApp.Services;

namespace AvalonDock.FrameWorklessMVVMTestApp.Dialogs
{
	/// <summary>
	/// System-default modal confirmation dialog asking whether to save, discard, or cancel closing a modified document.
	/// </summary>
	public partial class SaveChangesWindow : Window
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="SaveChangesWindow"/> class.
		/// </summary>
		/// <param name="documentName">The display name of the modified document.</param>
		public SaveChangesWindow(string documentName)
		{
			InitializeComponent();
			var displayName = string.IsNullOrWhiteSpace(documentName) ? "Noname" : documentName;
			MessageTextBlock.Text = $"Save changes to '{displayName}'?";
		}

		/// <summary>
		/// Gets the user's selected <see cref="ClosePromptResult"/> (defaults to <see cref="ClosePromptResult.Cancel"/>).
		/// </summary>
		public ClosePromptResult Result { get; private set; } = ClosePromptResult.Cancel;

		private void OnSaveClick(object sender, RoutedEventArgs e)
		{
			Result = ClosePromptResult.Save;
			DialogResult = true;
		}

		private void OnDiscardClick(object sender, RoutedEventArgs e)
		{
			Result = ClosePromptResult.Discard;
			DialogResult = false;
		}

		private void OnCancelClick(object sender, RoutedEventArgs e)
		{
			Result = ClosePromptResult.Cancel;
			DialogResult = false;
		}
	}
}