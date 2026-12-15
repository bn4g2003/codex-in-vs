using System;
using System.ComponentModel.Design;
using System.IO;
using Microsoft.VisualStudio.Shell.ServiceBroker;
using Microsoft.ServiceHub.Framework;
using Microsoft.VisualStudio.Terminal;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace evd
{
    [Guid("f60c73d2-99fa-4714-a20f-e977508615a1")]
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [ProvideMenuResource("Menus.ctmenu", 5)]
    public sealed class AssistantPackage : AsyncPackage
    {
        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            var commands = (OleMenuCommandService)await GetServiceAsync(typeof(IMenuCommandService));
            commands?.AddCommand(new MenuCommand(OpenTerminal,
                new CommandID(new Guid("37f185a7-4ef9-475d-8c1e-e6f888ac236c"), 0x0100)));
        }


        private Guid terminalId;
        private string terminalDirectory;
        private bool opening;

        private void OpenTerminal(object sender, EventArgs args)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (opening)
                return;

            opening = true;
            _ = JoinableTaskFactory.RunAsync(async () =>
            {
                try
                {
                    await ShowTerminalAsync();
                }
                catch (Exception error)
                {
                    await JoinableTaskFactory.SwitchToMainThreadAsync();
                    VsShellUtilities.ShowMessageBox(this, error.Message, "evd",
                        OLEMSGICON.OLEMSGICON_CRITICAL, OLEMSGBUTTON.OLEMSGBUTTON_OK, OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
                }
                finally
                {
                    opening = false;
                }
            });
        }

        private async Task ShowTerminalAsync()
        {
            var service = await GetServiceAsync(typeof(SVsSolution));
            await JoinableTaskFactory.SwitchToMainThreadAsync(DisposalToken);
            var solution = (IVsSolution)service;
            solution.GetSolutionInfo(out var directory, out _, out _);
            if (!Directory.Exists(directory))
            {
                using (var picker = new System.Windows.Forms.FolderBrowserDialog { Description = "Choose a workspace for Codex" })
                {
                    if (picker.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                        return;
                    directory = picker.SelectedPath;
                }
            }

            var container = (IBrokeredServiceContainer)await GetServiceAsync(typeof(SVsBrokeredServiceContainer));
            var broker = container?.GetFullAccessServiceBroker() ?? throw new InvalidOperationException("Service broker unavailable.");
#pragma warning disable ISB001 // The proxy is disposed via IDisposable below.
            var terminal = await broker.GetProxyAsync<ITerminalService>(
                TerminalServiceDescriptors.TerminalServiceDescriptor, cancellationToken: DisposalToken);
#pragma warning restore ISB001
            using var connection = terminal as IDisposable;
            await JoinableTaskFactory.SwitchToMainThreadAsync(DisposalToken);
            if (terminal == null)
                throw new InvalidOperationException("Visual Studio Terminal is unavailable.");

            if (string.Equals(directory, terminalDirectory, StringComparison.OrdinalIgnoreCase))
            {
                var existing = await terminal.GetTerminalGuidsAsync(DisposalToken);
                if (System.Linq.Enumerable.Contains(existing, terminalId))
                {
                    await terminal.ShowAsync(terminalId, DisposalToken);
                    return;
                }
            }

            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var profileDirectory = Path.Combine(local, "evd", "Profile");
            var previous = Path.Combine(local, "SolutionAssistant", "Profile");
            if (!Directory.Exists(profileDirectory) && Directory.Exists(previous))
                profileDirectory = previous;

            Directory.CreateDirectory(profileDirectory);
            var installDirectory = Path.GetDirectoryName(typeof(AssistantPackage).Assembly.Location);
            var title = "evd · " + new DirectoryInfo(directory).Name;
            var shell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
            string executable = Path.Combine(installDirectory, "runtime", "bin", "codex.exe").Replace("'", "''");
            string home = profileDirectory.Replace("'", "''");
            string workspace = directory.Replace("'", "''");
            string script = $"Set-Location -LiteralPath '{workspace}' -ErrorAction Stop; $env:TERM='xterm-256color'; $env:CODEX_HOME='{home}'; " +
                $"& '{executable}' --no-daemon --sandbox workspace-write --ask-for-approval on-request -c 'tui.status_line=[]'; " +
                "if ($LASTEXITCODE -ne 0) { Read-Host 'Codex exited. Press Enter to close' }";
            var profile = new ProfileConfig(title, shell,
                "-NoLogo -NoProfile -EncodedCommand " + Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script)), false);
            terminal.AddCachedProfile(profile);
            terminalId = await terminal.CreateTerminalAsync(DisposalToken, title, profile);
            terminalDirectory = directory;
            await terminal.ShowAsync(terminalId, DisposalToken);
        }
    }
}
