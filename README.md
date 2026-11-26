# Wallpaper Forge

Fondos de pantalla animados para Windows 11: **video**, **web (HTML/JS)** y **escenas**,
compatible con los wallpapers que ya tenés descargados de Wallpaper Engine.

> Estado: **v0.5.** La v0.1 se ejecutó sin errores en Windows 11. En cada cambio, GitHub Actions compila,
> corre los tests y ejecuta un autodiagnóstico en una máquina Windows (`--selftest`).

## Instalar (recomendado)

Desde la carpeta del repo, en PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
```

Compila, cierra cualquier copia abierta, instala en `%LOCALAPPDATA%\Programs\WallpaperForge`, busca otras copias
del programa (p. ej. `bin\Debug` o la carpeta de un zip) y ofrece borrarlas (sólo sus archivos), corrige accesos
directos y la abre. Queda **una sola versión**: además, si se abre una copia desde otra carpeta, la última que se abre
cierra a la anterior. La versión se ve al lado del nombre, arriba a la izquierda. A partir de ahí **arranca sola con Windows** (se puede desactivar en Configuración → Inicio).
Para actualizar después de un `git pull`, se corre el mismo script.

## Qué hace la v0.1

| Función | Estado |
|---|---|
| Wallpapers de video (mp4, webm, mov…) con volumen, velocidad y escalado | ✅ |
| Wallpapers web (HTML/CSS/JS) | ✅ |
| Imágenes y GIF como wallpaper | ✅ |
| Videos, imágenes y GIF sueltos en cualquier subcarpeta (cada archivo es un wallpaper; la carpeta queda como etiqueta) | ✅ |
| Arrastrar y soltar o pegar (Ctrl+V) archivos en la ventana | ✅ |
| Miniaturas estáticas en la biblioteca (GIF y videos se mueven sólo al pasar el mouse) y vista previa del video antes de aplicarlo | ✅ |
| Quitar wallpapers de la biblioteca sin borrarlos del disco | ✅ |
| API web de Wallpaper Engine (`wallpaperPropertyListener`, `applyUserProperties`, `applyGeneralProperties`, `setPaused`, carpetas, archivo aleatorio) | ✅ |
| Abrir wallpapers de Wallpaper Engine (Steam Workshop y `projects/myprojects`) | ✅ video y web; escenas parcial |
| Escenas `.pkg`: capas de imagen, jerarquía, rotación/escala, opacidad, mezcla aditiva, texturas animadas, sonidos, visibilidad ligada a propiedades | ✅ (mejor esfuerzo) |
| Escenas: efectos/shaders, partículas, texto, puppet warp, parallax, SceneScript | ❌ próximas etapas |
| Un wallpaper distinto por monitor | ✅ |
| Pausa **por monitor** cuando hay una app en pantalla completa (los demás monitores siguen animados) | ✅ |
| Opción de pausar también con ventanas maximizadas, lista de procesos ignorados | ✅ |
| Panel de propiedades (slider, bool, color, combo, texto, archivo, carpeta, condiciones) | ✅ |
| Biblioteca con búsqueda, filtros por tipo/origen, orden y vista previa | ✅ |
| Importar video, importar carpeta web, agregar carpetas | ✅ |
| Ícono en la bandeja del sistema, arranque con Windows (activado por defecto) | ✅ |
| Reemplazar a Wallpaper Engine / Lively: cerrarlos, desactivar su inicio automático (registro, carpeta Inicio, tarea programada o servicio "prioridad alta") y restaurarlos | ✅ |
| Pasar a Forge los wallpapers que Wallpaper Engine tenía en cada monitor | ✅ (mejor esfuerzo) |
| Pausa con batería, al bloquear la sesión, y límite de FPS en escenas | ✅ |
| Recuperación automática: Explorer reiniciado, salida de suspensión, caída del proceso del wallpaper | ✅ |
| Foto del fondo como fondo de Windows: si la app se cierra (aunque sea a la fuerza), cada monitor muestra una imagen fija del mismo wallpaper y no un fondo viejo de otro programa | ✅ |
| Reacción al audio, interacción con el mouse, wallpapers de aplicación (.exe) | ❌ próximas etapas |
| Compartir online / Steam Workshop propio | ❌ próximas etapas |

## Requisitos

- Windows 10 (19041+) o Windows 11 (incluido 24H2).
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) para ejecutar, o el SDK de .NET 8 para compilar.
- Microsoft Edge WebView2 Runtime (viene instalado en Windows 11).

## Compilar y ejecutar

En Visual Studio 2022: abrir `WallpaperForge.sln`, proyecto de inicio `WallpaperForge`, F5.

Por línea de comandos:

```bash
dotnet build -c Release
```

```bash
dotnet run --project src/WallpaperForge -- --dev
```

`--dev` habilita las DevTools de WebView2 en la interfaz y en los wallpapers (útil para depurar wallpapers web).

Autodiagnóstico en tu PC (no toca tu configuración; deja un JSON con el resultado de cada prueba):

```powershell
WallpaperForge.exe --selftest resultado.json
```

Publicar un ejecutable:

```bash
dotnet publish src/WallpaperForge -c Release -o publish
```

## Tests

```bash
dotnet test tests/WallpaperForge.Tests
```

Tests del runtime web y de la interfaz en Chromium (requiere Node, Playwright y ffmpeg):

```bash
WF_EXPORT_SCENE=scene-out dotnet test tests/WallpaperForge.Tests
```

```bash
node tests/runtime/runtime-test.js scene-out
```

```bash
node tests/runtime/ui-test.js media
```

La interfaz también se puede ver en un navegador con datos de ejemplo: `src/WallpaperForge/wwwroot/ui/index.html?demo=1`.

## Arquitectura

```
src/WallpaperForge/
  Program.cs               instancia única, arranque
  Core/
    DesktopHost.cs         incrusta ventanas detrás de los íconos (WorkerW; variante 24H2 con Progman)
    OtherWallpaperApps.cs  detecta/cierra/desactiva Wallpaper Engine y Lively (con un solo aviso de UAC)
    StaticWallpaper.cs     foto de cada wallpaper como fondo de Windows de su monitor (IDesktopWallpaper)
    StaticWallpaperFiles.cs  nombres y limpieza de esas fotos (testeado)
    AutostartMatcher.cs    reglas de detección (sin dependencias de Windows, testeadas)
    WallpaperEngineMigration.cs  lee qué wallpaper tenía Wallpaper Engine en cada monitor
    SelfTest.cs            autodiagnóstico --selftest
    Monitors.cs            monitores en píxeles físicos (Per-Monitor DPI V2)
    FullscreenWatcher.cs   detecta qué monitor está tapado por una app en pantalla completa
    WallpaperManager.cs    una ventana por monitor, asignaciones, pausa, cambios de pantalla, reinicio de Explorer
    Settings.cs            %APPDATA%\WallpaperForge\settings.json
    StartupManager.cs      arranque con Windows (HKCU\...\Run)
  Wallpapers/
    WallpaperProject.cs    lectura de project.json (formato de Wallpaper Engine)
    Library.cs             escaneo de biblioteca propia, carpetas extra y Steam Workshop (app 431960)
    SteamLocator.cs        bibliotecas de Steam (libraryfolders.vdf)
    PropertyValues.cs      valores por defecto + cambios del usuario
  Scene/
    PkgArchive.cs          lector .pkg
    TexFile.cs, Dxt.cs     lector .tex (RGBA, DXT1/3/5, RG88, R8, LZ4, imágenes embebidas, sprite sheets)
    PngWriter.cs           PNG sin dependencias
    SceneConverter.cs      scene.json → capas PNG + scene-data.js
  Rendering/
    WallpaperWindow.cs     ventana por monitor con WebView2 (pausa = suspensión real del navegador)
    WebViewEnvironment.cs  un solo proceso de navegador compartido
  UI/
    MainWindow.cs, Bridge.cs, TrayApp.cs
  wwwroot/
    ui/                    interfaz (HTML/CSS/JS). Abriendo ui/index.html en un navegador se ve en modo demostración
    runtime/we-shim.js     compatibilidad con la API web de Wallpaper Engine
    runtime/video.html     reproductor de video
    runtime/scene.html     renderizador 2D de escenas
