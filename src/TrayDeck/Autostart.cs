using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Scientia.TrayDeck
{
    /// <summary>Inicio con Windows para el usuario actual, sin permisos de administrador.</summary>
    public static class Autostart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        // Acá anota Windows cuando se deshabilita un programa desde el Administrador de tareas.
        private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        private static string Command
        {
            get { return "\"" + Application.ExecutablePath + "\""; }
        }

        public static bool IsEnabled()
        {
            using (var run = Registry.CurrentUser.OpenSubKey(RunKey))
                if (run == null || !(run.GetValue(AppPaths.AppName) is string)) return false;

            using (var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey))
            {
                var state = approved == null ? null : approved.GetValue(AppPaths.AppName) as byte[];
                return state == null || state.Length == 0 || (state[0] & 1) == 0; // Impar = deshabilitado.
            }
        }

        public static void Set(bool enabled)
        {
            using (var run = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled) run.SetValue(AppPaths.AppName, Command);
                else run.DeleteValue(AppPaths.AppName, false);
            }
            using (var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, true))
                if (approved != null) approved.DeleteValue(AppPaths.AppName, false);
        }

        /// <summary>Si el ejecutable se movió, actualiza la ruta registrada.</summary>
        public static void RepairPath()
        {
            using (var run = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                var current = run == null ? null : run.GetValue(AppPaths.AppName) as string;
                if (current != null && !File.Exists(current.Trim('"'))) run.SetValue(AppPaths.AppName, Command);
            }
        }
    }
}
