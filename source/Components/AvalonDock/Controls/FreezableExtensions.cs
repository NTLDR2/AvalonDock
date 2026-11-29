using System.Windows;

namespace AvalonDock.Controls
{
	/// <summary>
	/// Helpers for creating frozen <see cref="Freezable"/> drawing resources (brushes, pens, geometries, transforms).
	/// </summary>
	/// <remarks>
	/// A frozen <see cref="Freezable"/> is immutable: WPF does not track the elements that use it, raises no change
	/// notifications for it, and lets it be used from any thread. Constant drawing resources that AvalonDock creates
	/// in code are therefore frozen before use, which removes that per-consumer bookkeeping from layout and rendering.
	/// </remarks>
	internal static class FreezableExtensions
	{
		/// <summary>
		/// Freezes <paramref name="freezable"/> when it can be frozen and returns it.
		/// </summary>
		/// <typeparam name="T">The <see cref="Freezable"/> type.</typeparam>
		/// <param name="freezable">The object to freeze.</param>
		/// <returns>The same instance, frozen when <see cref="Freezable.CanFreeze"/> allows it.</returns>
		internal static T Frozen<T>(this T freezable)
			where T : Freezable
		{
			if (freezable != null && !freezable.IsFrozen && freezable.CanFreeze)
			{
				freezable.Freeze();
			}

			return freezable;
		}
	}
}