```

### Por qué WebView2 también para video

El plan inicial era libmpv para los videos. Con WebView2 (Chromium) el video se decodifica por
hardware, soporta H.264, VP9 y AV1 (HEVC sólo si Windows tiene la extensión HEVC instalada), y la app queda con un solo motor y un solo proceso de navegador
para todo. Pausar un monitor suspende su WebView2, así que no consume CPU ni GPU mientras está tapado.
Si más adelante hace falta (formatos raros, menor consumo de RAM), se puede agregar libmpv como reproductor alternativo.

### Foto del fondo como fondo de Windows

El fondo animado es una ventana de la app puesta detrás de los íconos. Cuando la app se cierra, esa ventana
desaparece y se ve el fondo propio de Windows, que puede ser uno viejo de otro programa (Lively, por ejemplo, deja
como fondo de Windows una captura de su último wallpaper). Por eso, cada vez que se pone o cambia un wallpaper
(y al salir desde la bandeja), Wallpaper Forge le saca una foto a cada monitor y la deja como fondo de Windows de
ese monitor. Se hace enseguida y no sólo al salir porque a la app la pueden cerrar a la fuerza y en ese caso no
llega a hacer nada. Sólo se cambia la imagen de cada monitor: la posición y el resto de la configuración de
Windows quedan como estaban. Se apaga en Configuración → Inicio.

Las fotos van a Documentos y no a AppData porque, si la app se abre desde un programa empaquetado (una terminal de
la Microsoft Store, Claude Code), Windows le redirige AppData a una copia privada que el Explorador no ve.

### Archivos de datos

| Qué | Dónde |
|---|---|
| Configuración | `%APPDATA%\WallpaperForge\settings.json` |
| Logs (7 días) | `%LOCALAPPDATA%\WallpaperForge\logs` |
| Caché de escenas convertidas | `%LOCALAPPDATA%\WallpaperForge\scene-cache` |
| Fotos del fondo para Windows (la última de cada monitor) | `Documentos\Wallpaper Forge\fondo-de-windows` |
| Biblioteca propia | `Documentos\Wallpaper Forge\wallpapers` |

## Cómo se organiza la biblioteca

Se escanea `Documentos\Wallpaper Forge\wallpapers`, las carpetas que agregues, y Steam Workshop.
En tus carpetas se busca hasta 4 niveles de subcarpetas:

- Una carpeta con `project.json` o `index.html` es **un** wallpaper.
- Cualquier otro video, imagen o GIF suelto es **un wallpaper por archivo** (el nombre de su carpeta queda como etiqueta, p. ej. "verdes").

Los wallpapers de ejemplo que trae Wallpaper Engine (`projects\defaultprojects`) no se muestran por defecto
(Configuración → Biblioteca para activarlos).

## Qué revisar en la primera prueba en Windows

1. Que el wallpaper aparezca **detrás de los íconos** del escritorio (y no encima ni oculto).
2. Con dos monitores: un juego en pantalla completa en uno debe pausar sólo ese monitor.
3. Que al salir de la app (o si se cierra a la fuerza) quede en cada monitor una foto del mismo wallpaper.
4. Reiniciar `explorer.exe` desde el Administrador de tareas: el wallpaper debe volver solo.
5. Si algo falla: el log está en `%LOCALAPPDATA%\WallpaperForge\logs`.

## Licencia

MIT. Ver [LICENSE](LICENSE) y [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Proyecto independiente, no afiliado a Wallpaper Engine ni a Valve. Los wallpapers del Workshop
pertenecen a sus autores: Wallpaper Forge sólo los lee desde tu disco.
