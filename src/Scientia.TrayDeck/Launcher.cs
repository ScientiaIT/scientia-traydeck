using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Scientia.TrayDeck
{
    public sealed class LaunchFailure
    {
        public string EntryName;
        public string Message;
        /// <summary>Log para abrir desde la notificación, o null.</summary>
        public string LogFile;
    }

    /// <summary>Ejecuta las opciones del menú fuera del hilo de la interfaz.</summary>
    public sealed class Launcher
    {
        private const int ErrorCancelled = 1223; // El usuario rechazó el aviso de UAC.
        private const int LogsToKeep = 50;

        private readonly Action<LaunchFailure> _onFailure;

        /// <param name="onFailure">Se invoca desde un hilo secundario.</param>
        public Launcher(Action<LaunchFailure> onFailure)
        {
            _onFailure = onFailure;
        }

        public void Run(MenuEntry entry)
        {
            var thread = new Thread(() =>
            {
                try
                {
                    switch (entry.Type)
                    {
                        case EntryType.Folder: OpenFolder(entry); break;
                        case EntryType.App: StartApp(entry); break;
                        case EntryType.Link: OpenLink(entry); break;
                        case EntryType.Commands: RunCommands(entry); break;
                    }
                }
                catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled) { }
                catch (Exception ex)
                {
                    Fail(entry, ex.Message, null);
                }
            });
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA); // Lo requiere ShellExecute.
            thread.Start();
        }

        private void Fail(MenuEntry entry, string message, string log)
        {
            _onFailure(new LaunchFailure { EntryName = entry.Name, Message = message, LogFile = log });
        }

        public static string CleanPath(string path)
        {
            return Environment.ExpandEnvironmentVariables((path ?? "").Trim().Trim('"'));
        }

        private static void OpenFolder(MenuEntry e)
        {
            var path = CleanPath(e.Path);
            if (!Directory.Exists(path)) throw new DirectoryNotFoundException(L.T("error.folder") + " " + path);
            // La barra final evita que se confunda con un archivo "carpeta.exe".
            using (Process.Start(new ProcessStartInfo(path.TrimEnd('\\') + "\\") { UseShellExecute = true })) { }
        }

        private static void OpenLink(MenuEntry e)
        {
            Uri uri;
            if (!TryParseLink(e.Path, out uri)) throw new UriFormatException(L.T("error.url"));
            using (Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true })) { }
        }

        /// <summary>
        /// Acepta solo http y https. Sin protocolo asume https, o http si es la propia máquina ("localhost:4200").
        /// </summary>
        public static bool TryParseLink(string text, out Uri uri)
        {
            text = (text ?? "").Trim();
            if (text.IndexOf("://", StringComparison.Ordinal) < 0)
            {
                bool isLocal = text.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) || text.StartsWith("127.");
                text = (isLocal ? "http://" : "https://") + text;
            }
            return Uri.TryCreate(text, UriKind.Absolute, out uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static void StartApp(MenuEntry e)
        {
            var path = CleanPath(e.Path);
            var info = new ProcessStartInfo(path)
            {
                UseShellExecute = true, // Permite también documentos y accesos directos.
                Arguments = Environment.ExpandEnvironmentVariables(e.Arguments ?? ""),
                WorkingDirectory = AppDirectory(e, path)
            };
            if (e.Window == WindowMode.Minimized) info.WindowStyle = ProcessWindowStyle.Minimized;
            if (e.Window == WindowMode.Maximized) info.WindowStyle = ProcessWindowStyle.Maximized;
            if (e.RunAsAdmin) info.Verb = "runas";

            using (var process = Process.Start(info))
            {
                // Es null cuando ShellExecute reutiliza un proceso ya abierto.
                if (process != null && e.Window == WindowMode.Custom) PlaceWindow(process, e);
            }
        }

        private static string AppDirectory(MenuEntry e, string path)
        {
            if (!string.IsNullOrWhiteSpace(e.WorkingDirectory)) return CleanPath(e.WorkingDirectory);
            return File.Exists(path) && Path.IsPathRooted(path) ? Path.GetDirectoryName(path) : "";
        }

        /// <summary>Espera hasta 15 segundos la ventana principal y le aplica tamaño y posición.</summary>
        private static void PlaceWindow(Process process, MenuEntry e)
        {
            for (int i = 0; i < 150; i++)
            {
                process.Refresh();
                if (process.HasExited) return;
                var handle = process.MainWindowHandle;
                if (handle != IntPtr.Zero && NativeMethods.IsWindowVisible(handle))
                {
                    uint flags = NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE;
                    if (!e.SetPosition) flags |= NativeMethods.SWP_NOMOVE;
                    NativeMethods.ShowWindow(handle, NativeMethods.SW_RESTORE);
                    NativeMethods.SetWindowPos(handle, IntPtr.Zero, e.X, e.Y, e.Width, e.Height, flags);
                    return;
                }
                Thread.Sleep(100);
            }
        }

        private void RunCommands(MenuEntry e)
        {
            var dir = string.IsNullOrWhiteSpace(e.WorkingDirectory)
                ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
                : CleanPath(e.WorkingDirectory);
            if (!Directory.Exists(dir)) throw new DirectoryNotFoundException(L.T("error.folder") + " " + dir);

            var id = SafeName(e.Name) + "_" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            Directory.CreateDirectory(AppPaths.ScriptDir);
            var script = Path.Combine(AppPaths.ScriptDir, id + ScriptBuilder.Extension(e.Shell));
            File.WriteAllText(script, ScriptBuilder.Build(e, dir), ScriptBuilder.FileEncoding(e.Shell));

            string log = null;
            if (e.Hidden)
            {
                Directory.CreateDirectory(AppPaths.LogDir);
                PruneLogs();
                log = Path.Combine(AppPaths.LogDir, id + ".log");
                File.WriteAllText(log, Header(e, dir), new UTF8Encoding(true));
            }

            try
            {
                using (var process = Process.Start(BuildStartInfo(e, script, log)))
                {
                    process.WaitForExit();
                    int code = process.ExitCode;
                    if (log == null) return;
                    File.AppendAllText(log, "\r\n--- " + L.T("log.finished") + " " + DateTime.Now.ToString("HH:mm:ss") +
                                            " · " + L.T("log.exitcode") + " " + code + "\r\n");
                    if (code != 0) Fail(e, L.T("log.exitcode") + " " + code + ". " + L.T("notify.openlog"), log);
                }
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
            {
                if (log != null) File.Delete(log);
            }
            finally
            {
                TryDelete(script);
            }
        }

        private static ProcessStartInfo BuildStartInfo(MenuEntry e, string script, string log)
        {
            var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
            var cmd = Path.Combine(system, "cmd.exe");
            var powershell = Path.Combine(system, @"WindowsPowerShell\v1.0\powershell.exe");
            var powershellArgs = "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\"";

            ProcessStartInfo info;
            if (log != null)
            {
                // La redirección la hace cmd: .NET no puede capturar la salida de un proceso elevado.
                var inner = e.Shell == ShellKind.Cmd ? "\"" + script + "\"" : "\"" + powershell + "\" " + powershellArgs;
                info = new ProcessStartInfo(cmd, "/d /s /c \"" + inner + " <nul >>\"" + log + "\" 2>&1\"");
                info.CreateNoWindow = true;
                info.WindowStyle = ProcessWindowStyle.Hidden;
            }
            else if (e.Shell == ShellKind.Cmd) info = new ProcessStartInfo(cmd, "/d /s /c \"\"" + script + "\"\"");
            else info = new ProcessStartInfo(powershell, powershellArgs);

            // Con una consola visible, ShellExecute garantiza una ventana nueva.
            info.UseShellExecute = log == null || e.RunAsAdmin;
            if (e.RunAsAdmin) info.Verb = "runas";
            return info;
        }

        private static string Header(MenuEntry e, string dir)
        {
            var sb = new StringBuilder();
            sb.Append("--- ").Append(e.Name).Append(" · ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("\r\n");
            sb.Append("--- ").Append(e.Shell).Append(" · ").Append(dir).Append("\r\n\r\n");
            return sb.ToString();
        }

        private static string SafeName(string name)
        {
            // Solo letras y números: el nombre termina en una línea de comandos de cmd.
            var safe = new string((name ?? "").Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());
            return safe.Length > 40 ? safe.Substring(0, 40) : safe;
        }

        private static void PruneLogs()
        {
            var old = new DirectoryInfo(AppPaths.LogDir).GetFiles("*.log")
                .OrderByDescending(f => f.LastWriteTimeUtc).Skip(LogsToKeep - 1);
            foreach (var file in old) TryDelete(file.FullName);
        }

        /// <summary>Borra scripts que quedaron de un cierre inesperado.</summary>
        public static void CleanOldScripts()
        {
            if (!Directory.Exists(AppPaths.ScriptDir)) return;
            foreach (var file in new DirectoryInfo(AppPaths.ScriptDir).GetFiles())
                if (file.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-7)) TryDelete(file.FullName);
        }

        private static void TryDelete(string file)
        {
            try { File.Delete(file); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
