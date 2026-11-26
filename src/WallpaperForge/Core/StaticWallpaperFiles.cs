namespace WallpaperForge.Core;

/// <summary>
/// Nombres y limpieza de las fotos que quedan como fondo de Windows (ver <c>StaticWallpaper</c>).
/// Sin dependencias de Windows, para poder testearlo.
/// </summary>
public static class StaticWallpaperFiles
{
    /// <summary>"\\.\DISPLAY1" → "DISPLAY1" (sólo letras y números: sirve como nombre de archivo).</summary>
    public static string MonitorKey(string monitorId)
    {
        var chars = monitorId.Where(char.IsLetterOrDigit).ToArray();
        return chars.Length > 0 ? new string(chars) : "monitor";
    }

    /// <summary>
    /// Un nombre nuevo por foto ("DISPLAY1-20261126-143005-120.jpg"): si se repitiera la ruta, Windows podría
    /// seguir mostrando la imagen anterior que ya tenía convertida.
    /// </summary>
    public static string FileName(string monitorId, DateTime when)
        => $"{MonitorKey(monitorId)}-{when:yyyyMMdd-HHmmss-fff}.jpg";

    /// <summary>
    /// Borra las fotos viejas de <paramref name="folder"/>: deja la más nueva de cada monitor y las que
    /// <paramref name="keep"/> dice que Windows está usando. Devuelve las que borró.
    /// </summary>
    public static List<string> Cleanup(string folder, IEnumerable<string> keep)
    {
        var deleted = new List<string>();
        if (!Directory.Exists(folder)) return deleted;
        var keepSet = new HashSet<string>(keep.Where(k => !string.IsNullOrWhiteSpace(k)).Select(Normalize),
            StringComparer.OrdinalIgnoreCase);
        var groups = Directory.GetFiles(folder, "*.jpg")
            .GroupBy(f => KeyOf(Path.GetFileName(f)), StringComparer.OrdinalIgnoreCase);
        foreach (var group in groups)
        {
            // El nombre lleva la fecha en orden año-mes-día-hora: el mayor es el más nuevo.
            var newest = group.OrderByDescending(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase).First();
            foreach (var f in group)
            {
                if (f == newest || keepSet.Contains(Normalize(f))) continue;
                try { File.Delete(f); deleted.Add(f); }
                catch { /* en uso o sin permiso: se intenta la próxima vez */ }
            }
        }
        return deleted;
    }

    private static string KeyOf(string fileName)
    {
        var i = fileName.IndexOf('-');
        return i > 0 ? fileName[..i] : Path.GetFileNameWithoutExtension(fileName);
    }

    private static string Normalize(string path)
    {
        try { return Path.GetFullPath(path); } catch { return path; }
    }
}
