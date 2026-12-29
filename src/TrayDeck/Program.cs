using System;
using System.Threading;
using System.Windows.Forms;

namespace Scientia.TrayDeck
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // Una sola instancia: abrirla de nuevo muestra la configuración de la que ya está corriendo.
            bool isFirst;
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + AppPaths.AppName, out isFirst))
            {
                if (!isFirst)
                {
                    signal.Set();
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var context = new TrayContext())
                {
                    var registration = ThreadPool.RegisterWaitForSingleObject(
                        signal, (s, timedOut) => context.RequestSettings(), null, Timeout.Infinite, false);
                    Application.Run(context);
                    registration.Unregister(null);
                }
            }
        }
    }
}
