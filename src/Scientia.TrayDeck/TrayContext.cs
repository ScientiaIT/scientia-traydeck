using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Scientia.TrayDeck
{
    /// <summary>Ícono del systray y su menú. No hay ventana principal: la configuración se crea a demanda.</summary>
    public sealed class TrayContext : ApplicationContext
    {
        private readonly Icon _icon = new Icon(typeof(TrayContext), "app.ico");
        private readonly NotifyIcon _tray;
        private readonly Control _ui = new Control(); // Para volver al hilo de la interfaz.
        private readonly HotkeyManager _hotkeys;
        private readonly Launcher _launcher;
        private AppConfig _config;
        private SettingsForm _settings;
        private AboutForm _about;
        private string _notificationLog;

        public TrayContext()
        {
            bool firstRun = !File.Exists(AppPaths.ConfigFile);
            string loadError = null;
            try
            {
                _config = firstRun ? new AppConfig() : ConfigStore.Load(AppPaths.ConfigFile);
            }
            catch (Exception ex)
            {
                _config = new AppConfig();
                loadError = ex.GetBaseException().Message;
            }
            L.Use(_config.Language);

            _ui.CreateControl();
            var handle = _ui.Handle; // Fuerza la creación en este hilo.
            _launcher = new Launcher(f => _ui.BeginInvoke(new Action(() => ShowFailure(f))));
            _hotkeys = new HotkeyManager(_launcher.Run);

            _tray = new NotifyIcon
            {
                // Sin pedir el tamaño, Windows achicaría la imagen de 32 px en vez de usar la dibujada para la bandeja.
                Icon = new Icon(_icon, SystemInformation.SmallIconSize),
                Text = AppPaths.AppName,
                Visible = true
            };
            _tray.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) ShowMenu(); };
            _tray.BalloonTipClicked += (s, e) => { if (_notificationLog != null) OpenPath(_notificationLog); };

            ApplyConfig();
            Launcher.CleanOldScripts();

            if (loadError != null)
            {
                var backup = AppPaths.ConfigFile + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
                File.Copy(AppPaths.ConfigFile, backup, true);
                MessageBox.Show(L.T("error.config") + "\n\n" + backup + "\n\n" + loadError,
                    AppPaths.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            if (firstRun)
            {
                Autostart.Set(true);
                ConfigStore.Save(_config, AppPaths.ConfigFile);
                OpenSettings();
            }
            else Autostart.RepairPath();
        }

        /// <summary>Puede llamarse desde cualquier hilo.</summary>
        public void RequestSettings()
        {
            _ui.BeginInvoke(new Action(OpenSettings));
        }

        private void ApplyConfig()
        {
            L.Use(_config.Language);
            var previous = _tray.ContextMenuStrip;
            _tray.ContextMenuStrip = BuildMenu(_config.Items);
            if (previous != null) DisposeMenu(previous);
            RegisterHotkeys();
        }

        private void RegisterHotkeys()
        {
            var failed = _hotkeys.Register(EntryTree.All(_config.Items));
            if (failed.Count > 0) Notify(AppPaths.AppName, L.T("notify.hotkeys") + "\n" + string.Join("\n", failed), null);
        }

        // --- Menú ---

        public ContextMenuStrip BuildMenu(List<MenuEntry> items)
        {
            var menu = new ContextMenuStrip();
            AddItems(menu.Items, items);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("menu.settings"), null, (s, e) => OpenSettings());
            menu.Items.Add(L.T("menu.logs"), null, (s, e) =>
            {
                Directory.CreateDirectory(AppPaths.LogDir);
                OpenPath(AppPaths.LogDir);
            });
            menu.Items.Add(L.T("menu.about"), null, (s, e) => OpenAbout());
            menu.Items.Add(L.T("menu.exit"), null, (s, e) => ExitThread());
            return menu;
        }

        private void AddItems(ToolStripItemCollection target, List<MenuEntry> items)
        {
            if (items.Count == 0) target.Add(new ToolStripMenuItem(L.T("menu.empty")) { Enabled = false });
            foreach (var entry in items)
            {
                if (entry.Type == EntryType.Separator)
                {
                    target.Add(new ToolStripSeparator());
                    continue;
                }
                var item = new ToolStripMenuItem((entry.Name ?? "").Replace("&", "&&"), IconLoader.Load(entry));
                if (entry.Type == EntryType.Submenu) AddItems(item.DropDownItems, entry.Items);
                else
                {
                    var runnable = entry;
                    item.ShortcutKeyDisplayString = entry.Hotkey;
                    item.Click += (s, e) => _launcher.Run(runnable);
                }
                target.Add(item);
            }
        }

        private static void DisposeMenu(ContextMenuStrip menu)
        {
            foreach (var image in Images(menu.Items).ToList()) image.Dispose();
            menu.Dispose();
        }

        private static IEnumerable<Image> Images(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                if (item.Image != null) yield return item.Image;
                var parent = item as ToolStripMenuItem;
                if (parent == null || !parent.HasDropDownItems) continue;
                foreach (var image in Images(parent.DropDownItems)) yield return image;
            }
        }

        private void ShowMenu()
        {
            // NotifyIcon solo abre el menú con clic derecho; este método interno lo ubica
            // junto al ícono y lo cierra bien al hacer clic afuera.
            var method = typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
            if (method != null) method.Invoke(_tray, null);
        }

        // --- Configuración ---

        private void OpenSettings()
        {
            if (_settings != null)
            {
                if (_settings.WindowState == FormWindowState.Minimized) _settings.WindowState = FormWindowState.Normal;
                _settings.Activate();
                return;
            }
            _settings = new SettingsForm(ConfigStore.Clone(_config), Autostart.IsEnabled(), _launcher.Run);
            _settings.Icon = _icon;
            _settings.Saved += (config, autostart) =>
            {
                ConfigStore.Save(config, AppPaths.ConfigFile);
                if (autostart != Autostart.IsEnabled()) Autostart.Set(autostart);
                _config = config;
                ApplyConfig();
            };
            // Con los atajos activos, Windows no le pasaría la combinación al cuadro que la captura.
            _settings.HotkeyCapture += capturing =>
            {
                if (capturing) _hotkeys.Clear();
                else RegisterHotkeys();
            };
            _settings.FormClosed += (s, e) =>
            {
                _settings.Dispose();
                _settings = null;
            };
            _settings.Show();
            _settings.Activate();
        }

        // --- Acerca de ---

        private void OpenAbout()
        {
            if (_about != null)
            {
                _about.Activate();
                return;
            }
            _about = new AboutForm(_icon, OpenPath);
            _about.FormClosed += (s, e) =>
            {
                _about.Dispose();
                _about = null;
            };
            _about.Show();
            _about.Activate();
        }

        // --- Notificaciones ---

        private void ShowFailure(LaunchFailure failure)
        {
            Notify(L.T("notify.failed") + ": " + failure.EntryName, failure.Message, failure.LogFile);
        }

        private void Notify(string title, string text, string log)
        {
            _notificationLog = log;
            // Límites de Windows: 63 caracteres para el título y 255 para el texto.
            _tray.ShowBalloonTip(10000, Limit(title, 63), Limit(text, 255), ToolTipIcon.Warning);
        }

        private static string Limit(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max - 1) + "…";
        }

        private static void OpenPath(string path)
        {
            try
            {
                using (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })) { }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, AppPaths.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tray.Visible = false; // Si no, el ícono queda hasta pasar el mouse por encima.
                _tray.Dispose();
                _hotkeys.Dispose();
                _ui.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
