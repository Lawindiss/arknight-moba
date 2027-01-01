using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;

namespace AshLauncher.Services;

// The local player is a sibling of the launcher, including self-contained single-file builds.
// It is not an install receipt and never becomes a target for an in-place download.
internal static class PortableClient
{
    private static readonly string[] RequiredFiles =
    [
        GameInstaller.GameExecutable, "UnityPlayer.dll", "AshLAN_Data/globalgamemanagers",
        "AshLAN_Data/resources.assets", "AshLAN_Data/Plugins/x86_64/ashmatch.dll",
        "AshLAN_Data/Managed/Assembly-CSharp.dll"
    ];

    public static GameInstall? Find(string directory)
    {
        var root = Path.GetFullPath(directory);
        try
        {
            foreach (var file in RequiredFiles)
            {
                var info = new FileInfo(Path.Combine(root, file));
                if (!info.Exists || info.Length == 0) return null;
            }
            var tag = "本地版";
            var meta = typeof(PortableClient).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>();
            string? Field(string key) => meta.FirstOrDefault(x => x.Key == key)?.Value;
            if (Version.TryParse(Field("BundledGameVersion"), out var version) &&
                Field("BundledAssemblyHash") is { Length: 64 } expected)
            {
                using var assembly = File.OpenRead(Path.Combine(root, RequiredFiles[^1]));
                if (Convert.ToHexString(SHA256.HashData(assembly)).Equals(expected, StringComparison.OrdinalIgnoreCase))
                    tag = "v" + version;
            }
            return new GameInstall(tag, 0, Path.Combine(root, GameInstaller.GameExecutable), root);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static string? ReadNotes(GameInstall game)
    {
        if (game.AssetId != 0 || !game.Tag.StartsWith('v') || !Version.TryParse(game.Tag[1..], out _))
            return null;
        try
        {
            var info = new FileInfo(Path.Combine(game.Root, $"灰烬交汇_{game.Tag}_更新说明.txt"));
            return info.Exists && info.Length is > 0 and <= 262144 ? File.ReadAllText(info.FullName) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static ProcessStartInfo StartInfo(GameInstall game)
    {
        var info = new ProcessStartInfo(game.Executable)
        {
            WorkingDirectory = Path.GetDirectoryName(game.Executable)!,
            UseShellExecute = false
        };
        info.Environment.Remove("ARK_LAUNCHER_GITHUB_TOKEN");
        return info;
    }
}
