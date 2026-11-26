using WallpaperForge.Core;
using Xunit;

namespace WallpaperForge.Tests;

public class StaticWallpaperTests
{
    [Theory]
    [InlineData(@"\\.\DISPLAY1", "DISPLAY1")]
    [InlineData(@"\\.\DISPLAY12", "DISPLAY12")]
    [InlineData(@"\\?\..", "monitor")]
    public void MonitorKey_OnlyLettersAndDigits(string id, string expected)
        => Assert.Equal(expected, StaticWallpaperFiles.MonitorKey(id));

    [Fact]
    public void FileName_IsNewEachTimeAndSortsByDate()
    {
        var a = StaticWallpaperFiles.FileName(@"\\.\DISPLAY1", new DateTime(2026, 11, 26, 9, 5, 3, 7));
        var b = StaticWallpaperFiles.FileName(@"\\.\DISPLAY1", new DateTime(2026, 11, 26, 14, 30, 0, 0));
        Assert.Equal("DISPLAY1-20261126-090503-007.jpg", a);
        Assert.True(string.CompareOrdinal(b, a) > 0);
    }

    [Fact]
    public void Cleanup_KeepsNewestPerMonitorAndFilesInUse()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wf-static-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string F(string name) { var p = Path.Combine(dir, name); File.WriteAllText(p, "x"); return p; }
            var old1 = F("DISPLAY1-20261120-100000-000.jpg");
            var inUse1 = F("DISPLAY1-20261125-100000-000.jpg");
            var new1 = F("DISPLAY1-20261126-100000-000.jpg");
            var old2 = F("DISPLAY2-20261120-100000-000.jpg");
            var new2 = F("DISPLAY2-20261126-100000-000.jpg");
            var other = F("notas.txt");

            var deleted = StaticWallpaperFiles.Cleanup(dir, new[] { inUse1.ToUpperInvariant() });

            Assert.Equal(new[] { old1, old2 }.OrderBy(x => x), deleted.OrderBy(x => x));
            Assert.True(File.Exists(inUse1));
            Assert.True(File.Exists(new1));
            Assert.True(File.Exists(new2));
            Assert.True(File.Exists(other));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Cleanup_MissingFolderDoesNothing()
        => Assert.Empty(StaticWallpaperFiles.Cleanup(Path.Combine(Path.GetTempPath(), "no-existe-" + Guid.NewGuid()), Array.Empty<string>()));
}
