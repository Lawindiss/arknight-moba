using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using AshLauncher.Services;

const string token = "fixture-token";
var root = Path.Combine(Path.GetTempPath(), "AshLauncher-check-" + Guid.NewGuid().ToString("N"));
try
{
    using var handler = new FixtureHandler { Package = MakePackage() };
    using var client = new HttpClient(handler);
    var releases = new ReleaseClient(client);
    var installer = new GameInstaller(root, releases);
    var progress = new SilentProgress();
    Check(installer.ReadInstalled() is null, "An empty directory must have no installed game.");

    var first = await releases.GetLatestAsync(token, default);
    Check(first.Asset?.Id == 1, "The canonical game ZIP must take precedence over other assets.");
    var installed = await installer.InstallAsync(first, token, progress, default);
    Check(File.Exists(installed.Executable) && installer.ReadInstalled() == installed,
        "Installing a nested Unity ZIP must persist the executable and the version.");
    Check(await installer.InstallAsync(first, token, progress, default) == installed &&
        handler.Downloads == 1, "Installing the same asset twice must reuse the existing version.");

    handler.Tag = "v2.5.9";
    handler.Id = 2;
    handler.Package = MakePackage("game/../../outside.txt");
    var malformed = await releases.GetLatestAsync(token, default);
    await RejectAsync<InvalidDataException>(() => installer.InstallAsync(malformed, token, progress, default));
    Check(!File.Exists(Path.Combine(root, "outside.txt")), "An invalid ZIP entry must not escape the staging folder.");

    handler.Package = MakePackage();
    handler.Digest = "sha256:" + new string('0', 64);
    var mismatch = await releases.GetLatestAsync(token, default);
    await RejectAsync<InvalidDataException>(() => installer.InstallAsync(mismatch, token, progress, default));

    handler.Digest = null;
    using var cancel = new CancellationTokenSource();
    var second = await releases.GetLatestAsync(token, default);
    await RejectAsync<OperationCanceledException>(() =>
        installer.InstallAsync(second, token, new CancelOnDownload(cancel), cancel.Token));
    Check(installer.ReadInstalled() == installed && !Directory.EnumerateDirectories(root, ".install-*").Any(),
        "Invalid, corrupt and canceled installs must preserve the existing game and clean staging.");
    var upgraded = await installer.InstallAsync(second, token, progress, default);
    Check(upgraded.Tag == "v2.5.9" && installer.ReadInstalled() == upgraded && File.Exists(installed.Executable),
        "Installing a complete new version must activate it and preserve the prior version.");

    var locations = new InstallLocations(root, releases);
    Check(locations.IsDefault && locations.ReadInstalled() == (upgraded, upgraded),
        "Existing installs must be discovered when no custom location has been configured.");

    var custom = Path.Combine(root, "游戏 files");
    Directory.CreateDirectory(custom);
    var unrelatedFile = Path.Combine(custom, "installed.json");
    File.WriteAllText(unrelatedFile, "Keep this file");
    locations.Select(custom + Path.DirectorySeparatorChar);
    locations = new InstallLocations(root, releases);
    Check(locations.Target.Root == custom && locations.ReadInstalled() == (null, upgraded),
        "Restarting must remember the custom location and still find the previous install.");

    var customInstall = await locations.Target.InstallAsync(second, token, progress, default);
    Check(locations.ReadInstalled() == (customInstall, customInstall) &&
        File.Exists(customInstall.Executable) && Path.GetRelativePath(custom, customInstall.Executable)
            .StartsWith(".ashlauncher" + Path.DirectorySeparatorChar, StringComparison.Ordinal) &&
        File.ReadAllText(unrelatedFile) == "Keep this file" && File.Exists(upgraded.Executable),
        "The same release must install under the custom location without replacing unrelated files or the old copy.");

    locations.Select(Path.Combine(root, "next folder"));
    locations = new InstallLocations(root, releases);
    Check(locations.ReadInstalled() == (null, customInstall),
        "Changing folders again must preserve the last playable custom install across a restart.");

    var selected = locations.Target.Root;
    await RejectAsync<IOException>(() =>
    {
        locations.Select(unrelatedFile);
        return Task.CompletedTask;
    });
    Check(locations.Target.Root == selected && new InstallLocations(root, releases).Target.Root == selected,
        "An unusable destination must leave the selected folder and persisted settings intact.");

    locations.Select(locations.DefaultRoot);
    Check(locations.IsDefault && locations.ReadInstalled() == (upgraded, upgraded),
        "Restoring the default folder must reuse its existing installation.");

    handler.Name = "AshLAN-v2.5.9-Windows-x64.zip";
    Check((await releases.GetLatestAsync(token, default)).Asset?.Id == 2,
        "A single legacy Windows filename must be recognized alongside APKs and launcher archives.");
    handler.Name = "灰烬交汇_v2.5.10_Unity_PC_Windows_x64.zip";
    Check((await releases.GetLatestAsync(token, default)).Asset?.Id == 2, "Release ZIP name.");
    var localRoot = Path.Combine(root, "灰烬交汇 便携版");
    string[] files = ["AshLAN.exe", "UnityPlayer.dll", "AshLAN_Data/globalgamemanagers",
        "AshLAN_Data/resources.assets", "AshLAN_Data/Managed/Assembly-CSharp.dll",
        "AshLAN_Data/Plugins/x86_64/ashmatch.dll"];
    foreach (var file in files)
    {
        Check(PortableClient.Find(localRoot) is null, "A partial unpack must not be playable.");
        var target = Path.Combine(localRoot, file);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, "fixture");
    }
    var local = PortableClient.Find(localRoot)!;
    Check(local.AssetId == 0 && local.Tag == "本地版" && local.Root == localRoot, "No managed receipt needed.");
    var play = PortableClient.StartInfo(local);
    Check(play.WorkingDirectory == localRoot && play.FileName == Path.Combine(localRoot, "AshLAN.exe") &&
        !play.UseShellExecute && !play.Environment.ContainsKey("ARK_LAUNCHER_GITHUB_TOKEN"), "Offline launch.");
    Check(!File.Exists(Path.Combine(localRoot, "installed.json")), "No receipt written for a portable client.");
    File.WriteAllText(Path.Combine(localRoot, files[^1]), "");
    Check(PortableClient.Find(localRoot) is null, "Reject empty native plug-in.");
    Console.WriteLine("PASS: portable launch, Unicode paths, incomplete extraction and isolated environment.");
    Console.WriteLine("PASS: release selection, authenticated download, ZIP and digest validation, cancellation, activation and custom install locations.");
}
finally
{
    if (Directory.Exists(root))
        Directory.Delete(root, recursive: true);
}

