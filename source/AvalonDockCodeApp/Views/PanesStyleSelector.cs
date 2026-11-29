using System.Windows;
using System.Windows.Controls;
using AvalonDock.Core;
using AvalonDockCodeApp.ViewModels;

namespace AvalonDockCodeApp.Views
{
	/// <summary>
	/// Selects the appropriate <c>LayoutItem</c> container style for toolboxes versus editor documents.
	/// </summary>
	public sealed class PanesStyleSelector : StyleSelector
	{
		/// <summary>Gets or sets the style applied to <see cref="IToolbox"/> anchorable items.</summary>
		public Style? ToolboxStyle { get; set; }

		/// <summary>Gets or sets the style applied to <see cref="EditorTabViewModel"/> document items.</summary>
		public Style? DocumentStyle { get; set; }

		/// <inheritdoc/>
		public override Style? SelectStyle(object item, DependencyObject container)
		{
			if (item is IToolbox)
			{
				return ToolboxStyle;
			}

			if (item is EditorTabViewModel)
			{
				return DocumentStyle;
			}

			return base.SelectStyle(item, container);
		}
	}
}