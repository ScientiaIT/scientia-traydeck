using System.Collections.Generic;
using System.Globalization;

namespace Scientia.TrayDeck
{
    /// <summary>
    /// Textos de la interfaz. Para sumar un idioma: agregar su código en Languages
    /// y una columna más, en el mismo orden, en cada entrada de Texts.
    /// </summary>
    public static class L
    {
        public static readonly string[] Languages = { "es", "en" };
        public static readonly string[] LanguageNames = { "Español", "English" };
        private const int Fallback = 1;

        private static int _current = Fallback;

        /// <param name="language">"auto" usa el idioma de Windows.</param>
        public static void Use(string language)
        {
            if (language == "auto") language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            int index = System.Array.IndexOf(Languages, language);
            _current = index >= 0 ? index : Fallback;
        }

        public static string T(string key)
        {
            return Texts[key][_current];
        }

        private static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            { "menu.empty", new[] { "(sin opciones)", "(no items)" } },
            { "menu.settings", new[] { "Configuración…", "Settings…" } },
            { "menu.logs", new[] { "Ver logs", "View logs" } },
            { "menu.exit", new[] { "Salir", "Exit" } },

            { "type.Folder", new[] { "Abrir carpeta", "Open folder" } },
            { "type.App", new[] { "Ejecutar aplicación", "Run application" } },
            { "type.Link", new[] { "Abrir enlace web", "Open web link" } },
            { "type.Commands", new[] { "Ejecutar comandos", "Run commands" } },
            { "type.Submenu", new[] { "Submenú", "Submenu" } },
            { "type.Separator", new[] { "Separador", "Separator" } },

            { "settings.title", new[] { "Configuración", "Settings" } },
            { "settings.add", new[] { "Agregar", "Add" } },
            { "settings.duplicate", new[] { "Duplicar", "Duplicate" } },
            { "settings.delete", new[] { "Eliminar", "Delete" } },
            { "settings.up", new[] { "Subir", "Move up" } },
            { "settings.down", new[] { "Bajar", "Move down" } },
            { "settings.test", new[] { "Probar", "Test" } },
            { "settings.save", new[] { "Guardar", "Save" } },
            { "settings.cancel", new[] { "Cancelar", "Cancel" } },
            { "settings.autostart", new[] { "Iniciar con Windows", "Start with Windows" } },
            { "settings.language", new[] { "Idioma:", "Language:" } },
            { "settings.auto", new[] { "Automático", "Automatic" } },
            { "settings.confirmdelete", new[] { "¿Eliminar el submenú y todo su contenido?", "Delete the submenu and everything in it?" } },
            { "settings.discard", new[] { "Hay cambios sin guardar. ¿Descartarlos?", "There are unsaved changes. Discard them?" } },
            { "settings.none", new[] { "Agregar una opción o seleccionar una de la lista para editarla.", "Add an item, or select one from the list to edit it." } },
            { "settings.separator", new[] { "El separador no tiene opciones.", "Separators have no options." } },

            { "field.name", new[] { "Nombre:", "Name:" } },
            { "field.folder", new[] { "Carpeta:", "Folder:" } },
            { "field.app", new[] { "Aplicación o documento:", "Application or document:" } },
            { "field.link", new[] { "Dirección web:", "Web address:" } },
            { "field.arguments", new[] { "Argumentos:", "Arguments:" } },
            { "field.workdir", new[] { "Carpeta de trabajo:", "Working folder:" } },
            { "field.window", new[] { "Ventana:", "Window:" } },
            { "field.size", new[] { "Ancho × alto:", "Width × height:" } },
            { "field.position", new[] { "Fijar posición (X, Y)", "Set position (X, Y)" } },
            { "field.shell", new[] { "Intérprete:", "Shell:" } },
            { "field.commands", new[] { "Comandos (uno por línea):", "Commands (one per line):" } },
            { "field.console", new[] { "Consola:", "Console:" } },
            { "field.keepopen", new[] { "Mantener la consola abierta al terminar", "Keep the console open when finished" } },
            { "field.stop", new[] { "Frenar si un comando falla", "Stop if a command fails" } },
            { "field.admin", new[] { "Ejecutar como administrador", "Run as administrator" } },
            { "field.icon", new[] { "Ícono (opcional):", "Icon (optional):" } },
            { "field.hotkey", new[] { "Atajo global (opcional):", "Global hotkey (optional):" } },

            { "window.Normal", new[] { "Normal", "Normal" } },
            { "window.Minimized", new[] { "Minimizada", "Minimized" } },
            { "window.Maximized", new[] { "Maximizada", "Maximized" } },
            { "window.Custom", new[] { "Tamaño personalizado", "Custom size" } },
            { "console.visible", new[] { "Visible", "Visible" } },
            { "console.hidden", new[] { "Oculta, con log de salida", "Hidden, with output log" } },

            { "filter.apps", new[] { "Aplicaciones", "Applications" } },
            { "filter.icons", new[] { "Íconos e imágenes", "Icons and images" } },
            { "filter.all", new[] { "Todos los archivos", "All files" } },

            { "error.name", new[] { "Falta el nombre de la opción.", "The item needs a name." } },
            { "error.path", new[] { "Falta indicar la carpeta o aplicación.", "The folder or application is missing." } },
            { "error.url", new[] { "La dirección web no es válida. Tiene que ser http o https.", "The web address is not valid. It must be http or https." } },
            { "error.commands", new[] { "Falta escribir al menos un comando.", "At least one command is required." } },
            { "error.hotkey", new[] { "El atajo está repetido en otra opción:", "Another item already uses this hotkey:" } },
            { "error.folder", new[] { "No existe la carpeta:", "Folder not found:" } },
            { "error.save", new[] { "No se pudo guardar la configuración:", "The settings could not be saved:" } },
            { "error.config", new[] { "No se pudo leer la configuración. Se inició con un menú vacío y se guardó una copia del archivo original en:", "The settings could not be read. The app started with an empty menu and kept a copy of the original file at:" } },

            { "notify.failed", new[] { "Falló", "Failed" } },
            { "notify.openlog", new[] { "Clic para ver el log.", "Click to view the log." } },
            { "notify.hotkeys", new[] { "Atajos no disponibles (los usa otro programa o no son válidos):", "Hotkeys not available (in use by another program, or not valid):" } },

            // Van dentro de scripts: sin comillas, %, & ni otros caracteres especiales.
            { "script.stopped", new[] { "Se detuvo por un error:", "Stopped because of an error:" } },
            { "script.exitcode", new[] { "El comando terminó con código", "The command ended with code" } },
            { "script.pressenter", new[] { "Enter para cerrar", "Press Enter to close" } },
            { "log.finished", new[] { "Fin", "Finished" } },
            { "log.exitcode", new[] { "Código de salida", "Exit code" } },
        };
    }
}
