using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Scientia.TrayDeck
{
    public static class IconLoader
    {
        /// <summary>Ícono elegido por el usuario o, si no hay, el que Windows asocia al destino. Puede ser null.</summary>
        public static Image Load(MenuEntry e)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(e.Icon))
                {
                    var custom = FromFile(Launcher.CleanPath(e.Icon));
                    if (custom != null) return custom;
                }
                switch (e.Type)
                {
                    case EntryType.Folder:
                    case EntryType.App:
                        return FromShell(Launcher.CleanPath(e.Path));
                    case EntryType.Link:
                        // Solo importa la extensión: el archivo no tiene que existir.
                        return FromShell("link.url", NativeMethods.SHGFI_USEFILEATTRIBUTES);
                    case EntryType.Commands:
                        var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
                        return FromShell(Path.Combine(system, e.Shell == ShellKind.Cmd
                            ? "cmd.exe" : @"WindowsPowerShell\v1.0\powershell.exe"));
                    default:
                        return null;
                }
            }
            catch (Exception)
            {
                return null; // Un ícono roto no debe impedir que se arme el menú.
            }
        }

        /// <summary>Identifica el ícono de una opción: dos opciones con la misma clave muestran el mismo.</summary>
        public static string Key(MenuEntry e)
        {
            var target = e.Type == EntryType.Folder || e.Type == EntryType.App ? e.Path : null;
            return string.Join("|", e.Type, e.Shell, e.Icon, target);
        }

        private static Image FromFile(string path)
        {
            if (!File.Exists(path)) return null;
            var size = SystemInformation.SmallIconSize;
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".ico":
                    using (var icon = new Icon(path, size)) return icon.ToBitmap();
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".bmp":
                case ".gif":
                    using (var original = Image.FromFile(path)) return new Bitmap(original, size);
                default:
                    return FromShell(path);
            }
        }

        private static Image FromShell(string path, uint extraFlags = 0)
        {
            var info = new NativeMethods.SHFILEINFO();
            NativeMethods.SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf(info),
                NativeMethods.SHGFI_ICON | NativeMethods.SHGFI_SMALLICON | extraFlags);
            if (info.hIcon == IntPtr.Zero) return null;
            try
            {
                using (var icon = Icon.FromHandle(info.hIcon)) return icon.ToBitmap();
            }
            finally
            {
                NativeMethods.DestroyIcon(info.hIcon);
            }
        }
    }
}
