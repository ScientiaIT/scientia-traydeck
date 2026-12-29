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
        public static readonly string[] Languages = { "es", "en", "pt" };
        public static readonly string[] LanguageNames = { "Español", "English", "Português" };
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
            { "menu.empty", new[] { "(sin opciones)", "(no items)", "(sem opções)" } },
            { "menu.settings", new[] { "Configuración…", "Settings…", "Configurações…" } },
            { "menu.logs", new[] { "Ver logs", "View logs", "Ver logs" } },
            { "menu.about", new[] { "Acerca de TrayDeck", "About TrayDeck", "Sobre o TrayDeck" } },
            { "menu.exit", new[] { "Salir", "Exit", "Sair" } },

            { "type.Folder", new[] { "Abrir carpeta", "Open folder", "Abrir pasta" } },
            { "type.App", new[] { "Ejecutar aplicación", "Run application", "Executar aplicativo" } },
            { "type.Link", new[] { "Abrir enlace web", "Open web link", "Abrir link da web" } },
            { "type.Commands", new[] { "Ejecutar comandos", "Run commands", "Executar comandos" } },
            { "type.Submenu", new[] { "Submenú", "Submenu", "Submenu" } },
            { "type.Separator", new[] { "Separador", "Separator", "Separador" } },

            { "settings.title", new[] { "Configuración", "Settings", "Configurações" } },
            { "settings.add", new[] { "Agregar", "Add", "Adicionar" } },
            { "settings.duplicate", new[] { "Duplicar", "Duplicate", "Duplicar" } },
            { "settings.delete", new[] { "Eliminar", "Delete", "Excluir" } },
            { "settings.up", new[] { "Subir", "Move up", "Mover para cima" } },
            { "settings.down", new[] { "Bajar", "Move down", "Mover para baixo" } },
            { "settings.test", new[] { "Probar", "Test", "Testar" } },
            { "settings.save", new[] { "Guardar", "Save", "Salvar" } },
            { "settings.cancel", new[] { "Cancelar", "Cancel", "Cancelar" } },
            { "settings.autostart", new[] { "Iniciar con Windows", "Start with Windows", "Iniciar com o Windows" } },
            { "settings.language", new[] { "Idioma:", "Language:", "Idioma:" } },
            { "settings.auto", new[] { "Automático", "Automatic", "Automático" } },
            { "settings.confirmdelete", new[] { "¿Eliminar el submenú y todo su contenido?", "Delete the submenu and everything in it?", "Excluir o submenu e todo o seu conteúdo?" } },
            { "settings.discard", new[] { "Hay cambios sin guardar. ¿Descartarlos?", "There are unsaved changes. Discard them?", "Há alterações não salvas. Descartá-las?" } },
            { "settings.none", new[] { "Agregar una opción o seleccionar una de la lista para editarla.", "Add an item, or select one from the list to edit it.", "Adicione uma opção ou selecione uma da lista para editá-la." } },
            { "settings.separator", new[] { "El separador no tiene opciones.", "Separators have no options.", "O separador não tem opções." } },

            { "about.title", new[] { "Acerca de TrayDeck", "About TrayDeck", "Sobre o TrayDeck" } },
            { "about.version", new[] { "Versión", "Version", "Versão" } },
            { "about.description", new[] { "Un menú para el área de notificación de Windows, definido por el usuario. Desarrollado por Scientia.", "A Windows system tray menu that you define yourself. Developed by Scientia.", "Um menu para a área de notificação do Windows, definido pelo usuário. Desenvolvido pela Scientia." } },
            { "about.website", new[] { "https://scientia.dev/", "https://scientia.dev/en/", "https://scientia.dev/pt/" } },
            { "about.disclaimer", new[] {
                "Este programa se ofrece «tal cual», sin garantías de ningún tipo, expresas ni implícitas. En la máxima medida que permita la ley, Scientia no se responsabiliza por daños, pérdida de datos ni otros perjuicios derivados de su uso, de la imposibilidad de usarlo o de los comandos, aplicaciones y enlaces que se ejecuten con él. Cada usuario es responsable de lo que configura y ejecuta.",
                "This program is provided “as is”, without warranty of any kind, express or implied. To the maximum extent permitted by law, Scientia is not liable for any damages, data loss or other harm arising from its use, from the inability to use it, or from the commands, applications and links run with it. Users are responsible for what they configure and run.",
                "Este programa é oferecido “no estado em que se encontra”, sem garantias de qualquer tipo, expressas ou implícitas. Na máxima extensão permitida pela lei, a Scientia não se responsabiliza por danos, perda de dados ou outros prejuízos decorrentes do seu uso, da impossibilidade de usá-lo ou dos comandos, aplicativos e links executados com ele. Cada usuário é responsável pelo que configura e executa." } },
            { "about.close", new[] { "Cerrar", "Close", "Fechar" } },

            { "field.name", new[] { "Nombre:", "Name:", "Nome:" } },
            { "field.folder", new[] { "Carpeta:", "Folder:", "Pasta:" } },
            { "field.app", new[] { "Aplicación o documento:", "Application or document:", "Aplicativo ou documento:" } },
            { "field.link", new[] { "Dirección web:", "Web address:", "Endereço web:" } },
            { "field.arguments", new[] { "Argumentos:", "Arguments:", "Argumentos:" } },
            { "field.workdir", new[] { "Carpeta de trabajo:", "Working folder:", "Pasta de trabalho:" } },
            { "field.window", new[] { "Ventana:", "Window:", "Janela:" } },
            { "field.size", new[] { "Ancho × alto:", "Width × height:", "Largura × altura:" } },
            { "field.position", new[] { "Fijar posición (X, Y)", "Set position (X, Y)", "Definir posição (X, Y)" } },
            { "field.shell", new[] { "Intérprete:", "Shell:", "Interpretador:" } },
            { "field.commands", new[] { "Comandos (uno por línea):", "Commands (one per line):", "Comandos (um por linha):" } },
            { "field.console", new[] { "Consola:", "Console:", "Console:" } },
            { "field.keepopen", new[] { "Mantener la consola abierta al terminar", "Keep the console open when finished", "Manter o console aberto ao terminar" } },
            { "field.stop", new[] { "Frenar si un comando falla", "Stop if a command fails", "Parar se um comando falhar" } },
            { "field.admin", new[] { "Ejecutar como administrador", "Run as administrator", "Executar como administrador" } },
            { "field.icon", new[] { "Ícono (opcional):", "Icon (optional):", "Ícone (opcional):" } },
            { "field.hotkey", new[] { "Atajo global (opcional):", "Global hotkey (optional):", "Atalho global (opcional):" } },

            { "window.Normal", new[] { "Normal", "Normal", "Normal" } },
            { "window.Minimized", new[] { "Minimizada", "Minimized", "Minimizada" } },
            { "window.Maximized", new[] { "Maximizada", "Maximized", "Maximizada" } },
            { "window.Custom", new[] { "Tamaño personalizado", "Custom size", "Tamanho personalizado" } },
            { "console.visible", new[] { "Visible", "Visible", "Visível" } },
            { "console.hidden", new[] { "Oculta, con log de salida", "Hidden, with output log", "Oculto, com log de saída" } },

            { "filter.apps", new[] { "Aplicaciones", "Applications", "Aplicativos" } },
            { "filter.icons", new[] { "Íconos e imágenes", "Icons and images", "Ícones e imagens" } },
            { "filter.all", new[] { "Todos los archivos", "All files", "Todos os arquivos" } },

            { "error.name", new[] { "Falta el nombre de la opción.", "The item needs a name.", "Falta o nome da opção." } },
            { "error.path", new[] { "Falta indicar la carpeta o aplicación.", "The folder or application is missing.", "Falta indicar a pasta ou o aplicativo." } },
            { "error.url", new[] { "La dirección web no es válida. Tiene que ser http o https.", "The web address is not valid. It must be http or https.", "O endereço web não é válido. Deve ser http ou https." } },
            { "error.commands", new[] { "Falta escribir al menos un comando.", "At least one command is required.", "É necessário pelo menos um comando." } },
            { "error.hotkey", new[] { "El atajo está repetido en otra opción:", "Another item already uses this hotkey:", "O atalho já é usado por outra opção:" } },
            { "error.folder", new[] { "No existe la carpeta:", "Folder not found:", "Pasta não encontrada:" } },
            { "error.save", new[] { "No se pudo guardar la configuración:", "The settings could not be saved:", "Não foi possível salvar as configurações:" } },
            { "error.config", new[] { "No se pudo leer la configuración. Se inició con un menú vacío y se guardó una copia del archivo original en:", "The settings could not be read. The app started with an empty menu and kept a copy of the original file at:", "Não foi possível ler as configurações. O aplicativo iniciou com um menu vazio e guardou uma cópia do arquivo original em:" } },

            { "notify.failed", new[] { "Falló", "Failed", "Falhou" } },
            { "notify.openlog", new[] { "Clic para ver el log.", "Click to view the log.", "Clique para ver o log." } },
            { "notify.hotkeys", new[] { "Atajos no disponibles (los usa otro programa o no son válidos):", "Hotkeys not available (in use by another program, or not valid):", "Atalhos não disponíveis (usados por outro programa ou inválidos):" } },

            // Van dentro de scripts: sin comillas, %, & ni otros caracteres especiales.
            { "script.stopped", new[] { "Se detuvo por un error:", "Stopped because of an error:", "Interrompido por um erro:" } },
            { "script.exitcode", new[] { "El comando terminó con código", "The command ended with code", "O comando terminou com o código" } },
            { "script.pressenter", new[] { "Enter para cerrar", "Press Enter to close", "Pressione Enter para fechar" } },
            { "log.finished", new[] { "Fin", "Finished", "Fim" } },
            { "log.exitcode", new[] { "Código de salida", "Exit code", "Código de saída" } },
        };
    }
}
