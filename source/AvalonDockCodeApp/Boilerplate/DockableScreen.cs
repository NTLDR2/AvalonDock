// BOILERPLATE - exists only because no Caliburn.Micro <-> AvalonDock base class library ships today.
// Sample-internal; not a supported API. Planned Phase 3 BCL (ROADMAP.md) will replace this folder.
using AvalonDock.Core;
using Caliburn.Micro;

namespace AvalonDockCodeApp.Boilerplate
{
	/// <summary>
	/// A Caliburn.Micro <see cref="Screen"/> that is also an AvalonDock <see cref="IDockable"/>.
	/// </summary>
	public abstract class DockableScreen : Screen, IDockable
	{
		private string _id = string.Empty;
		private string _title = string.Empty;
		private object? _context;
		private IDockable? _owner;
		private IFactory? _factory;
		private bool _canClose = true;
		private bool _canPin = true;
		private bool _canFloat = true;
		private bool _canDrag = true;
		private bool _canDrop = true;
		private bool _isModified;
		private bool _isDockActive;
		private DockState _dockState = DockState.Docked;

		/// <inheritdoc/>
		public string Id
		{
			get => _id;
			set => Set(ref _id, value ?? string.Empty);
		}

		/// <inheritdoc/>
		public override string DisplayName
		{
			get => _title;
			set
			{
				if (Set(ref _title, value ?? string.Empty))
				{
					NotifyOfPropertyChange(nameof(Title));
				}
			}
		}

		/// <inheritdoc/>
		public string Title
		{
			get => DisplayName;
			set => DisplayName = value;
		}

		/// <inheritdoc/>
		public object? Context
		{
			get => _context;
			set => Set(ref _context, value);
		}

		/// <inheritdoc/>
		public IDockable? Owner
		{
			get => _owner;
			set => Set(ref _owner, value);
		}

		/// <inheritdoc/>
		public IFactory? Factory
		{
			get => _factory;
			set => Set(ref _factory, value);
		}

		/// <inheritdoc/>
		public bool CanClose
		{
			get => _canClose;
			set => Set(ref _canClose, value);
		}

		/// <inheritdoc/>
		public bool CanPin
		{
			get => _canPin;
			set => Set(ref _canPin, value);
		}

		/// <inheritdoc/>
		public bool CanFloat
		{
			get => _canFloat;
			set => Set(ref _canFloat, value);
		}

		/// <inheritdoc/>
		public bool CanDrag
		{
			get => _canDrag;
			set => Set(ref _canDrag, value);
		}

		/// <inheritdoc/>
		public bool CanDrop
		{
			get => _canDrop;
			set => Set(ref _canDrop, value);
		}

		/// <inheritdoc/>
		public bool IsModified
		{
			get => _isModified;
			set => Set(ref _isModified, value);
		}

		/// <summary>
		/// Gets a value indicating whether this item currently has AvalonDock focus (<see cref="IDockable.IsActive"/>).
		/// </summary>
		public bool IsDockActive
		{
			get => _isDockActive;
			private set => Set(ref _isDockActive, value);
		}

		/// <inheritdoc/>
		public DockState DockState
		{
			get => _dockState;
			set => Set(ref _dockState, value);
		}

		/// <inheritdoc/>
		bool IDockable.IsActive
		{
			get => IsDockActive;
			set => IsDockActive = value;
		}

		/// <inheritdoc/>
		bool IDockable.OnClose() => CanClose;

		/// <inheritdoc/>
		void IDockable.OnSelected() => OnDockSelected();

		/// <summary>
		/// Invoked when the dockable receives focus in the docking layout.
		/// </summary>
		protected virtual void OnDockSelected()
		{
		}
	}
}