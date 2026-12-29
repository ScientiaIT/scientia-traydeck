using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Scientia.TrayDeck
{
    public enum EntryType { Folder, App, Link, Commands, Submenu, Separator }
    public enum WindowMode { Normal, Minimized, Maximized, Custom }
    public enum ShellKind { Cmd, PowerShell }

    [DataContract]
    public sealed class AppConfig
    {
        /// <summary>"auto", "es", "en" o "pt".</summary>
        [DataMember(Name = "language", Order = 0)]
        public string Language { get; set; } = "auto";

        [DataMember(Name = "items", Order = 1)]
        public List<MenuEntry> Items { get; set; } = new List<MenuEntry>();
    }

    /// <summary>
    /// Una opción del menú. Los valores por defecto se omiten del JSON.
    /// </summary>
    [DataContract]
    public sealed class MenuEntry
    {
        public EntryType Type { get; set; }

        // Los enums se guardan como texto para que el JSON sea legible.
        [DataMember(Name = "type", Order = 0, IsRequired = true)]
        private string TypeText
        {
            get { return Type.ToString(); }
            set { Type = Parse<EntryType>(value); }
        }

        [DataMember(Name = "name", Order = 1, EmitDefaultValue = false)]
        public string Name { get; set; }

        [DataMember(Name = "icon", Order = 2, EmitDefaultValue = false)]
        public string Icon { get; set; }

        [DataMember(Name = "hotkey", Order = 3, EmitDefaultValue = false)]
        public string Hotkey { get; set; }

        /// <summary>Carpeta (Folder), ejecutable o documento (App) o dirección web (Link).</summary>
        [DataMember(Name = "path", Order = 4, EmitDefaultValue = false)]
        public string Path { get; set; }

        [DataMember(Name = "arguments", Order = 5, EmitDefaultValue = false)]
        public string Arguments { get; set; }

        [DataMember(Name = "workingDirectory", Order = 6, EmitDefaultValue = false)]
        public string WorkingDirectory { get; set; }

        [DataMember(Name = "runAsAdmin", Order = 7, EmitDefaultValue = false)]
        public bool RunAsAdmin { get; set; }

        // --- App ---
        public WindowMode Window { get; set; }

        [DataMember(Name = "window", Order = 8, EmitDefaultValue = false)]
        private string WindowText
        {
            get { return Window == WindowMode.Normal ? null : Window.ToString(); }
            set { Window = value == null ? WindowMode.Normal : Parse<WindowMode>(value); }
        }

        [DataMember(Name = "width", Order = 9, EmitDefaultValue = false)]
        public int Width { get; set; }

        [DataMember(Name = "height", Order = 10, EmitDefaultValue = false)]
        public int Height { get; set; }

        [DataMember(Name = "setPosition", Order = 11, EmitDefaultValue = false)]
        public bool SetPosition { get; set; }

        [DataMember(Name = "x", Order = 12, EmitDefaultValue = false)]
        public int X { get; set; }

        [DataMember(Name = "y", Order = 13, EmitDefaultValue = false)]
        public int Y { get; set; }

        // --- Commands ---
        public ShellKind Shell { get; set; }

        [DataMember(Name = "shell", Order = 14, EmitDefaultValue = false)]
        private string ShellText
        {
            get { return Type == EntryType.Commands ? Shell.ToString() : null; }
            set { Shell = value == null ? ShellKind.Cmd : Parse<ShellKind>(value); }
        }

        [DataMember(Name = "commands", Order = 15, EmitDefaultValue = false)]
        public List<string> Commands { get; set; }

        /// <summary>Sin ventana, con la salida en un archivo de log.</summary>
        [DataMember(Name = "hidden", Order = 16, EmitDefaultValue = false)]
        public bool Hidden { get; set; }

        [DataMember(Name = "keepOpen", Order = 17, EmitDefaultValue = false)]
        public bool KeepOpen { get; set; }

        [DataMember(Name = "stopOnError", Order = 18, EmitDefaultValue = false)]
        public bool StopOnError { get; set; }

        // --- Submenu ---
        [DataMember(Name = "items", Order = 19, EmitDefaultValue = false)]
        public List<MenuEntry> Items { get; set; }

        public bool IsRunnable
        {
            get { return Type != EntryType.Submenu && Type != EntryType.Separator; }
        }

        public static MenuEntry Create(EntryType type, string name)
        {
            var e = new MenuEntry { Type = type };
            if (type != EntryType.Separator) e.Name = name;
            if (type == EntryType.App) { e.Width = 1024; e.Height = 768; }
            if (type == EntryType.Commands) { e.Commands = new List<string>(); e.StopOnError = true; }
            if (type == EntryType.Submenu) e.Items = new List<MenuEntry>();
            return e;
        }

        private static T Parse<T>(string value) where T : struct
        {
            T result;
            if (Enum.TryParse(value, true, out result) && Enum.IsDefined(typeof(T), result)) return result;
            throw new SerializationException("'" + value + "': " + typeof(T).Name + "?");
        }
    }

    public static class EntryTree
    {
        /// <summary>Recorre todas las opciones, incluidas las de los submenús.</summary>
        public static IEnumerable<MenuEntry> All(IEnumerable<MenuEntry> items)
        {
            foreach (var e in items)
            {
                yield return e;
                if (e.Items == null) continue;
                foreach (var child in All(e.Items)) yield return child;
            }
        }

        /// <summary>Lista que contiene directamente a la opción, o null.</summary>
        public static List<MenuEntry> FindOwner(List<MenuEntry> root, MenuEntry target)
        {
            if (root.Contains(target)) return root;
            foreach (var e in root)
            {
                if (e.Items == null) continue;
                var owner = FindOwner(e.Items, target);
                if (owner != null) return owner;
            }
            return null;
        }

        /// <summary>
        /// Mueve una opción: adentro si el destino es un submenú, antes si es otra opción,
        /// o al final del menú si es null. Devuelve false si el movimiento no es válido.
        /// </summary>
        public static bool Move(List<MenuEntry> root, MenuEntry source, MenuEntry target)
        {
            if (source == target) return false;
            if (target != null && source.Items != null && FindOwner(source.Items, target) != null) return false;

            FindOwner(root, source).Remove(source);
            if (target == null) root.Add(source);
            else if (target.Type == EntryType.Submenu) target.Items.Add(source);
            else
            {
                var owner = FindOwner(root, target);
                owner.Insert(owner.IndexOf(target), source);
            }
            return true;
        }
    }
}
