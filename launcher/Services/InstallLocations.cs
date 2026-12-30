using System.Text.Json;

namespace AshLauncher.Services;

internal sealed class InstallLocations
{
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    private readonly ReleaseClient _releases;
    private readonly string _settingsPath;
    private string? _previousRoot;

    public InstallLocations(string defaultRoot, ReleaseClient releases)
    {
        DefaultRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(defaultRoot));
        _releases = releases;
        _settingsPath = Path.Combine(DefaultRoot, "launcher-settings.json");

        var settings = ReadSettings();
        _previousRoot = NormalizePath(settings?.PreviousRoot);
        Target = CreateInstaller(NormalizePath(settings?.SelectedRoot) ?? DefaultRoot);
    }

    public string DefaultRoot { get; }
    public GameInstaller Target { get; private set; }
    public bool IsDefault => SameLocation(Target.Root, DefaultRoot);

    public (GameInstall? AtTarget, GameInstall? Playable) ReadInstalled()
    {
        if (Target.ReadInstalled() is { } atTarget)
            return (atTarget, atTarget);

        if (_previousRoot is { } previous && !SameLocation(previous, Target.Root) &&
            CreateInstaller(previous).ReadInstalled() is { } previousInstall)
            return (null, previousInstall);

        return (null, IsDefault ? null : CreateInstaller(DefaultRoot).ReadInstalled());
    }

    public void Select(string path)
    {
        var root = NormalizePath(path)
            ?? throw new ArgumentException("请选择有效的本机安装目录。", nameof(path));
        if (SameLocation(root, Target.Root))
            return;

        var target = CreateInstaller(root);
        target.CheckWritable();
        var previousRoot = ReadInstalled().Playable?.Root ?? _previousRoot;
        SaveSettings(new LocationSettings(root, previousRoot));
        Target = target;
        _previousRoot = previousRoot;
    }

    private GameInstaller CreateInstaller(string root) =>
        new(root, _releases, customLocation: !SameLocation(root, DefaultRoot));

    private LocationSettings? ReadSettings()
    {
        try
        {
            using var input = File.Open(_settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            return JsonSerializer.Deserialize<LocationSettings>(input);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private void SaveSettings(LocationSettings settings)
    {
        Directory.CreateDirectory(DefaultRoot);
        var temporary = _settingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings));
            File.Move(temporary, _settingsPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    private static string? NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            return null;

        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or IOException)
        {
            return null;
        }
    }

    private static bool SameLocation(string left, string right) => left.Equals(right, PathComparison);

    private sealed record LocationSettings(string SelectedRoot, string? PreviousRoot);
}
