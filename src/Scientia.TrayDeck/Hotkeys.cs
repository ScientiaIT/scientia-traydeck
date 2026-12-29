using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Scientia.TrayDeck
{
    /// <summary>Convierte entre Keys y texto del tipo "Ctrl+Alt+T".</summary>
    public static class HotkeyText
    {
        public static string Format(Keys keys)
        {
            var text = "";
            if ((keys & Keys.Control) != 0) text += "Ctrl+";
            if ((keys & Keys.Alt) != 0) text += "Alt+";
            if ((keys & Keys.Shift) != 0) text += "Shift+";
            var code = keys & Keys.KeyCode;
            if (code >= Keys.D0 && code <= Keys.D9) return text + (char)('0' + (code - Keys.D0));
            return text + code;
        }

        public static bool TryParse(string text, out Keys keys)
        {
            keys = Keys.None;
            if (string.IsNullOrWhiteSpace(text)) return false;
            foreach (var raw in text.Split('+'))
            {
                var part = raw.Trim();
                Keys code;
                if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) keys |= Keys.Control;
                else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase)) keys |= Keys.Alt;
                else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase)) keys |= Keys.Shift;
                else if ((keys & Keys.KeyCode) != 0) return false;
                else if (part.Length == 1 && part[0] >= '0' && part[0] <= '9') keys |= Keys.D0 + (part[0] - '0');
                else if (Enum.TryParse(part, true, out code) && (code & Keys.Modifiers) == 0) keys |= code;
                else return false;
            }
            return IsValid(keys);
        }

        /// <summary>Exige Ctrl o Alt para no secuestrar teclas de escritura normal.</summary>
        public static bool IsValid(Keys keys)
        {
            var code = keys & Keys.KeyCode;
            return (keys & (Keys.Control | Keys.Alt)) != 0 && code != Keys.None &&
                   code != Keys.ControlKey && code != Keys.ShiftKey && code != Keys.Menu;
        }
    }

    /// <summary>Registra los atajos globales y ejecuta la opción correspondiente.</summary>
    public sealed class HotkeyManager : NativeWindow, IDisposable
    {
        private readonly Dictionary<int, MenuEntry> _registered = new Dictionary<int, MenuEntry>();
        private readonly Action<MenuEntry> _onPressed;

        public HotkeyManager(Action<MenuEntry> onPressed)
        {
            _onPressed = onPressed;
            CreateHandle(new CreateParams());
        }

        /// <summary>Reemplaza los atajos activos. Devuelve los que no se pudieron registrar.</summary>
        public List<string> Register(IEnumerable<MenuEntry> entries)
        {
            Clear();
            var failed = new List<string>();
            int id = 1;
            foreach (var e in entries)
            {
                if (!e.IsRunnable || string.IsNullOrWhiteSpace(e.Hotkey)) continue;
                Keys keys;
                if (HotkeyText.TryParse(e.Hotkey, out keys) &&
                    NativeMethods.RegisterHotKey(Handle, id, Modifiers(keys), (uint)(keys & Keys.KeyCode)))
                    _registered[id++] = e;
                else
                    failed.Add(e.Hotkey + " (" + e.Name + ")");
            }
            return failed;
        }

        public void Clear()
        {
            foreach (var id in _registered.Keys) NativeMethods.UnregisterHotKey(Handle, id);
            _registered.Clear();
        }

        private static uint Modifiers(Keys keys)
        {
            uint result = NativeMethods.MOD_NOREPEAT;
            if ((keys & Keys.Control) != 0) result |= NativeMethods.MOD_CONTROL;
            if ((keys & Keys.Alt) != 0) result |= NativeMethods.MOD_ALT;
            if ((keys & Keys.Shift) != 0) result |= NativeMethods.MOD_SHIFT;
            return result;
        }

        protected override void WndProc(ref Message m)
        {
            MenuEntry entry;
            if (m.Msg == NativeMethods.WM_HOTKEY && _registered.TryGetValue(m.WParam.ToInt32(), out entry))
                _onPressed(entry);
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            Clear();
            DestroyHandle();
        }
    }

    /// <summary>Cuadro que captura la combinación presionada en lugar de escribir texto.</summary>
    public sealed class HotkeyBox : TextBox
    {
        public HotkeyBox()
        {
            ReadOnly = true;
            BackColor = System.Drawing.SystemColors.Window;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Back || keyData == Keys.Delete)
            {
                Text = "";
                return true;
            }
            if (HotkeyText.IsValid(keyData))
            {
                Text = HotkeyText.Format(keyData);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData); // Tab, Esc y Enter siguen funcionando.
        }
    }
}
