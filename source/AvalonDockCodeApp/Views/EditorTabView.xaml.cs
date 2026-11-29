using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using AvalonDockCodeApp.ViewModels;
using ICSharpCode.AvalonEdit.Highlighting;

namespace AvalonDockCodeApp.Views
{
	/// <summary>
	/// Read-only AvalonEdit document view paired with <see cref="EditorTabViewModel"/>.
	/// </summary>
	public partial class EditorTabView : UserControl
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="EditorTabView"/> class.
		/// </summary>
		public EditorTabView()
		{
			InitializeComponent();
			DataContextChanged += OnDataContextChanged;
		}

		private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
		{
			if (e.OldValue is EditorTabViewModel oldVm)
			{
				oldVm.PropertyChanged -= OnEditorViewModelPropertyChanged;
			}

			if (e.NewValue is EditorTabViewModel vm)
			{
				vm.PropertyChanged += OnEditorViewModelPropertyChanged;
				ApplyDocumentToEditor(vm);
			}
		}

		private void OnEditorViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			if (sender is EditorTabViewModel vm &&
				(e.PropertyName == nameof(EditorTabViewModel.Content) ||
				 e.PropertyName == nameof(EditorTabViewModel.SyntaxHighlighting)))
			{
				ApplyDocumentToEditor(vm);
			}
		}

		private void ApplyDocumentToEditor(EditorTabViewModel vm)
		{
			Editor.Text = vm.Content;

			try
			{
				Editor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition(vm.SyntaxHighlighting);
			}
			catch
			{
				Editor.SyntaxHighlighting = null;
			}
		}
	}
}