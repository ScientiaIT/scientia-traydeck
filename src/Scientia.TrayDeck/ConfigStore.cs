using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace Scientia.TrayDeck
{
    public static class AppPaths
    {
        public const string AppName = "TrayDeck";

        public static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);
        public static readonly string ConfigFile = Path.Combine(ConfigDir, "config.json");

        private static readonly string LocalDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
        public static readonly string LogDir = Path.Combine(LocalDir, "logs");
        public static readonly string ScriptDir = Path.Combine(LocalDir, "scripts");
    }

    public static class ConfigStore
    {
        public static AppConfig Load(string file)
        {
            return Deserialize(File.ReadAllBytes(file));
        }

        /// <summary>Escribe en un temporal y reemplaza, para no dejar el archivo a medias.</summary>
        public static void Save(AppConfig config, string file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var temp = file + ".tmp";
            File.WriteAllBytes(temp, Serialize(config));
            if (File.Exists(file)) File.Replace(temp, file, null);
            else File.Move(temp, file);
        }

        public static AppConfig Clone(AppConfig config)
        {
            return Deserialize(Serialize(config));
        }

        public static MenuEntry Clone(MenuEntry entry)
        {
            var wrapper = new AppConfig();
            wrapper.Items.Add(entry);
            return Clone(wrapper).Items[0];
        }

        private static byte[] Serialize(AppConfig config)
        {
            using (var ms = new MemoryStream())
            {
                using (var w = JsonReaderWriterFactory.CreateJsonWriter(ms, new UTF8Encoding(false), false, true, "  "))
                    new DataContractJsonSerializer(typeof(AppConfig)).WriteObject(w, config);
                return ms.ToArray();
            }
        }

        private static AppConfig Deserialize(byte[] json)
        {
            // Algunos editores agregan BOM y el lector de JSON no lo acepta.
            int skip = json.Length >= 3 && json[0] == 0xEF && json[1] == 0xBB && json[2] == 0xBF ? 3 : 0;
            using (var ms = new MemoryStream(json, skip, json.Length - skip))
            {
                var config = (AppConfig)new DataContractJsonSerializer(typeof(AppConfig)).ReadObject(ms);
                if (config == null) throw new InvalidDataException("config.json: null");
                if (string.IsNullOrEmpty(config.Language)) config.Language = "auto";
                config.Items = Normalize(config.Items);
                return config;
            }
        }

        private static List<MenuEntry> Normalize(List<MenuEntry> items)
        {
            if (items == null) return new List<MenuEntry>();
            items.RemoveAll(e => e == null);
            foreach (var e in items)
            {
                e.Items = e.Type == EntryType.Submenu ? Normalize(e.Items) : null;
                if (e.Type == EntryType.Commands && e.Commands == null) e.Commands = new List<string>();
            }
            return items;
        }
    }
}
