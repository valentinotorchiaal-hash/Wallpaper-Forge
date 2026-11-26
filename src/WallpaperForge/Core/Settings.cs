using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace WallpaperForge.Core;

public enum PauseMode
{
    /// <summary>Pausar el monitor cuando hay una app en pantalla completa encima.</summary>
    Fullscreen,
    /// <summary>Pausar también cuando hay una ventana maximizada.</summary>
    FullscreenOrMaximized,
    /// <summary>No pausar nunca.</summary>
    Never,
}

public enum VideoFit { Cover, Contain, Stretch }

/// <summary>Opciones del reproductor que no vienen del project.json (por wallpaper).</summary>
public sealed class PlaybackOptions
{
    public int Volume { get; set; } = 50;          // 0..100
    public double Rate { get; set; } = 1.0;        // velocidad de video
    public VideoFit Fit { get; set; } = VideoFit.Cover;
}

public sealed class AppSettings
{
    public int Version { get; set; } = 1;

    /// <summary>Carpetas extra de wallpapers agregadas por el usuario.</summary>
    public List<string> LibraryFolders { get; set; } = new();

    /// <summary>Buscar automáticamente wallpapers descargados de Steam Workshop (Wallpaper Engine).</summary>
    public bool ScanSteamWorkshop { get; set; } = true;

    /// <summary>Mostrar los wallpapers de ejemplo que trae Wallpaper Engine (projects\defaultprojects).</summary>
    public bool IncludeWallpaperEngineSamples { get; set; }

    /// <summary>Wallpapers que el usuario quitó de la biblioteca (carpeta o archivo). No se borran del disco.</summary>
    public List<string> HiddenWallpapers { get; set; } = new();

    /// <summary>Carpeta de instalación de Wallpaper Engine (para assets compartidos de escenas). Vacía = autodetectar.</summary>
    public string WallpaperEngineInstallPath { get; set; } = "";

    /// <summary>Monitor (Id) → carpeta del wallpaper asignado.</summary>
    public Dictionary<string, string> Assignments { get; set; } = new();

    /// <summary>Carpeta del wallpaper → valores de propiedades modificados por el usuario.</summary>
    public Dictionary<string, Dictionary<string, JsonNode?>> PropertyValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Carpeta del wallpaper → opciones de reproducción.</summary>
    public Dictionary<string, PlaybackOptions> Playback { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public PauseMode PauseMode { get; set; } = PauseMode.Fullscreen;

    /// <summary>Procesos que nunca pausan el wallpaper (p. ej. overlays). Sin ".exe".</summary>
    public List<string> PauseIgnoreProcesses { get; set; } = new() { "NVIDIA Share", "nvcontainer", "GameBar" };

    public bool Muted { get; set; }
    public bool StartWithWindows { get; set; } = true;
    public bool StartMinimized { get; set; } = true;
    public int FpsLimit { get; set; } = 60;

    /// <summary>Pausar todos los wallpapers cuando la PC funciona con batería.</summary>
    public bool PauseOnBattery { get; set; } = true;

    /// <summary>
    /// Dejar una foto de cada wallpaper como fondo de Windows de su monitor. Así, si Wallpaper Forge se cierra
    /// (o lo cierran a la fuerza), el escritorio muestra el mismo fondo y no uno viejo de otro programa.
    /// </summary>
    public bool SnapshotToWindowsWallpaper { get; set; } = true;

    /// <summary>Se completó la configuración del primer inicio (arranque con Windows, otros programas).</summary>
    public bool FirstRunCompleted { get; set; }

    /// <summary>Ya se le preguntó al usuario por otros programas de fondos.</summary>
    public bool CompetitorsPromptShown { get; set; }

    /// <summary>Cerrar otros programas de fondos (p. ej. Wallpaper Engine) si se abren mientras Wallpaper Forge funciona.</summary>
    public bool CloseOtherWallpaperApps { get; set; }

    /// <summary>Entradas de inicio de otros programas que Wallpaper Forge desactivó (para poder restaurarlas).</summary>
    public List<AutostartEntry> DisabledAutostart { get; set; } = new();
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile), Options);
                if (s != null)
                {
                    // Los diccionarios deserializados pierden el comparador; se reconstruyen.
                    s.PropertyValues = new(s.PropertyValues, StringComparer.OrdinalIgnoreCase);
                    s.Playback = new(s.Playback, StringComparer.OrdinalIgnoreCase);
                    return s;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo leer settings.json, se usan valores por defecto", ex);
            try { File.Copy(AppPaths.SettingsFile, AppPaths.SettingsFile + ".bak", true); } catch { }
        }
        return new AppSettings();
    }

    public static void Save(AppSettings s)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.Roaming);
            var tmp = AppPaths.SettingsFile + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, Options));
            File.Move(tmp, AppPaths.SettingsFile, true);
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo guardar settings.json", ex);
        }
    }
}
