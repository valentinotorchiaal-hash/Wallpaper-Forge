using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WallpaperForge.Core;

/// <summary>
/// Deja una foto de cada wallpaper animado como fondo "fijo" de Windows, en su monitor.
///
/// Por qué: el fondo animado es una ventana de Wallpaper Forge puesta detrás de los íconos. Si la app se cierra
/// (o la cierran a la fuerza, como el modo grabación), esa ventana desaparece y se ve el fondo propio de Windows,
/// que seguía siendo el último que había dejado otro programa (p. ej. las capturas que guarda Lively).
/// Con esto, el fondo de Windows pasa a ser una foto del mismo wallpaper. Es la misma idea que usa Lively.
///
/// Sólo se cambia la imagen de cada monitor (IDesktopWallpaper.SetWallpaper); la posición (rellenar, ajustar...),
/// el color de fondo y el resto de la configuración de Windows no se tocan.
/// </summary>
public static class StaticWallpaper
{
    public sealed record Snapshot(MonitorInfo Monitor, string Path);

    /// <summary>
    /// Guarda la captura (PNG de WebView2) como JPG en la carpeta propia y devuelve la ruta.
    /// Devuelve null si la imagen es toda negra (el video o la escena todavía no se dibujó) y <paramref name="acceptBlank"/> es false.
    /// </summary>
    public static string? Save(string monitorId, byte[] png, bool acceptBlank)
    {
        var path = Path.Combine(AppPaths.StaticWallpaperDir, StaticWallpaperFiles.FileName(monitorId, DateTime.Now));
        var size = SaveTo(path, png, acceptBlank);
        if (size == null) return null;
        Log.Info($"Foto del fondo de {monitorId}: {size.Value.Width}x{size.Value.Height} → {path}");
        return path;
    }

