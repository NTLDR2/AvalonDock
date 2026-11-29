using System;
using System.Windows.Input;

namespace AvalonDock.FrameWorklessMVVMTestApp
{
	/// <summary>
	/// Framework-neutral <see cref="ICommand"/> implementation supporting both WPF <see cref="CommandManager.RequerySuggested"/>
	/// and deterministic <see cref="RaiseCanExecuteChanged"/> notifications for unit tests.
	/// </summary>
	public class RelayCommand : ICommand
	{
		private readonly Action<object> _execute;
		private readonly Predicate<object> _canExecute;
		private event EventHandler _internalCanExecuteChanged;

		/// <summary>
		/// Initializes a new instance of the <see cref="RelayCommand"/> class for a parameterless action that can always execute.
		/// </summary>
		/// <param name="execute">The execution action.</param>
		public RelayCommand(Action execute)
			: this(execute, null)
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="RelayCommand"/> class for a parameterless action.
		/// </summary>
		/// <param name="execute">The execution action.</param>
		/// <param name="canExecute">The execution predicate, or <see langword="null"/> if always enabled.</param>
		public RelayCommand(Action execute, Func<bool> canExecute)
		{
			if (execute == null)
			{
				throw new ArgumentNullException(nameof(execute));
			}

			_execute = _ => execute();
			_canExecute = canExecute == null ? (Predicate<object>)null : _ => canExecute();
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="RelayCommand"/> class that can always execute.
		/// </summary>
		/// <param name="execute">The execution action.</param>
		public RelayCommand(Action<object> execute)
			: this(execute, null)
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="RelayCommand"/> class.
		/// </summary>
		/// <param name="execute">The execution action.</param>
		/// <param name="canExecute">The execution status predicate, or <see langword="null"/> if always enabled.</param>
		public RelayCommand(Action<object> execute, Predicate<object> canExecute)
		{
			_execute = execute ?? throw new ArgumentNullException(nameof(execute));
			_canExecute = canExecute;
		}

		/// <inheritdoc/>
		public event EventHandler CanExecuteChanged
		{
			add
			{
				_internalCanExecuteChanged += value;
				CommandManager.RequerySuggested += value;
			}
			remove
			{
				_internalCanExecuteChanged -= value;
				CommandManager.RequerySuggested -= value;
			}
		}

		/// <inheritdoc/>
		public bool CanExecute(object parameter)
		{
			return _canExecute?.Invoke(parameter) ?? true;
		}

		/// <inheritdoc/>
		public void Execute(object parameter)
		{
			_execute(parameter);
		}

		/// <summary>
		/// Explicitly notifies subscribers and WPF's <see cref="CommandManager"/> that <see cref="CanExecute"/> may have changed.
		/// </summary>
		public void RaiseCanExecuteChanged()
		{
			_internalCanExecuteChanged?.Invoke(this, EventArgs.Empty);
			CommandManager.InvalidateRequerySuggested();
		}
	}

	/// <summary>
	/// Strongly-typed framework-neutral <see cref="ICommand"/> implementation.
	/// </summary>
	/// <typeparam name="T">The command parameter type.</typeparam>
	public class RelayCommand<T> : ICommand
	{
		private readonly Action<T> _execute;
		private readonly Predicate<T> _canExecute;
		private event EventHandler _internalCanExecuteChanged;

		/// <summary>
		/// Initializes a new instance of the <see cref="RelayCommand{T}"/> class that can always execute.
		/// </summary>
		/// <param name="execute">The execution action.</param>
		public RelayCommand(Action<T> execute)
			: this(execute, null)
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="RelayCommand{T}"/> class.
		/// </summary>
		/// <param name="execute">The execution action.</param>
		/// <param name="canExecute">The execution status predicate, or <see langword="null"/> if always enabled.</param>
		public RelayCommand(Action<T> execute, Predicate<T> canExecute)
		{
			_execute = execute ?? throw new ArgumentNullException(nameof(execute));
			_canExecute = canExecute;
		}

		/// <inheritdoc/>
		public event EventHandler CanExecuteChanged
		{
			add
			{
				_internalCanExecuteChanged += value;
				CommandManager.RequerySuggested += value;
			}
			remove
			{
				_internalCanExecuteChanged -= value;
				CommandManager.RequerySuggested -= value;
			}
		}

		/// <inheritdoc/>
		public bool CanExecute(object parameter)
		{
			return TryConvertParameter(parameter, out var typed) && (_canExecute?.Invoke(typed) ?? true);
		}

		/// <inheritdoc/>
		public void Execute(object parameter)
		{
			if (TryConvertParameter(parameter, out var typed))
			{
				_execute(typed);
			}
		}

		/// <summary>
		/// Explicitly notifies subscribers and WPF's <see cref="CommandManager"/> that <see cref="CanExecute"/> may have changed.
		/// </summary>
		public void RaiseCanExecuteChanged()
		{
			_internalCanExecuteChanged?.Invoke(this, EventArgs.Empty);
			CommandManager.InvalidateRequerySuggested();
		}

		private static bool TryConvertParameter(object parameter, out T typedParameter)
		{
			if (parameter == null)
			{
				if (!typeof(T).IsValueType || Nullable.GetUnderlyingType(typeof(T)) != null)
				{
					typedParameter = default;
					return true;
				}

				typedParameter = default;
				return false;
			}

			if (parameter is T matched)
			{
				typedParameter = matched;
				return true;
			}

			typedParameter = default;
			return false;
		}
	}
}