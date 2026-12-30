using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using AshLauncher.Services;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace AshLauncher;

public sealed partial class MainWindow : Window
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private static readonly IBrush NormalStatus = Brush.Parse("#C3C6CD");
    private static readonly IBrush ErrorStatus = Brush.Parse("#FFC197");

    private readonly ReleaseClient _releases = new(Http);
    private readonly InstallLocations _locations;
    private readonly bool _canInstall = OperatingSystem.IsWindows() &&
        System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture is
            System.Runtime.InteropServices.Architecture.X64 or System.Runtime.InteropServices.Architecture.Arm64;
    private string? _token = Environment.GetEnvironmentVariable("ARK_LAUNCHER_GITHUB_TOKEN")?.Trim();
    private GameRelease? _latest;
    private GameInstall? _installedAtTarget;
    private GameInstall? _installed;
    private CancellationTokenSource? _operation;
    private bool _closeAfterOperation;
    private bool _choosingLocation;
    private bool _useDownloadedGame;

    public MainWindow()
    {
        InitializeComponent();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _locations = new InstallLocations(Path.Combine(local, "AshLauncher"), _releases);
        ReadInstalled();
        UpdateButtons();
        if (_installed is { AssetId: 0 } localGame)
        {
            LatestVersion.Text = "未检查";
            PackageInfo.Text = "本地游戏 · 可离线启动";
            ReleaseNotes.Text = PortableClient.ReadNotes(localGame) ??
                "已检测到同目录的游戏。可直接启动，或点击上方按钮检查发行版。";
            SetStatus("离线就绪。也可以直接运行同目录的 AshLAN.exe。");
        }
        else if (File.Exists(Path.Combine(AppContext.BaseDirectory, GameInstaller.GameExecutable)) ||
                 Directory.Exists(Path.Combine(AppContext.BaseDirectory, "AshLAN_Data")))
        {
            ReleaseNotes.Text = "请将整个游戏压缩包解压到新文件夹，保留 AshLAN.exe、UnityPlayer.dll 和 AshLAN_Data。";
            SetStatus(_installed is null ? "同目录游戏文件不完整，请重新解压。" : "同目录文件不完整，当前使用之前安装的游戏。", true);
        }
        else
        {
            Opened += async (_, _) => await RefreshAsync();
        }
        Closing += OnClosing;
    }

    private async void RefreshClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args) =>
        await RefreshAsync();

    private async void ApplyTokenClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        _token = TokenInput.Text?.Trim();
        TokenInput.Clear();
        await RefreshAsync();
    }

    private async void UseGitClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args) =>
        await RunOperationAsync("正在读取本机 GitHub 登录…", async cancellation =>
        {
            _token = await GitHubSignIn.ReadAsync(cancellation);
            await LoadReleaseAsync(cancellation);
        });

    private Task RefreshAsync() => RunOperationAsync("正在检查 GitHub Releases…", LoadReleaseAsync);

    private async Task LoadReleaseAsync(CancellationToken cancellation)
    {
        ReadInstalled();
        _latest = null;
        LatestVersion.Text = "—";
        PublishedAt.Text = "";
        PackageInfo.Text = "";
        ToolTip.SetTip(PackageInfo, null);
        ReleaseNotes.Text = _installed is { AssetId: 0 } portable
            ? PortableClient.ReadNotes(portable) ?? "本地游戏可离线启动。"
            : "等待发行版信息。";

        var release = await _releases.GetLatestAsync(_token, cancellation);
        _latest = release;
        LatestVersion.Text = release.Tag;
        PublishedAt.Text = release.PublishedAt?.ToLocalTime().ToString("yyyy-MM-dd") ?? "";
        if (release.Asset is { } asset)
        {
            PackageInfo.Text = $"完整 ZIP · {SizeText(asset.Size)}";
            ToolTip.SetTip(PackageInfo, asset.Name);
        }
        ReleaseNotes.Text = string.IsNullOrWhiteSpace(release.Notes)
            ? release.Name ?? "此版本未填写发行说明。"
            : release.Notes;
        SetStatus(release.AssetMessage ?? (_canInstall
            ? "已获取最新正式发行版。"
            : "游戏包适用于可运行 Windows x64 应用的系统。"), release.AssetMessage is not null);
    }

    private async void DownloadClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (_latest is not { Asset: not null } release || !_canInstall || _choosingLocation)
            return;

        await RunOperationAsync("正在准备下载…", async cancellation =>
        {
            var operation = _operation;
            var target = _locations.Target;
            TransferPanel.IsVisible = true;
            UpdateButtons();
            CancelButton.IsEnabled = true;
            TransferProgress.IsIndeterminate = true;
            TransferDetail.Text = "正在连接 GitHub…";
            var progress = new Progress<InstallProgress>(update =>
            {
                if (_operation != operation || cancellation.IsCancellationRequested)
                    return;

                TransferProgress.IsIndeterminate = update.Total <= 0;
                TransferProgress.Value = update.Total > 0 ? 100.0 * update.Bytes / update.Total : 0;
                TransferDetail.Text = update.Total > 0
                    ? $"{update.Stage} · {SizeText(update.Bytes)} / {SizeText(update.Total)}"
                    : update.Stage;
            });
            _installedAtTarget = _installed = await Task.Run(() => target.InstallAsync(release, _token, progress, cancellation),
                cancellation);
            _useDownloadedGame = true;
            SetStatus($"{_installed.Tag} 安装完成，可以启动游戏。原文件夹保持不变。");
        });
    }

    private void CancelClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        CancelButton.IsEnabled = false;
        TransferDetail.Text = "正在取消…";
        _operation?.Cancel();
    }

    private void PlayClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        ReadInstalled();
        UpdateButtons();
        if (_installed is not { } installed)
        {
            SetStatus("本机安装文件不完整，请重新下载游戏。", true);
            return;
        }

        RunShellAction(() =>
        {
            using var process = Process.Start(PortableClient.StartInfo(installed));
            SetStatus($"已启动 {installed.Tag}。");
        });
    }

    private void OpenReleasesClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args) =>
        RunShellAction(() => OpenWithShell(ReleaseClient.ReleasesPage));

    private async void ChangeFolderClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (_choosingLocation || TransferPanel.IsVisible || !StorageProvider.CanPickFolder)
            return;

        _choosingLocation = true;
        UpdateButtons();
        try
        {
            using var suggested = await StorageProvider.TryGetFolderFromPathAsync(_locations.Target.Root);
            var selection = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "选择灰烬交汇的安装位置",
                SuggestedStartLocation = suggested,
                AllowMultiple = false
            });
            if (selection.Count == 0)
                return;

            using var folder = selection[0];
            SelectInstallFolder(folder.TryGetLocalPath()
                ?? throw new InvalidOperationException("请选择文件系统中的目录。"));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.COMException)
        {
            SetStatus($"无法更改安装位置。{error.Message}", true);
        }
        finally
        {
            _choosingLocation = false;
            UpdateButtons();
        }
    }

    private void DefaultFolderClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (!_choosingLocation && !TransferPanel.IsVisible)
            SelectInstallFolder(_locations.DefaultRoot);
    }

    private void SelectInstallFolder(string path) => RunShellAction(() =>
    {
        _locations.Select(path);
        ReadInstalled();
        UpdateButtons();
        SetStatus(_installedAtTarget is null && _installed is not null
            ? "安装位置已保存。之前安装的游戏仍可启动。"
            : "安装位置已保存。");
    });

    private void OpenFolderClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args) =>
        RunShellAction(() =>
        {
            var folder = _installed is { } installed
                ? Path.GetDirectoryName(installed.Executable)!
                : _locations.Target.Root;
            Directory.CreateDirectory(folder);
            OpenWithShell(folder);
        });

    private async Task RunOperationAsync(string message, Func<CancellationToken, Task> work)
    {
        if (_operation is not null)
            return;

        using var operation = new CancellationTokenSource();
        _operation = operation;
        SetStatus(message);
        UpdateButtons();
        try
        {
            await work(operation.Token);
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
            SetStatus("操作已取消。");
        }
        catch (OperationCanceledException)
        {
            SetStatus("连接 GitHub 超时，请重试。", true);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException
            or InvalidDataException or InvalidOperationException or JsonException or TimeoutException
            or FormatException or ArgumentException or OverflowException)
        {
            SetStatus(error.Message, true);
        }
        finally
        {
            _operation = null;
            TransferPanel.IsVisible = false;
            UpdateButtons();
            if (_closeAfterOperation)
                Close();
        }
    }

    private void UpdateButtons()
    {
        var busy = _operation is not null;
        var localCurrent = _installed is { AssetId: 0 } portable && _latest is { } available &&
            Version.TryParse(portable.Tag.TrimStart('v', 'V'), out var current) &&
            Version.TryParse(available.Tag.TrimStart('v', 'V'), out var remote) && remote <= current;
        var hasNewAsset = !localCurrent && _latest?.Asset is { } asset &&
            (_installedAtTarget?.AssetId != asset.Id || _installedAtTarget?.Tag != _latest.Tag);
        LocalVersion.Text = _installed?.Tag ?? "未安装";
        ToolTip.SetTip(LocalVersion, _installed?.Executable);
        InstallPathText.Text = _locations.Target.Root;
        ToolTip.SetTip(InstallPathText, _locations.Target.Root);
        ChangeFolderButton.IsEnabled = !_choosingLocation && !TransferPanel.IsVisible;
        DefaultFolderButton.IsEnabled = ChangeFolderButton.IsEnabled;
        DefaultFolderButton.IsVisible = !_locations.IsDefault;
        DownloadButton.Content = _installed is null ? "下载游戏"
            : _installedAtTarget is null ? "下载到此位置" : "下载完整新版";
        DownloadButton.IsVisible = _installed is null || hasNewAsset;
        DownloadButton.IsEnabled = _canInstall && !busy && !_choosingLocation && hasNewAsset;
        PlayButton.IsVisible = _installed is not null;
        PlayButton.IsEnabled = _canInstall && _installed is not null;
        PlayButton.Classes.Set("primary", _installed is not null);
        DownloadButton.Classes.Set("primary", _installed is null);
        RefreshButton.IsEnabled = !busy;
        ApplyTokenButton.IsEnabled = !busy;
        UseGitButton.IsEnabled = !busy;
    }

    private void ReadInstalled()
    {
        var (atTarget, managed) = _locations.ReadInstalled();
        _installedAtTarget = atTarget;
        _installed = _useDownloadedGame && managed != null
            ? managed : PortableClient.Find(AppContext.BaseDirectory) ?? managed;
    }

    private void OnClosing(object? sender, WindowClosingEventArgs args)
    {
        if (_operation is not { } operation)
            return;

        args.Cancel = true;
        _closeAfterOperation = true;
        operation.Cancel();
    }

    private void RunShellAction(Action open)
    {
        try
        {
            open();
        }
        catch (Exception error) when (error is Win32Exception or IOException or UnauthorizedAccessException
            or InvalidOperationException or ArgumentException or NotSupportedException)
        {
            SetStatus(error.Message, true);
        }
    }

    private void SetStatus(string text, bool error = false)
    {
        StatusText.Text = text;
        StatusText.Foreground = error ? ErrorStatus : NormalStatus;
    }

    private static void OpenWithShell(string path)
    {
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    private static string SizeText(long bytes) => bytes >= 1024L * 1024 * 1024
        ? $"{bytes / (1024.0 * 1024 * 1024):0.00} GiB"
        : $"{bytes / (1024.0 * 1024):0.0} MiB";
}
