using System;
using System.Diagnostics;
using System.Text;
using System.Windows.Threading;
using AvalonDock.Core;
using AvalonDockCodeApp.Boilerplate;

namespace AvalonDockCodeApp.ViewModels
{
	/// <summary>
	/// Interactive PowerShell terminal toolbox screen hosted in <see cref="DockZone.BottomRight"/>.
	/// </summary>
	public sealed class TerminalViewModel : ToolboxScreen, IDisposable
	{
		private readonly Dispatcher _dispatcher;
		private Process? _shellProcess;
		private string _output = string.Empty;
		private string _inputCommand = string.Empty;

		/// <summary>
		/// Initializes a new instance of the <see cref="TerminalViewModel"/> class.
		/// </summary>
		public TerminalViewModel()
		{
			Id = "Terminal";
			Title = "Terminal";
			ToolTipText = "Terminal (Ctrl+`)";
			Shortcut = "Ctrl+OemTilde";
			Zone = DockZone.BottomRight;
			IsOpenByDefault = true;
			Icon = ToolboxIcons.Terminal;

			_dispatcher = Dispatcher.CurrentDispatcher;
			StartShell();
		}

		/// <summary>Gets or sets the accumulated terminal output text.</summary>
		public string Output
		{
			get => _output;
			set => Set(ref _output, value);
		}

		/// <summary>Gets or sets the current command input line.</summary>
		public string InputCommand
		{
			get => _inputCommand;
			set => Set(ref _inputCommand, value);
		}

		/// <summary>Writes <see cref="InputCommand"/> to the interactive PowerShell process.</summary>
		public void SendCommand()
		{
			if (string.IsNullOrEmpty(InputCommand) || _shellProcess?.HasExited != false)
			{
				return;
			}

			AppendOutput($"> {InputCommand}");
			_shellProcess.StandardInput.WriteLine(InputCommand);
			InputCommand = string.Empty;
		}

		/// <summary>Clears the terminal output buffer.</summary>
		public void Clear()
		{
			Output = string.Empty;
		}

		/// <inheritdoc/>
		public void Dispose()
		{
			if (_shellProcess == null)
			{
				return;
			}

			try
			{
				_shellProcess.CancelOutputRead();
				_shellProcess.CancelErrorRead();
				if (!_shellProcess.HasExited)
				{
					_shellProcess.Kill();
					_shellProcess.WaitForExit(1000);
				}
			}
			catch
			{
			}
			finally
			{
				_shellProcess.Dispose();
				_shellProcess = null;
			}
		}

		private void StartShell()
		{
			try
			{
				_shellProcess = new Process
				{
					StartInfo = new ProcessStartInfo
					{
						FileName = "powershell",
						UseShellExecute = false,
						RedirectStandardInput = true,
						RedirectStandardOutput = true,
						RedirectStandardError = true,
						CreateNoWindow = true,
						StandardOutputEncoding = Encoding.UTF8,
						StandardErrorEncoding = Encoding.UTF8,
						WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
					},
					EnableRaisingEvents = true
				};

				_shellProcess.OutputDataReceived += (_, e) =>
				{
					if (e.Data != null)
					{
						AppendOutput(e.Data);
					}
				};

				_shellProcess.ErrorDataReceived += (_, e) =>
				{
					if (e.Data != null)
					{
						AppendOutput(e.Data);
					}
				};

				_shellProcess.Start();
				_shellProcess.BeginOutputReadLine();
				_shellProcess.BeginErrorReadLine();
			}
			catch (Exception ex)
			{
				Output = $"Failed to start shell: {ex.Message}\n";
			}
		}

		private void AppendOutput(string text)
		{
			_dispatcher.BeginInvoke(new Action(() => { Output += text + "\n"; }));
		}
	}
}