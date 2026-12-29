using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Scientia.TrayDeck
{
    /// <summary>
    /// Convierte la lista de comandos en un script. Todos los comandos corren en la misma sesión,
    /// así que "cd" o las variables de entorno se mantienen de una línea a la siguiente.
    /// </summary>
    public static class ScriptBuilder
    {
        public static string Extension(ShellKind shell)
        {
            return shell == ShellKind.Cmd ? ".cmd" : ".ps1";
        }

        /// <summary>cmd no tolera BOM; PowerShell 5.1 lo necesita para reconocer UTF-8.</summary>
        public static Encoding FileEncoding(ShellKind shell)
        {
            return new UTF8Encoding(shell == ShellKind.PowerShell);
        }

        public static string Build(MenuEntry e, string workingDirectory)
        {
            return e.Shell == ShellKind.Cmd ? BuildCmd(e, workingDirectory) : BuildPowerShell(e, workingDirectory);
        }

        private static string BuildCmd(MenuEntry e, string dir)
        {
            var sb = new StringBuilder();
            Action<string> line = s => sb.Append(s).Append("\r\n");

            line("@echo off");
            line("chcp 65001 >nul");
            // pushd en lugar de cd: también acepta rutas de red.
            line("pushd \"" + dir.Replace("%", "%%") + "\"");
            line("if not \"%errorlevel%\"==\"0\" goto :traydeck_failed");
            foreach (var command in Lines(e.Commands))
            {
                line(CallIfBatch(command, dir));
                if (e.StopOnError && !command.EndsWith("^"))
                    line("if not \"%errorlevel%\"==\"0\" goto :traydeck_failed");
            }
            line("set \"TRAYDECK_CODE=%errorlevel%\"");
            line("goto :traydeck_end");
            line(":traydeck_failed");
            line("set \"TRAYDECK_CODE=%errorlevel%\"");
            line("echo.");
            line("echo [" + AppPaths.AppName + "] " + L.T("script.stopped") + " %TRAYDECK_CODE%");
            // Con error, una consola visible siempre espera: si no, el mensaje se pierde.
            if (!e.KeepOpen && !e.Hidden) line("pause");
            line(":traydeck_end");
            if (e.KeepOpen && !e.Hidden) line("pause");
            line("exit %TRAYDECK_CODE%");
            return sb.ToString();
        }

        private static string BuildPowerShell(MenuEntry e, string dir)
        {
            var sb = new StringBuilder();
            Action<string> line = s => sb.Append(s).Append("\r\n");

            line("[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false");
            line("$global:LASTEXITCODE = 0");
            var setLocation = "Set-Location -LiteralPath '" + dir.Replace("'", "''") + "'";

            if (e.StopOnError)
            {
                line("$traydeckCode = 0");
                line("try {");
                line("$ErrorActionPreference = 'Stop'");
                line(setLocation);
                foreach (var command in Lines(e.Commands))
                {
                    line(command);
                    // Los programas externos no lanzan excepciones: hay que mirar su código de salida.
                    if (!command.EndsWith("`"))
                        line("if ($global:LASTEXITCODE -ne 0) { throw \"" + L.T("script.exitcode") + " $global:LASTEXITCODE\" }");
                }
                line("} catch {");
                line("$traydeckCode = if ($global:LASTEXITCODE) { $global:LASTEXITCODE } else { 1 }");
                line("Write-Host \"`n[" + AppPaths.AppName + "] $_\"");
                line("}");
            }
            else
            {
                // Sin try: un error dentro de un try saltearía los comandos restantes.
                line(setLocation);
                foreach (var command in Lines(e.Commands)) line(command);
                line("$traydeckCode = $global:LASTEXITCODE");
            }
            var pause = "[void](Read-Host '" + L.T("script.pressenter") + "')";
            if (e.KeepOpen && !e.Hidden) line(pause);
            else if (e.StopOnError && !e.Hidden) line("if ($traydeckCode -ne 0) { " + pause + " }");
            line("exit $traydeckCode");
            return sb.ToString();
        }

        private static IEnumerable<string> Lines(IEnumerable<string> commands)
        {
            foreach (var c in commands)
                if (!string.IsNullOrWhiteSpace(c)) yield return c.TrimEnd();
        }

        /// <summary>
        /// Un .bat o .cmd invocado sin "call" no devuelve el control y los comandos siguientes
        /// nunca se ejecutan. Pasa con npm, ng, yarn y otros que en Windows son archivos .cmd.
        /// </summary>
        private static string CallIfBatch(string command, string dir)
        {
            var text = command.TrimStart();
            string program;
            if (text.StartsWith("\""))
            {
                int end = text.IndexOf('"', 1);
                if (end < 0) return command;
                program = text.Substring(1, end - 1);
            }
            else
            {
                int end = text.IndexOfAny(new[] { ' ', '\t', '&', '|', '<', '>', '(', ')', ';', ',', '=' });
                program = end < 0 ? text : text.Substring(0, end);
            }
            return IsBatch(Environment.ExpandEnvironmentVariables(program), dir) ? "call " + text : command;
        }

        private static bool IsBatch(string program, string dir)
        {
            if (program.Length == 0 || program.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || program.IndexOfAny(new[] { '*', '?', '@', ':' }) == 0)
                return false;
            try
            {
                var ext = Path.GetExtension(program).ToLowerInvariant();
                if (ext == ".bat" || ext == ".cmd") return true;
                if (ext == ".exe" || ext == ".com") return false;

                var folders = new List<string> { dir };
                if (program.IndexOfAny(new[] { '\\', '/' }) < 0)
                    folders.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator));

                foreach (var folder in folders)
                {
                    if (string.IsNullOrWhiteSpace(folder)) continue;
                    var candidate = Path.Combine(folder.Trim().Trim('"'), program);
                    if (File.Exists(candidate + ".com") || File.Exists(candidate + ".exe")) return false;
                    if (File.Exists(candidate + ".bat") || File.Exists(candidate + ".cmd")) return true;
                }
            }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            return false;
        }
    }
}
