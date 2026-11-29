using System;
using System.Windows;

namespace AvalonDock.FrameWorklessMVVMTestApp.Dialogs
{
	/// <summary>
	/// System-default modal dialog displaying the architectural summary for <c>FrameWorklessMVVMTestApp</c>.
	/// </summary>
	public partial class AboutWindow : Window
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="AboutWindow"/> class with a default <see cref="AboutViewModel"/>.
		/// </summary>
		public AboutWindow()
			: this(new AboutViewModel())
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="AboutWindow"/> class bound to the specified <paramref name="viewModel"/>.
		/// </summary>
		/// <param name="viewModel">The <see cref="AboutViewModel"/> assigned prior to <see cref="InitializeComponent"/>.</param>
		public AboutWindow(AboutViewModel viewModel)
		{
			DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
			InitializeComponent();
		}

		/// <summary>
		/// Gets the bound <see cref="AboutViewModel"/>.
		/// </summary>
		public AboutViewModel ViewModel => DataContext as AboutViewModel;

		private void OnOkClick(object sender, RoutedEventArgs e)
		{
			Close();
		}
	}
}