using System.IO.Enumeration;

namespace Tyranor.OpenShiina.Host.Shared;

public static class ShiinaRioSaveMigration
{
    // TYN 依据此文件判断新目录是否生效，名称不得单方面更改。
    public const string CompletedMarker = ".migrated-savedata-v1";
    private const string ImportMarkerPrefix = ".migrated-scn-v1-";
    private const string TempPattern = ".migrate-*.tmp";

    /// <summary>
    /// 准备数据根 `&lt;gameDir&gt;/savedata/ShiinaRio`，按需迁移旧存档并返回其路径。
    /// `savedata` 中 `ShiinaRio` 以外的内容属于原版游戏，不读写。
    /// </summary>
    // gameDir 与 gameKey 已由 ShiinaRioRequest.TryParse 校验。
    public static string Prepare(string gameDir, string gameKey, string? externalRoot)
    {
        var parent = ResolveDirectory(gameDir, "savedata");
        EnsureDirectory(parent);
        var root = ResolveDirectory(parent, "ShiinaRio");
        EnsureDirectory(root);
        var saves = Path.Combine(root, "scn");
        EnsureDirectory(saves);

        var completed = Path.Combine(root, CompletedMarker);
        var imported = Path.Combine(root, ImportMarkerPrefix + gameKey);
        if (!MarkerExists(completed))
        {
            ImportHiddenRoot(gameDir, root, saves);
        }
        // 每个 gameKey 只从外部目录导入一次，防止恢复玩家主动删除的存档。
        if (!MarkerExists(imported))
        {
            if (externalRoot is null)
            {
                throw new IOException("无法检查旧存档，外部应用目录不可用");
            }
            var external = Path.Combine(externalRoot, "games", gameKey, "openshiina-data", "scn");
            if (SourceExists(external))
            {
                Import(external, saves);
                WriteMarker(imported);
            }
        }
        // 必须最后写入：标记出现前 TYN 仍使用旧目录。
        if (!MarkerExists(completed))
        {
            WriteMarker(completed);
        }
        return root;
    }

    /// <summary>
    /// 数据根是否已完成迁移。宿主升级后，系统可能用升级前的 Intent 恢复游戏窗口，须据此拒绝旧数据根。
    /// </summary>
    public static bool IsReady(string dataRoot) => File.Exists(Path.Combine(dataRoot, CompletedMarker));

    // v0.1.3、v0.1.4 的数据根。
    private static void ImportHiddenRoot(string gameDir, string root, string saves)
    {
        var parent = Path.Combine(gameDir, ".tyranor");
        var hidden = Path.Combine(parent, "openshiina");
        if (!SourceExists(parent) || !SourceExists(hidden))
        {
            return;
        }
        var source = Path.Combine(hidden, "scn");
        if (SourceExists(source))
        {
            Import(source, saves);
        }
        // 导入记录一并带走，玩家以后删除旧目录时也不会重新导入外部存档。
        foreach (var marker in Directory.EnumerateFiles(hidden, ImportMarkerPrefix + "*"))
        {
            var target = Path.Combine(root, Path.GetFileName(marker));
            if (!MarkerExists(target))
            {
                WriteMarker(target);
            }
        }
    }

    // 沿用大小写不同的已有目录，避免在区分大小写的文件系统上另建一个。
    private static string ResolveDirectory(string parent, string name)
    {
        var existing = Directory.EnumerateDirectories(parent)
            .Select(path => Path.GetFileName(path))
            .Where(item => string.Equals(item, name, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item == name ? 0 : 1)
            .ThenBy(item => item, StringComparer.Ordinal)
            .FirstOrDefault();
        return Path.Combine(parent, existing ?? name);
    }

    // 不用 File.Exists / Directory.Exists 吞掉权限错误，避免误判为没有旧档。
    private static FileAttributes? AttributesOrNull(string path)
    {
        try
        {
            return RejectLink(path);
        }
        catch (Exception ex) when (ex is DirectoryNotFoundException or FileNotFoundException)
        {
            return null;
        }
    }

    private static bool SourceExists(string path) => AttributesOrNull(path) is not null;

    private static bool MarkerExists(string path)
    {
        var attributes = AttributesOrNull(path);
        if (attributes?.HasFlag(FileAttributes.Directory) == true)
        {
            throw new IOException($"迁移标记不是普通文件：{path}");
        }
        return attributes is not null;
    }

    private static void WriteMarker(string path)
    {
        using var marker = File.Open(path, FileMode.CreateNew, FileAccess.Write);
    }

    private static void Import(string source, string saves)
    {
        if (Path.GetFullPath(saves).StartsWith(Path.GetFullPath(source) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("旧存档目录与目标目录重叠");
        }
        CopyMissing(source, saves);
    }

    private static void EnsureDirectory(string path)
    {
        Directory.CreateDirectory(path);
        RejectLink(path);
    }

    private static FileAttributes RejectLink(string path)
    {
        var attributes = File.GetAttributes(path);
        if (attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            throw new IOException($"存档目录不支持符号链接：{path}");
        }
        return attributes;
    }

    private static void CopyMissing(string source, string destination)
    {
        // 清理上次进程被杀时残留的临时文件。
        foreach (var stale in Directory.GetFiles(destination, TempPattern))
        {
            File.Delete(stale);
        }
        foreach (var entry in Directory.EnumerateFileSystemEntries(source))
        {
            var target = Path.Combine(destination, Path.GetFileName(entry));
            if (RejectLink(entry).HasFlag(FileAttributes.Directory))
            {
                EnsureDirectory(target);
                CopyMissing(entry, target);
                continue;
            }
            if (FileSystemName.MatchesSimpleExpression(TempPattern, Path.GetFileName(entry)))
            {
                continue;
            }
            if (File.Exists(target))
            {
                RejectLink(target);
                continue;
            }

            // 同目录临时文件，复制中断时不留下同名半份存档。
            var temp = Path.Combine(destination, $".migrate-{Guid.NewGuid():N}.tmp");
            try
            {
                File.Copy(entry, temp);
                File.Move(temp, target);
            }
            finally
            {
                File.Delete(temp);
            }
        }
    }
}