static byte[] MakePackage(string? extraPath = null)
{
    using var bytes = new MemoryStream();
    using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
    {
        foreach (var name in new[] { "game/AshLAN.exe", "game/UnityPlayer.dll", "game/AshLAN_Data/boot.config" })
        {
            using var entry = zip.CreateEntry(name).Open();
            entry.WriteByte(1);
        }
        if (extraPath is not null)
            zip.CreateEntry(extraPath);
    }
    return bytes.ToArray();
}

static async Task RejectAsync<TException>(Func<Task> action) where TException : Exception
{
    try
    {
        await action();
        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }
    catch (TException)
    {
    }
}

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

sealed class FixtureHandler : HttpMessageHandler
{
    public required byte[] Package { get; set; }
    public string Tag { get; set; } = "v2.5.8";
    public int Id { get; set; } = 1;
    public string Name { get; set; } = ReleaseClient.WindowsAssetName;
    public string? Digest { get; set; }
    public int Downloads { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri?.Host != "api.github.com" || request.Headers.Authorization?.Parameter != "fixture-token")
            throw new InvalidOperationException("Expected GitHub HTTPS authorization.");

        HttpContent content;
        if (request.RequestUri.AbsolutePath.EndsWith("/releases/latest"))
        {
            var digest = Digest ?? "sha256:" + Convert.ToHexString(SHA256.HashData(Package));
            content = JsonContent.Create(new
            {
                tag_name = Tag,
                draft = false,
                prerelease = false,
                assets = new[]
                {
                    new { id = Id, name = Name, state = "uploaded", size = Package.Length, digest },
                    new { id = 10, name = "ashes-android.apk", state = "uploaded", size = 2, digest },
                    new { id = 11, name = "ash-launcher-windows.zip", state = "uploaded", size = 2, digest }
                }
            });
        }
        else
        {
            if (request.Headers.Accept.Single().MediaType != "application/octet-stream" ||
                !request.RequestUri.AbsolutePath.EndsWith($"/releases/assets/{Id}"))
                throw new InvalidOperationException("Expected the binary asset endpoint.");
            Downloads++;
            content = new ByteArrayContent(Package);
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
    }
}

sealed class SilentProgress : IProgress<InstallProgress>
{
    public void Report(InstallProgress value) { }
}

sealed class CancelOnDownload(CancellationTokenSource source) : IProgress<InstallProgress>
{
    public void Report(InstallProgress value) => source.Cancel();
}