    /// <summary>Guarda la captura como JPG en <paramref name="path"/>. Devuelve su tamaño, o null si es toda negra y no se acepta.</summary>
    public static Size? SaveTo(string path, byte[] png, bool acceptBlank)
    {
        using var ms = new MemoryStream(png);
        using var bmp = new Bitmap(ms);
        if (!acceptBlank && IsBlank(bmp)) return null;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var p = new EncoderParameters(1);
        p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 95L);
        bmp.Save(path, jpeg, p);
        return bmp.Size;
    }

    /// <summary>Toda negra (o casi): se mira una grilla de 32x18 puntos.</summary>
    private static bool IsBlank(Bitmap bmp)
    {
        for (int y = 0; y < 18; y++)
            for (int x = 0; x < 32; x++)
            {
                var c = bmp.GetPixel((int)((x + 0.5) * bmp.Width / 32), (int)((y + 0.5) * bmp.Height / 18));
                if (Math.Max(c.R, Math.Max(c.G, c.B)) > 10) return false;
            }
        return true;
    }

    /// <summary>Pone cada foto como fondo de Windows de su monitor. Devuelve cuántas se pusieron.</summary>
    public static Task<int> ApplyAsync(IReadOnlyList<Snapshot> items) => RunStaAsync(() =>
    {
        var dw = Create();
        try
        {
            var paths = DevicePaths(dw);
            int position = -1;
            try { position = dw.GetPosition(); } catch { }
            // Mosaico (1) o "expandir" (5) a lo largo de todos los monitores no muestran bien una foto por monitor.
            // No se cambia (es una elección del usuario): sólo se avisa en el log.
            if (position is 1 or 5) Log.Warn($"El fondo de Windows está en posición {(position == 1 ? "mosaico" : "expandir")}: la foto de cada monitor puede no verse bien");

            int ok = 0;
            foreach (var s in items)
            {
                var id = FindDevicePath(dw, paths, s.Monitor);
                if (id == null)
                {
                    Log.Warn($"Fondo de Windows: no se encontró {s.Monitor.Id} entre los monitores de Windows ({paths.Count})");
                    continue;
                }
                try
                {
                    dw.SetWallpaper(id, s.Path);
                    ok++;
                    Log.Info($"Fondo de Windows de {s.Monitor.Id} = {Path.GetFileName(s.Path)}");
                }
                catch (Exception ex) { Log.Warn($"No se pudo poner el fondo de Windows de {s.Monitor.Id}: {ex.Message}"); }
            }
            return ok;
        }
        finally { Marshal.ReleaseComObject(dw); }
    });

    /// <summary>Las imágenes que Windows usa hoy como fondo (una por monitor). Sirve para no borrar una que esté en uso.</summary>
    public static Task<List<string>> CurrentAsync() => RunStaAsync(() =>
    {
        var dw = Create();
        try
        {
            var list = new List<string>();
            foreach (var p in DevicePaths(dw))
            {
                try { var w = dw.GetWallpaper(p); if (!string.IsNullOrEmpty(w)) list.Add(w); } catch { }
            }
            return list;
        }
        finally { Marshal.ReleaseComObject(dw); }
    });

    /// <summary>Borra fotos viejas de la carpeta propia (nunca la que Windows esté usando ni la última de cada monitor).</summary>
    public static async Task CleanupAsync(IEnumerable<string> alsoKeep)
    {
        try
        {
            var keep = (await CurrentAsync()).Concat(alsoKeep).ToList();
            var deleted = await Task.Run(() => StaticWallpaperFiles.Cleanup(AppPaths.StaticWallpaperDir, keep));
            if (deleted.Count > 0) Log.Info($"Fotos viejas del fondo borradas: {deleted.Count}");
        }
        catch (Exception ex) { Log.Warn("Limpieza de fotos del fondo: " + ex.Message); }
    }

    private static IDesktopWallpaper Create()
    {
        var type = Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD"), throwOnError: true)!;
        return (IDesktopWallpaper)Activator.CreateInstance(type)!;
    }

    private static List<string> DevicePaths(IDesktopWallpaper dw)
    {
        var list = new List<string>();
        uint n = dw.GetMonitorDevicePathCount();
        for (uint i = 0; i < n; i++)
        {
            try { list.Add(dw.GetMonitorDevicePathAt(i)); } catch { }
        }
        return list;
    }

    /// <summary>
    /// Traduce el monitor de la app ("\\.\DISPLAY1") al id de IDesktopWallpaper ("\\?\DISPLAY#GSM5ACB#...").
    /// Primero por el nombre de interfaz del monitor (es el mismo texto) y, si no, por su posición en pantalla.
    /// </summary>
    private static string? FindDevicePath(IDesktopWallpaper dw, List<string> paths, MonitorInfo m)
    {
        var dd = new Native.DISPLAY_DEVICE { cb = Marshal.SizeOf<Native.DISPLAY_DEVICE>() };
        for (uint i = 0; Native.EnumDisplayDevices(m.Id, i, ref dd, Native.EDD_GET_DEVICE_INTERFACE_NAME); i++)
        {
            var device = dd.DeviceID;
            var hit = paths.FirstOrDefault(p => string.Equals(p, device, StringComparison.OrdinalIgnoreCase));
            if (hit != null) return hit;
            dd = new Native.DISPLAY_DEVICE { cb = Marshal.SizeOf<Native.DISPLAY_DEVICE>() };
        }
        foreach (var p in paths)
        {
            try
            {
                var r = dw.GetMonitorRECT(p);
                if (r.Left == m.Bounds.Left && r.Top == m.Bounds.Top && r.Right == m.Bounds.Right && r.Bottom == m.Bounds.Bottom)
                    return p;
            }
            catch { /* monitor apagado o desconectado */ }
        }
        return null;
    }

    /// <summary>IDesktopWallpaper es COM y habla con Explorer: se usa en un hilo STA propio para no trabar la interfaz.</summary>
    private static Task<T> RunStaAsync<T>(Func<T> work)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { tcs.SetResult(work()); }
            catch (Exception ex) { tcs.SetException(ex); }
        })
        { IsBackground = true, Name = "Wallpaper Forge: fondo de Windows" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return tcs.Task;
    }
}

/// <summary>Interfaz de Windows para el fondo de cada monitor (shobjidl_core.h). Sólo los métodos que se usan, en orden.</summary>
[ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDesktopWallpaper
{
    void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorID, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);
    [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorID);
    [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint monitorIndex);
    uint GetMonitorDevicePathCount();
    Native.RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID);
    void SetBackgroundColor(uint color);
    uint GetBackgroundColor();
    void SetPosition(int position);
    int GetPosition();
}
