using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace AshLauncher.Services;

internal static class GitHubSignIn
{
    private static readonly char[] LineEndings = ['\r', '\n'];

    public static async Task<string> ReadAsync(CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            var accounts = (await RunGitAsync(["credential-manager", "github", "list"], "", timeout.Token))
                .Split(LineEndings, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(value => Regex.IsMatch(value, @"\A[a-zA-Z0-9-]+\z", RegexOptions.CultureInvariant))
                .ToArray();
            if (accounts.Length != 1)
                throw new InvalidOperationException("本机需要恰好一个已登录的 GitHub 账号。也可直接填写访问令牌。");

            var response = await RunGitAsync(["credential-manager", "get"],
                $"protocol=https\nhost=github.com\nusername={accounts[0]}\n\n", timeout.Token);
            const string key = "password=";
            var token = response.Split(LineEndings, StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(line => line.StartsWith(key, StringComparison.Ordinal))?[key.Length..];
            return !string.IsNullOrWhiteSpace(token)
                ? token
                : throw new InvalidOperationException("本机 Git 登录没有可用的 HTTPS 凭据。请填写访问令牌。");
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new TimeoutException("读取本机 GitHub 登录超时。请稍后重试或填写访问令牌。");
        }
    }

    private static async Task<string> RunGitAsync(string[] arguments, string input, CancellationToken cancellation)
    {
        var start = new ProcessStartInfo("git")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        start.Environment["GCM_INTERACTIVE"] = "never";
        start.Environment["GCM_TRACE"] = "0";
        start.Environment["GCM_TRACE_SECRETS"] = "0";
        start.Environment["GIT_TRACE"] = "0";
        start.Environment["GIT_TRACE_CURL"] = "0";

        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Win32Exception)
        {
            throw new InvalidOperationException("找不到本机 Git。请填写 GitHub 访问令牌。");
        }

        try
        {
            var output = process.StandardOutput.ReadToEndAsync(cancellation);
            var errors = process.StandardError.ReadToEndAsync(cancellation);
            if (input.Length > 0)
                await process.StandardInput.WriteAsync(input.AsMemory(), cancellation);
            process.StandardInput.Close();
            await process.WaitForExitAsync(cancellation);
            await errors;
            if (process.ExitCode != 0)
                throw new InvalidOperationException("无法使用本机 Git Credential Manager 的 HTTPS 登录。请填写访问令牌。");
            return await output;
        }
        finally
        {
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                    // It exited while the operation was being canceled.
                }
            }
        }
    }
}
