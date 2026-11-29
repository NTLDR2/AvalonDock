using System.Windows;
using System.Windows.Controls;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Selects the <see cref="Style"/> applied to generated <c>LayoutDocumentItem</c> and <c>LayoutAnchorableItem</c>
	/// containers based on ViewModel type.
	/// </summary>
	/// <remarks>
	/// <para>
	/// In AvalonDock v5, <c>LayoutItem.DataContext</c> is the <c>LayoutItem</c> wrapper itself while <c>LayoutItem.Model</c>
	/// holds the bound ViewModel. Container styles therefore bind metadata properties via <c>{Binding Model.Title}</c>,
	/// <c>{Binding Model.ContentId}</c>, <c>{Binding Model.CanClose}</c>, etc.
	/// </para>
	/// <para>
	/// Avoid two-way <c>Style</c> bindings on <c>Visibility</c>, <c>IsSelected</c>, or <c>IsActive</c>:
	/// <c>LayoutAnchorableItem.SetDefaultBindings()</c> and <c>LayoutItem.SetDefaultBindings()</c> assign those three
	/// properties as local values after applying the container style, shadowing any style setter binding.
	/// </para>
	/// </remarks>
	public class PanesStyleSelector : StyleSelector
	{
		/// <summary>
		/// Gets or sets the container style applied to <see cref="ToolViewModel"/> anchorables (<c>LayoutAnchorableItem</c>).
		/// </summary>
		public Style ToolStyle { get; set; }

		/// <summary>
		/// Gets or sets the container style applied to <see cref="FileViewModel"/> documents (<c>LayoutDocumentItem</c>).
		/// </summary>
		public Style FileStyle { get; set; }

		/// <inheritdoc/>
		public override Style SelectStyle(object item, DependencyObject container)
		{
			if (item is ToolViewModel)
			{
				return ToolStyle;
			}

			if (item is FileViewModel)
			{
				return FileStyle;
			}

			return base.SelectStyle(item, container);
		}
	}
}