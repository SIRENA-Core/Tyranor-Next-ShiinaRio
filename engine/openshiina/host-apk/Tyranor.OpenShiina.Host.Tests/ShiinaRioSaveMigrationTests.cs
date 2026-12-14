using Tyranor.OpenShiina.Host.Shared;
using Xunit;

namespace Tyranor.OpenShiina.Host.Tests;

public sealed class ShiinaRioSaveMigrationTests : IDisposable
{
    private readonly string _base = Directory.CreateTempSubdirectory().FullName;
    private const string Key = "0123456789abcdef";
    private string Game => Path.Combine(_base, "游戏");
    private string External => Path.Combine(_base, "external");
    private string Legacy => Path.Combine(External, "games", Key, "openshiina-data");
    private string Root => Path.Combine(Game, ".tyranor", "openshiina");
    private string Prepare() => ShiinaRioSaveMigration.Prepare(Game, Key, External);

    public ShiinaRioSaveMigrationTests() => Directory.CreateDirectory(Game);
    public void Dispose() => Directory.Delete(_base, recursive: true);

    private static string Write(string root, string relative, string content)
    {
        var file = Path.Combine(root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
        return file;
    }

    [Fact]
    public void FreshGameKeepsSavesWhenMovedAndKeyChanges()
    {
        Assert.Equal(Root, Prepare());
        Assert.True(Directory.Exists(Path.Combine(Root, "scn")));
        Write(Root, "scn/A/slot", "progress");
        var moved = Game + "2";
        Directory.Move(Game, moved);
        var root = ShiinaRioSaveMigration.Prepare(moved, "abcdef0123456789", External);
        Assert.Equal("progress", File.ReadAllText(Path.Combine(root, "scn/A/slot")));
    }

    [Fact]
    public void MergesOnlySavesAndNeverRestoresDeletedSlots()
    {
        var old = Write(Legacy, "scn/A/slot", "old");
        Write(Legacy, "scn/B/子目录/slot", "other");
        Write(Legacy, "settings.json", "old settings");
        Write(Legacy, "engine/Formats.Json", "cache");
        var current = Write(Root, "scn/A/slot", "new");
        Assert.Equal(Root, Prepare());
        Assert.Equal("new", File.ReadAllText(current));
        Assert.Equal("old", File.ReadAllText(old));
        Assert.Equal("other", File.ReadAllText(Path.Combine(Root, "scn/B/子目录/slot")));
        Assert.False(File.Exists(Path.Combine(Root, "settings.json")));
        Assert.False(Directory.Exists(Path.Combine(Root, "engine")));
        File.Delete(current);
        Prepare();
        Assert.False(File.Exists(current));
    }

    [Fact]
    public void FailedMigrationCanResumeWithoutOverwritingProgress()
    {
        Write(Legacy, "scn/A/slot", "old");
        var conflict = Write(Root, "scn/A", "blocked");
        Assert.ThrowsAny<IOException>(() => Prepare());
        File.Delete(conflict);
        Prepare();
        Assert.Equal("old", File.ReadAllText(Path.Combine(Root, "scn/A/slot")));
    }

    [Fact]
    public void OnlyImportsTheRequestedLegacyKey()
    {
        Write(Legacy, "scn/A/slot", "old");
        ShiinaRioSaveMigration.Prepare(Game, "abcdef0123456789", External);
        Assert.False(Directory.Exists(Path.Combine(Root, "scn/A")));
        Prepare();
        Assert.True(File.Exists(Path.Combine(Root, "scn/A/slot")));
    }

    [Fact]
    public void FailedFilePublishLeavesNoTemporarySave()
    {
        Write(Legacy, "scn/A/slot", "progress");
        var blocked = Directory.CreateDirectory(Path.Combine(Root, "scn/A/slot"));
        Assert.ThrowsAny<IOException>(() => Prepare());
        Assert.Empty(Directory.GetFiles(blocked.Parent!.FullName));
        blocked.Delete();
        Prepare();
        Assert.Equal("progress", File.ReadAllText(blocked.FullName));
    }

    [Fact]
    public void RejectsLinkedDestination()
    {
        if (OperatingSystem.IsWindows()) return;
        var outside = Directory.CreateDirectory(Path.Combine(_base, "outside"));
        Directory.CreateSymbolicLink(Path.Combine(Game, ".tyranor"), outside.FullName);
        Assert.Throws<IOException>(() => Prepare());
        Assert.Empty(outside.EnumerateFileSystemInfos());
    }
}
