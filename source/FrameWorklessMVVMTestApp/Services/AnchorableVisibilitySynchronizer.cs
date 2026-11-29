using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using AvalonDock.Layout;

namespace AvalonDock.FrameWorklessMVVMTestApp.Services
{
	/// <summary>
	/// Keeps <see cref="ToolViewModel.IsVisible"/> and the effective visibility of its matching
	/// <see cref="LayoutAnchorable"/> synchronized in both directions using pure WPF / AvalonDock events
	/// (zero external behavior packages).
	/// </summary>
	/// <remarks>
	/// <para>
	/// Why not a two-way <c>Visibility</c> binding in <c>PanesStyleSelector.ToolStyle</c>?
	/// <c>LayoutAnchorableItem.SetDefaultBindings()</c> assigns <c>Visibility</c> as a local dependency property value
	/// after applying the container style, shadowing any style setter binding.
	/// </para>
	/// <para>
	/// Effective visibility also accounts for AvalonDock v5's standalone <c>DetachedAnchorableWindow</c> ("Window" mode),
	/// where <c>DetachAnchorableToWindow</c> parks the <see cref="LayoutAnchorable"/> in <c>LayoutRoot.Hidden</c>
	/// (<c>anchorable.IsVisible == false</c>) while setting <c>anchorable.IsDetached = true</c>.
	/// </para>
	/// </remarks>
	public sealed class AnchorableVisibilitySynchronizer : IDisposable
	{
		private readonly DockingManager _dockingManager;
		private readonly Dictionary<LayoutAnchorable, ToolViewModel> _trackedAnchorables =
			new Dictionary<LayoutAnchorable, ToolViewModel>();
		private readonly HashSet<ToolViewModel> _observedTools =
			new HashSet<ToolViewModel>();
		private LayoutRoot _currentLayout;
		private bool _isSyncing;
		private bool _isScanPending;
		private bool _isDisposed;

		/// <summary>
		/// Initializes a new instance of the <see cref="AnchorableVisibilitySynchronizer"/> class.
		/// </summary>
		/// <param name="dockingManager">The <see cref="DockingManager"/> whose anchorable tools are synchronized.</param>
		public AnchorableVisibilitySynchronizer(DockingManager dockingManager)
		{
			_dockingManager = dockingManager ?? throw new ArgumentNullException(nameof(dockingManager));

			_dockingManager.Loaded += OnDockingManagerLoaded;
			_dockingManager.LayoutChanging += OnLayoutChanging;
			_dockingManager.LayoutChanged += OnLayoutChanged;

			HookLayout(_dockingManager.Layout);
			if (_dockingManager.IsLoaded)
			{
				Scan(layoutWins: false);
			}
			else
			{
				ScheduleScan();
			}
		}

		/// <inheritdoc/>
		public void Dispose()
		{
			if (_isDisposed)
			{
				return;
			}

			_isDisposed = true;
			_dockingManager.Loaded -= OnDockingManagerLoaded;
			_dockingManager.LayoutChanging -= OnLayoutChanging;
			_dockingManager.LayoutChanged -= OnLayoutChanged;

			UnhookLayout();
			UntrackAllAnchorables();

			foreach (var tool in _observedTools)
			{
				tool.PropertyChanged -= OnToolPropertyChanged;
			}

			_observedTools.Clear();
			GC.SuppressFinalize(this);
		}

		private bool IsEffectivelyVisible(LayoutAnchorable anchorable)
		{
			return anchorable != null &&
				(anchorable.IsVisible || anchorable.IsDetached || _dockingManager.IsDetached(anchorable));
		}

		private void OnDockingManagerLoaded(object sender, RoutedEventArgs e)
		{
			Scan(layoutWins: false);
		}

		private void OnLayoutChanging(object sender, EventArgs e)
		{
			UnhookLayout();
			UntrackAllAnchorables();
		}

		private void OnLayoutChanged(object sender, EventArgs e)
		{
			HookLayout(_dockingManager.Layout);
			Scan(layoutWins: true);
		}

		private void HookLayout(LayoutRoot layout)
		{
			_currentLayout = layout;
			if (_currentLayout != null)
			{
				_currentLayout.ElementAdded += OnElementAdded;
			}
		}

