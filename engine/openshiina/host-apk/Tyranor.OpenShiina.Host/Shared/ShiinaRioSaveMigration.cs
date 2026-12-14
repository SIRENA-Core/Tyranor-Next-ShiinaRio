namespace Tyranor.OpenShiina.Host.Shared;

public static class ShiinaRioSaveMigration
{
    // gameDir 与 gameKey 已由 ShiinaRioRequest.TryParse 校验。
    public static string Prepare(string gameDir, string gameKey, string? externalRoot)
    {
        var parent = Path.Combine(gameDir, ".tyranor");
        var root = Path.Combine(parent, "openshiina");
        var saves = Path.Combine(root, "scn");
        var marker = Path.Combine(root, $".migrated-scn-v1-{gameKey}");
        EnsureDirectory(parent);
        EnsureDirectory(root);
        EnsureDirectory(saves);
        if (File.Exists(marker))
        {
            return root;
        }

        if (externalRoot is null)
        {
            throw new IOException("无法检查旧存档，外部应用目录不可用");
        }
        var legacy = Path.Combine(externalRoot, "games", gameKey, "openshiina-data", "scn");
        // 不用 Directory.Exists 吞掉权限错误，避免误判为没有旧档。
        FileAttributes attributes;
        try
        {
            attributes = File.GetAttributes(legacy);
        }
        catch (Exception ex) when (ex is DirectoryNotFoundException or FileNotFoundException)
        {
            return root;
        }

        if (attributes.HasFlag(FileAttributes.ReparsePoint)
            || Path.GetFullPath(root).StartsWith(Path.GetFullPath(legacy) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("旧存档目录无效或与目标目录重叠");
        }

        CopyMissing(legacy, saves);
        // 仅在完整迁移后标记，防止下次启动恢复玩家主动删除的存档。
        using var completed = File.Open(marker, FileMode.CreateNew, FileAccess.Write);
        return root;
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
        foreach (var entry in Directory.EnumerateFileSystemEntries(source))
        {
            var target = Path.Combine(destination, Path.GetFileName(entry));
            if (RejectLink(entry).HasFlag(FileAttributes.Directory))
            {
                EnsureDirectory(target);
                CopyMissing(entry, target);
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
