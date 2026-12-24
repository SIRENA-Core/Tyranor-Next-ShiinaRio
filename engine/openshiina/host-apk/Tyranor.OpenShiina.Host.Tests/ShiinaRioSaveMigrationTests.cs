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
    private string Hidden => Path.Combine(Game, ".tyranor", "openshiina");
    private string Root => Path.Combine(Game, "savedata", "ShiinaRio");
    private string Completed => Path.Combine(Root, ".migrated-savedata-v1");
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
        Assert.True(File.Exists(Completed));
        Assert.True(ShiinaRioSaveMigration.IsReady(Root));
        Assert.False(Directory.Exists(Path.Combine(Game, ".tyranor")));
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
        Assert.False(File.Exists(Completed));
        File.Delete(conflict);
        Prepare();
        Assert.True(File.Exists(Completed));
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
    public void MigratesHiddenRootAndKeepsOriginals()
    {
        var old = Write(Hidden, "scn/A/slot", "hidden");
        Write(Hidden, "scn/A/.migrate-0123.tmp", "partial");
        Write(Hidden, "settings.json", "old settings");
        Write(Hidden, "engine/Formats.Json", "cache");
        Assert.False(ShiinaRioSaveMigration.IsReady(Hidden));
        Assert.Equal(Root, Prepare());
        Assert.Equal("hidden", File.ReadAllText(Path.Combine(Root, "scn/A/slot")));
        Assert.Equal("hidden", File.ReadAllText(old));
        Assert.Single(Directory.GetFiles(Path.Combine(Root, "scn/A")));
        Assert.False(File.Exists(Path.Combine(Root, "settings.json")));
        Assert.False(Directory.Exists(Path.Combine(Root, "engine")));
        Assert.True(File.Exists(Completed));
        Assert.False(ShiinaRioSaveMigration.IsReady(Hidden));
    }

    [Fact]
    public void PrefersCurrentThenHiddenThenExternal()
    {
        Write(Root, "scn/A/1", "current");
        Write(Hidden, "scn/A/1", "hidden");
        Write(Hidden, "scn/A/2", "hidden");
        Write(Legacy, "scn/A/1", "external");
        Write(Legacy, "scn/A/2", "external");
        Write(Legacy, "scn/A/3", "external");
        Prepare();
        Assert.Equal("current", File.ReadAllText(Path.Combine(Root, "scn/A/1")));
        Assert.Equal("hidden", File.ReadAllText(Path.Combine(Root, "scn/A/2")));
        Assert.Equal("external", File.ReadAllText(Path.Combine(Root, "scn/A/3")));
    }

    [Fact]
    public void DeletedSavesStayDeletedAfterHiddenRootIsMigratedOrRemoved()
    {
        Write(Hidden, $".migrated-scn-v1-{Key}", "");
        Write(Hidden, "scn/A/kept", "hidden");
        Write(Legacy, "scn/A/deleted", "external");
        Prepare();
        Assert.False(File.Exists(Path.Combine(Root, "scn/A/deleted")));

        File.Delete(Path.Combine(Root, "scn/A/kept"));
        Prepare();
        Assert.False(File.Exists(Path.Combine(Root, "scn/A/kept")));

        Directory.Delete(Path.Combine(Game, ".tyranor"), recursive: true);
        Prepare();
        Assert.Empty(Directory.GetFiles(Path.Combine(Root, "scn/A")));
    }

    [Fact]
    public void InterruptedMigrationResumesAndClearsPartialFiles()
    {
        Write(Hidden, "scn/A/1", "one");
        Write(Hidden, "scn/A/2", "two");
        // 模拟进程在复制第二个文件时被杀：没有完成标记，留下临时文件。
        Write(Root, "scn/A/1", "one");
        var partial = Write(Root, "scn/A/.migrate-0123456789abcdef.tmp", "t");
        Prepare();
        Assert.False(File.Exists(partial));
        Assert.Equal("two", File.ReadAllText(Path.Combine(Root, "scn/A/2")));
        Assert.True(File.Exists(Completed));
    }

    [Fact]
    public void KeepsOriginalSavedataAndItsCasing()
    {
        var original = Write(Game, "SaveData/save01.dat", "pc");
        var root = Prepare();
        Assert.Equal(Path.Combine(Game, "SaveData", "ShiinaRio"), root);
        Assert.Equal("pc", File.ReadAllText(original));
        Assert.Equal("SaveData", Path.GetFileName(Assert.Single(Directory.GetDirectories(Game))));
        Assert.Equal(2, Directory.GetFileSystemEntries(Path.Combine(Game, "SaveData")).Length);
    }

    [Theory]
    [InlineData("游戏/savedata")]
    [InlineData("游戏/savedata/ShiinaRio")]
    [InlineData("游戏/.tyranor")]
    [InlineData("游戏/.tyranor/openshiina/scn")]
    [InlineData("external/games/0123456789abcdef/openshiina-data/scn")]
    public void RejectsLinkedDirectories(string relative)
    {
        // Windows 创建符号链接需要额外权限，由 CI（Linux）覆盖。
        if (OperatingSystem.IsWindows()) return;
        var outside = Directory.CreateDirectory(Path.Combine(_base, "outside"));
        var link = Path.Combine(_base, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        Directory.CreateSymbolicLink(link, outside.FullName);
        Assert.Throws<IOException>(() => Prepare());
        Assert.Empty(outside.EnumerateFileSystemInfos());
        Assert.False(File.Exists(Completed));
    }

    [Fact]
    public void RejectsLinkedSaveFile()
    {
        if (OperatingSystem.IsWindows()) return;
        var outside = Write(_base, "outside.dat", "secret");
        Directory.CreateDirectory(Path.Combine(Hidden, "scn/A"));
        File.CreateSymbolicLink(Path.Combine(Hidden, "scn/A/slot"), outside);
        Assert.Throws<IOException>(() => Prepare());
        Assert.False(File.Exists(Completed));
    }
}