		private void UnhookLayout()
		{
			if (_currentLayout != null)
			{
				_currentLayout.ElementAdded -= OnElementAdded;
				_currentLayout = null;
			}
		}

		private void OnElementAdded(object sender, LayoutElementEventArgs e)
		{
			if (e.Element is LayoutAnchorable)
			{
				ScheduleScan();
			}
		}

		private void ScheduleScan()
		{
			if (_isScanPending || _isDisposed)
			{
				return;
			}

			_isScanPending = true;
			_dockingManager.Dispatcher.BeginInvoke(
				DispatcherPriority.Loaded,
				new Action(() =>
				{
					_isScanPending = false;
					if (!_isDisposed)
					{
						Scan(layoutWins: false);
					}
				}));
		}

		private void Scan(bool layoutWins)
		{
			var layout = _dockingManager.Layout;
			if (layout == null || _isDisposed)
			{
				return;
			}

			var untracked = layout.Descendents()
				.OfType<LayoutAnchorable>()
				.Where(a => a.Content is ToolViewModel && !_trackedAnchorables.ContainsKey(a))
				.ToList();

			foreach (var anchorable in untracked)
			{
				var tool = (ToolViewModel)anchorable.Content;
				_trackedAnchorables.Add(anchorable, tool);
				anchorable.IsVisibleChanged += OnAnchorableIsVisibleChanged;
				anchorable.PropertyChanged += OnAnchorablePropertyChanged;

				if (_observedTools.Add(tool))
				{
					tool.PropertyChanged += OnToolPropertyChanged;
				}

				if (layoutWins)
				{
					SyncViewModel(tool, IsEffectivelyVisible(anchorable));
				}
				else
				{
					SyncAnchorable(anchorable, tool.IsVisible);
				}
			}
		}

		private void UntrackAllAnchorables()
		{
			foreach (var anchorable in _trackedAnchorables.Keys)
			{
				anchorable.IsVisibleChanged -= OnAnchorableIsVisibleChanged;
				anchorable.PropertyChanged -= OnAnchorablePropertyChanged;
			}

			_trackedAnchorables.Clear();
		}

		private void OnAnchorableIsVisibleChanged(object sender, EventArgs e)
		{
			if (_isSyncing || !(sender is LayoutAnchorable anchorable))
			{
				return;
			}

			if (_trackedAnchorables.TryGetValue(anchorable, out var tool))
			{
				SyncViewModel(tool, IsEffectivelyVisible(anchorable));
			}
		}

		private void OnAnchorablePropertyChanged(object sender, PropertyChangedEventArgs e)
		{
			if (_isSyncing ||
				e.PropertyName != nameof(LayoutAnchorable.IsDetached) ||
				!(sender is LayoutAnchorable anchorable))
			{
				return;
			}

			if (_trackedAnchorables.TryGetValue(anchorable, out var tool))
			{
				SyncViewModel(tool, IsEffectivelyVisible(anchorable));
			}
		}

		private void OnToolPropertyChanged(object sender, PropertyChangedEventArgs e)
		{
			if (_isSyncing ||
				e.PropertyName != nameof(ToolViewModel.IsVisible) ||
				!(sender is ToolViewModel tool))
			{
				return;
			}

			var matchingAnchorables = _trackedAnchorables
				.Where(pair => ReferenceEquals(pair.Value, tool))
				.Select(pair => pair.Key)
				.ToList();

			foreach (var anchorable in matchingAnchorables)
			{
				SyncAnchorable(anchorable, tool.IsVisible);
			}
		}

		private void SyncViewModel(ToolViewModel tool, bool isVisible)
		{
			if (tool.IsVisible == isVisible)
			{
				return;
			}

			_isSyncing = true;
			try
			{
				tool.IsVisible = isVisible;
			}
			finally
			{
				_isSyncing = false;
			}
		}

		private void SyncAnchorable(LayoutAnchorable anchorable, bool shouldBeVisible)
		{
			_isSyncing = true;
			try
			{
				var currentlyVisible = IsEffectivelyVisible(anchorable);
				if (shouldBeVisible && !currentlyVisible && anchorable.IsHidden)
				{
					anchorable.Show();
				}
				else if (!shouldBeVisible && currentlyVisible)
				{
					anchorable.Hide();
				}
			}
			finally
			{
				_isSyncing = false;
			}
		}
	}
}