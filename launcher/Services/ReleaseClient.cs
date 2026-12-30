using System.Buffers;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AshLauncher.Services;

internal sealed class ReleaseClient(HttpClient http)
{
    private const string Repository = "dni225588-sketch/arknight-moba";
    private const string Api = "https://api.github.com/repos/" + Repository;
    public const string ReleasesPage = "https://github.com/" + Repository + "/releases";
    public const string WindowsAssetName = "ashlan-windows-x64.zip";

    private static readonly Regex WindowsName = new(
        @"(?:windows|(?<![a-z0-9])(?:win(?:64|[-_ .]?x64)?|pc)(?![a-z0-9]))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex OtherBuild = new(
        @"launcher|启动器|source|源码|symbol|debug|32bit|win32|x86(?![._-]?64)|arm|android|安卓",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public async Task<GameRelease> GetLatestAsync(string? token, CancellationToken cancellation)
    {
        using var request = CreateRequest("/releases/latest", "application/vnd.github+json", token);
        using var response = await http.SendAsync(request, cancellation);
        EnsureSuccess(response, token);
        var release = await response.Content.ReadFromJsonAsync<GitHubRelease>(cancellationToken: cancellation);
        if (release is null || string.IsNullOrWhiteSpace(release.Tag) || release.Draft || release.Prerelease)
            throw new InvalidDataException("GitHub 没有返回有效的正式发行版。");

        var candidates = (release.Assets ?? []).Where(asset =>
            asset.Id > 0 && asset.Size > 0 && asset.State == "uploaded" &&
            asset.Name?.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) == true).ToArray();
        var asset = candidates.FirstOrDefault(asset =>
            WindowsAssetName.Equals(asset.Name, StringComparison.OrdinalIgnoreCase));
        if (asset is null)
        {
            var windows = candidates.Where(asset =>
                WindowsName.IsMatch(asset.Name!) && !OtherBuild.IsMatch(asset.Name!)).ToArray();
            if (windows.Length == 1)
                asset = windows[0];
        }

        var assetMessage = asset is null
            ? $"未找到唯一的 Windows x64 游戏包。发行版可附加 {WindowsAssetName}。"
            : null;
        return new GameRelease(release.Tag, release.Name, release.Body, release.PublishedAt, asset, assetMessage);
    }

    public async Task DownloadAsync(ReleaseAsset asset, string? token, string path,
        IProgress<InstallProgress> progress, CancellationToken cancellation)
    {
        using var request = CreateRequest($"/releases/assets/{asset.Id}", "application/octet-stream", token);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
        EnsureSuccess(response, token);
        if (response.Content.Headers.ContentType?.MediaType is "application/json" or "application/vnd.github+json")
            throw new InvalidDataException("GitHub 返回了附件信息，未提供可下载的 ZIP 内容。");
        if (response.Content.Headers.ContentLength is long length && length != asset.Size)
            throw new InvalidDataException("下载响应的大小与发行版记录不一致。");

        using var idleTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var input = await response.Content.ReadAsStreamAsync(cancellation);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var buffer = ArrayPool<byte>.Shared.Rent(128 * 1024);
        try
        {
            long downloaded = 0;
            progress.Report(new InstallProgress("正在下载游戏", 0, asset.Size));
            var lastReport = Environment.TickCount64;
            while (true)
            {
                idleTimeout.CancelAfter(TimeSpan.FromSeconds(45));
                var read = await input.ReadAsync(buffer.AsMemory(), idleTimeout.Token);
                idleTimeout.CancelAfter(Timeout.InfiniteTimeSpan);
                if (read == 0)
                    break;

                downloaded += read;
                if (downloaded > asset.Size)
                    throw new InvalidDataException("下载内容超过发行版记录的大小。");
                hash.AppendData(buffer, 0, read);
                await output.WriteAsync(buffer.AsMemory(0, read), cancellation);
                if (Environment.TickCount64 - lastReport >= 100)
                {
                    progress.Report(new InstallProgress("正在下载游戏", downloaded, asset.Size));
                    lastReport = Environment.TickCount64;
                }
            }

            if (downloaded != asset.Size)
                throw new InvalidDataException("下载不完整，请重新下载。");
            var digest = "sha256:" + Convert.ToHexString(hash.GetHashAndReset());
            if (!string.IsNullOrWhiteSpace(asset.Digest) &&
                !digest.Equals(asset.Digest, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("ZIP 的 SHA-256 与 GitHub 发行版记录不一致。");
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new TimeoutException("下载连接长时间未收到数据，请重试。");
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static HttpRequestMessage CreateRequest(string path, string mediaType, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, Api + path);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(mediaType));
        request.Headers.UserAgent.ParseAdd("AshLauncher/1.0");
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private static void EnsureSuccess(HttpResponseMessage response, string? token)
    {
        if (response.IsSuccessStatusCode)
            return;
        throw response.StatusCode switch
        {
            HttpStatusCode.NotFound when string.IsNullOrWhiteSpace(token) =>
                new InvalidOperationException("未找到可访问的发行版。私有仓库请使用本机 Git 登录或填写 GitHub 访问令牌。"),
            HttpStatusCode.NotFound =>
                new InvalidOperationException("找不到发行版或附件。请检查令牌能否读取此仓库，以及是否已发布正式版本。"),
            HttpStatusCode.Unauthorized => new InvalidOperationException("GitHub 访问令牌无效或已过期。"),
            HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests =>
                new InvalidOperationException("GitHub 拒绝了请求。请检查仓库读取权限，或稍后重试。"),
            _ => new HttpRequestException($"GitHub 请求失败（HTTP {(int)response.StatusCode}）。")
        };
    }

    private sealed record GitHubRelease(
        [property: JsonPropertyName("tag_name")] string? Tag,
        string? Name,
        string? Body,
        [property: JsonPropertyName("published_at")] DateTimeOffset? PublishedAt,
        bool Draft,
        bool Prerelease,
        ReleaseAsset[]? Assets);
}

internal sealed record ReleaseAsset(long Id, string? Name, long Size, string? Digest, string? State);
internal sealed record GameRelease(
    string Tag, string? Name, string? Notes, DateTimeOffset? PublishedAt, ReleaseAsset? Asset, string? AssetMessage);
