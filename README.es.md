# TrayDeck

[English](README.md)

Un menú liviano para el systray de Windows, definido por el usuario: abre carpetas y enlaces web, inicia aplicaciones y ejecuta listas de comandos. No tiene dependencias externas y usa .NET Framework 4.8, que ya viene con Windows 11.

![Menú de TrayDeck con un submenú abierto](docs/images/menu.es.png)

## Opciones del menú

| Tipo | Qué hace |
|---|---|
| Abrir carpeta | Abre una carpeta en el Explorador de archivos. |
| Ejecutar aplicación | Inicia un programa o documento con argumentos, carpeta de trabajo, estado de la ventana (normal, minimizada, maximizada o con tamaño y posición propios) y, si hace falta, como administrador. |
| Abrir enlace web | Abre una dirección `http` o `https` en el navegador predeterminado. Sin protocolo usa `https`, o `http` para `localhost` y `127.x`. |
| Ejecutar comandos | Ejecuta varios comandos de CMD o PowerShell, uno por línea, en una consola visible u oculta con log de salida. Puede frenar ante el primer error y ejecutarse como administrador. |
| Submenú / Separador | Organizan el menú. Los submenús se pueden anidar. |

Las opciones pueden tener un ícono propio y, si ejecutan algo, un atajo de teclado global. La interfaz está en español, inglés y portugués.

## Uso

1. Ejecutar `Scientia.TrayDeck.exe`. La primera vez abre la configuración y se registra para iniciar con Windows. Se puede desactivar en esa misma ventana.
2. Agregar opciones y guardar. Para mover una opción a un submenú, arrastrarla encima.
3. Hacer clic en el ícono del systray para abrir el menú. Si no se ve, está en los íconos ocultos de la barra de tareas. Ejecutar `Scientia.TrayDeck.exe` de nuevo abre la configuración.

![Ventana de configuración editando una lista de comandos](docs/images/settings.es.png)

## Compilación

Hace falta Visual Studio 2022 17.14 o posterior con la carga de trabajo **Desarrollo de escritorio de .NET** y el paquete de compatibilidad (targeting pack) de .NET Framework 4.8. Abrir `src\Scientia.TrayDeck.slnx` y compilar, o desde un Developer Command Prompt:

```
msbuild src\Scientia.TrayDeck.slnx /p:Configuration=Release
```

El resultado queda en `src\Scientia.TrayDeck\bin\Release`.

## Archivos

| Ubicación | Contenido |
|---|---|
| `%APPDATA%\TrayDeck\config.json` | Configuración. Cerrar la aplicación antes de editarla a mano. |
| `%LOCALAPPDATA%\TrayDeck\logs` | Salida de los comandos ocultos (las últimas 50 ejecuciones). |
| `%LOCALAPPDATA%\TrayDeck\scripts` | Scripts temporales, que se borran al terminar. |

Ejemplo:

```json
{
  "language": "auto",
  "items": [
    { "type": "Folder", "name": "Proyectos", "path": "D:\\Proyectos", "hotkey": "Ctrl+Alt+P" },
    { "type": "Link", "name": "Servidor local", "path": "localhost:4200" },
    {
      "type": "Submenu",
      "name": "Desarrollo",
      "items": [
        {
          "type": "Commands",
          "name": "Compilar front",
          "workingDirectory": "D:\\Proyectos\\web",
          "shell": "Cmd",
          "commands": [ "git pull", "npm install", "npm run build" ],
          "hidden": true,
          "stopOnError": true
        }
      ]
    }
  ]
}
```

## Para tener en cuenta

- Los comandos de una opción comparten la sesión: `cd` y las variables se mantienen de una línea a la siguiente.
- Los comandos de CMD corren desde un script: en un `for` hay que escribir `%%i` en lugar de `%i`.
- "Frenar si un comando falla" toma como error cualquier código de salida distinto de cero. Algunos programas, como `robocopy`, devuelven otros valores aunque terminen bien.
- Las opciones de PowerShell usan Windows PowerShell 5.1 sin cargar el perfil del usuario.
- Los comandos ocultos no pueden pedir datos.
- El tamaño y la posición se aplican a la primera ventana del proceso iniciado. No tienen efecto en programas que delegan en una instancia ya abierta ni en los que se ejecutan como administrador.
- En teclados con AltGr, `Ctrl+Alt` equivale a `AltGr`. Conviene evitar combinaciones que se usen para escribir símbolos.
- `config.json` puede contener comandos que se ejecutan como administrador. No usar archivos de origen desconocido.

## Descargo de responsabilidad

TrayDeck es un desarrollo de [Scientia](https://scientia.dev) y se ofrece «tal cual», sin garantías de ningún tipo, expresas ni implícitas. En la máxima medida que permita la ley, Scientia no se responsabiliza por daños, pérdida de datos ni otros perjuicios derivados de su uso, de la imposibilidad de usarlo o de los comandos, aplicaciones y enlaces que se ejecuten con él. Cada usuario es responsable de lo que configura y ejecuta.

## Agregar un idioma

Todos los textos están en `src/Scientia.TrayDeck/L.cs`. Hay que sumar el código y el nombre del idioma, y una columna más en cada entrada.

## Licencia

Copyright 2026 Scientia Soluciones Informáticas SRL. Desarrollado por Gustavo Cantero.

TrayDeck se distribuye bajo la [licencia Apache 2.0](LICENSE).

«Scientia» es una marca registrada en Argentina. Los nombres Scientia y TrayDeck, el logo y el archivo `app.ico` no están incluidos en la licencia. Las versiones modificadas que se distribuyan deben usar otro nombre y otro ícono.
