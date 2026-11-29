using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using AvalonDock.Core;
using AvalonDock.Mvvm;
using AvalonDockCodeApp.ViewModels;
using AvalonDockCodeApp.Views;
using Caliburn.Micro;

namespace AvalonDockCodeApp
{
	/// <summary>
	/// Caliburn.Micro bootstrapper composing <c>AvalonDockCodeApp</c> via <see cref="SimpleContainer"/>.
	/// </summary>
	public sealed class Bootstrapper : BootstrapperBase
	{
		private readonly SimpleContainer _container = new SimpleContainer();

		/// <summary>
		/// Initializes a new instance of the <see cref="Bootstrapper"/> class.
		/// </summary>
		public Bootstrapper()
		{
			Initialize();
		}

		/// <inheritdoc/>
		protected override void Configure()
		{
			_container.Instance(_container);
			_container
				.Singleton<IWindowManager, WindowManager>()
				.Singleton<IEventAggregator, EventAggregator>()
				.Singleton<ShellViewModel>()
				.Singleton<ShellView>();

			// Registration order determines initial sidebar button order per DockZone.
			RegisterToolbox<FolderExplorerViewModel>();
			RegisterToolbox<SearchViewModel>();
			RegisterToolbox<SourceControlViewModel>();
			RegisterToolbox<ProblemsViewModel>();
			RegisterToolbox<TerminalViewModel>();

			var toolboxes = _container.GetAllInstances(typeof(IToolbox)).Cast<IToolbox>().ToList();
			var layoutService = new DockLayoutService(toolboxes);
			layoutService.Layout.AllowFloatingWindows = true;
			layoutService.Layout.AllowDetachedWindows = true;

			_container.Instance<IDockLayoutService>(layoutService);
			_container.Instance(new SideToggleManager(layoutService));

			Coroutine.Completed += OnCoroutineCompleted;
		}

		/// <inheritdoc/>
		protected override object GetInstance(Type service, string key) => _container.GetInstance(service, key);

		/// <inheritdoc/>
		protected override IEnumerable<object> GetAllInstances(Type service) => _container.GetAllInstances(service);

		/// <inheritdoc/>
		protected override void BuildUp(object instance) => _container.BuildUp(instance);

		/// <inheritdoc/>
		protected override async void OnStartup(object sender, StartupEventArgs e)
		{
			await DisplayRootViewForAsync<ShellViewModel>();
		}

		/// <inheritdoc/>
		protected override void OnExit(object sender, EventArgs e)
		{
			foreach (var disposable in _container.GetAllInstances(typeof(IToolbox)).OfType<IDisposable>())
			{
				disposable.Dispose();
			}

			base.OnExit(sender, e);
		}

		private static void OnCoroutineCompleted(object? sender, ResultCompletionEventArgs e)
		{
			if (e.Error != null)
			{
				LogManager.GetLog(typeof(Bootstrapper)).Error(e.Error);
			}
		}

		private void RegisterToolbox<TToolbox>()
			where TToolbox : class, IToolbox
		{
			_container.Singleton<TToolbox>();
			_container.RegisterHandler(typeof(IToolbox), null, container => container.GetInstance(typeof(TToolbox), null));
		}
	}
}