using System.Buffers;
using System.IO.Compression;
using System.Text.Json;

namespace AshLauncher.Services;

internal sealed class GameInstaller(string root, ReleaseClient releases, bool customLocation = false)
{
    public const string GameExecutable = "AshLAN.exe";

    public string Root { get; } = Path.GetFullPath(root);
    private string StorePath => customLocation ? Path.Combine(Root, ".ashlauncher") : Root;
    private string StatePath => Path.Combine(StorePath, "installed.json");
    private string VersionsPath => Path.Combine(StorePath, "versions");

    public void CheckWritable()
    {
        Directory.CreateDirectory(StorePath);
        var probePath = Path.Combine(StorePath, ".write-" + Guid.NewGuid().ToString("N"));
        using var probe = new FileStream(probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 1, FileOptions.DeleteOnClose);
    }

    public GameInstall? ReadInstalled()
    {
        try
        {
            using var state = File.Open(StatePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            var receipt = JsonSerializer.Deserialize<InstallReceipt>(state);
            if (receipt is null || !Guid.TryParseExact(receipt.Directory, "N", out _) ||
                string.IsNullOrWhiteSpace(receipt.Tag) || receipt.AssetId <= 0 ||
                string.IsNullOrWhiteSpace(receipt.Executable))
                return null;

            var executable = ResolvePackagePath(Path.Combine(VersionsPath, receipt.Directory), receipt.Executable);
            return Path.GetFileName(executable).Equals(GameExecutable, StringComparison.OrdinalIgnoreCase) &&
                IsPlayer(executable) ? new GameInstall(receipt.Tag, receipt.AssetId, executable, Root) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
            or InvalidDataException or ArgumentException)
        {
            return null;
        }
    }

    public async Task<GameInstall> InstallAsync(GameRelease release, string? token,
        IProgress<InstallProgress> progress, CancellationToken cancellation)
    {
        var asset = release.Asset ?? throw new InvalidOperationException("该发行版没有可下载的游戏包。");
        Directory.CreateDirectory(StorePath);
        using var installLock = AcquireInstallLock();
        var installed = ReadInstalled();
        if (installed?.AssetId == asset.Id && installed.Tag == release.Tag)
            return installed;

        var id = Guid.NewGuid().ToString("N");
        var staging = Path.Combine(StorePath, ".install-" + id);
        var archivePath = Path.Combine(staging, "game.zip");
        var extracted = Path.Combine(staging, "game");
        var destination = Path.Combine(VersionsPath, id);
        var moved = false;
        var activated = false;
        try
        {
            Directory.CreateDirectory(extracted);
            await releases.DownloadAsync(asset, token, archivePath, progress, cancellation);
            await ExtractAsync(archivePath, extracted, progress, cancellation);
            var players = Directory.EnumerateFiles(extracted, GameExecutable, SearchOption.AllDirectories)
                .Where(IsPlayer).Take(2).ToArray();
            if (players.Length != 1)
                throw new InvalidDataException("ZIP 中必须包含一套完整的 Unity Windows 客户端（AshLAN.exe）。");

            var relativeExecutable = Path.GetRelativePath(extracted, players[0]);
            var receipt = new InstallReceipt(release.Tag, asset.Id, id, relativeExecutable);
            var temporaryReceipt = Path.Combine(staging, "installed.json");
            await File.WriteAllTextAsync(temporaryReceipt, JsonSerializer.Serialize(receipt), cancellation);
            cancellation.ThrowIfCancellationRequested();

            Directory.CreateDirectory(VersionsPath);
            Directory.Move(extracted, destination);
            moved = true;
            File.Move(temporaryReceipt, StatePath, overwrite: true);
            activated = true;
            return new GameInstall(release.Tag, asset.Id, Path.Combine(destination, relativeExecutable), Root);
        }
        finally
        {
            if (moved && !activated)
                TryDeleteDirectory(destination);
            TryDeleteDirectory(staging);
        }
    }

    private FileStream AcquireInstallLock()
    {
        try
        {
            return File.Open(Path.Combine(StorePath, "install.lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        }
        catch (IOException error)
        {
            throw new IOException("无法锁定安装目录。请检查是否有另一个启动器正在安装。", error);
        }
    }

    private static async Task ExtractAsync(string archivePath, string destination,
        IProgress<InstallProgress> progress, CancellationToken cancellation)
    {
        using var zip = ZipFile.OpenRead(archivePath);
        var total = zip.Entries.Sum(entry => entry.Length);
        long extracted = 0;
        var lastReport = Environment.TickCount64;
        progress.Report(new InstallProgress("正在解压游戏", 0, total));
        var buffer = ArrayPool<byte>.Shared.Rent(128 * 1024);
        try
        {
            foreach (var entry in zip.Entries)
            {
                cancellation.ThrowIfCancellationRequested();
                if (((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                    throw new InvalidDataException("游戏包包含不支持的符号链接。");

                var path = ResolvePackagePath(destination, entry.FullName);
                if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
                {
                    Directory.CreateDirectory(path);
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    bufferSize: 128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
                await using var input = entry.Open();
                long entryBytes = 0;
                int read;
                while ((read = await input.ReadAsync(buffer.AsMemory(), cancellation)) != 0)
                {
                    entryBytes += read;
                    if (entryBytes > entry.Length)
                        throw new InvalidDataException("ZIP 文件内容与其解压大小不一致。");
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellation);
                    extracted += read;
                    if (Environment.TickCount64 - lastReport >= 100)
                    {
                        progress.Report(new InstallProgress("正在解压游戏", extracted, total));
                        lastReport = Environment.TickCount64;
                    }
                }

                if (entryBytes != entry.Length)
                    throw new InvalidDataException("ZIP 文件内容不完整。");
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static string ResolvePackagePath(string root, string relative)
    {
        var parts = relative.TrimEnd('/', '\\').Split('/', '\\');
        foreach (var part in parts)
        {
            var name = part.Split('.', 2)[0].TrimEnd().ToUpperInvariant();
            if (part.Length == 0 || part.EndsWith('.') || part.EndsWith(' ') ||
                part.Any(character => character < 32 || "<>:\"|?*".Contains(character)) ||
                name is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
                (name.Length == 4 && (name.StartsWith("COM") || name.StartsWith("LPT")) &&
                    "0123456789¹²³".Contains(name[3])))
                throw new InvalidDataException("游戏包包含无效的 Windows 文件路径。");
        }

        return Path.Combine(root, Path.Combine(parts));
    }

    private static bool IsPlayer(string exe)
    {
        var directory = Path.GetDirectoryName(exe)!;
        return File.Exists(exe) && File.Exists(Path.Combine(directory, "UnityPlayer.dll")) &&
            Directory.Exists(Path.Combine(directory, "AshLAN_Data"));
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // A canceled or failed installation must preserve the original error.
        }
    }

    private sealed record InstallReceipt(string Tag, long AssetId, string Directory, string Executable);
}

internal sealed record GameInstall(string Tag, long AssetId, string Executable, string Root);
internal sealed record InstallProgress(string Stage, long Bytes, long Total);
