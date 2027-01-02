#if UNITY_EDITOR_WIN
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

public sealed class TrainingClientBuild : IProcessSceneWithReport
{
    const string Version = "2022.3.62f3c1";
    const string ScenePath = "Assets/LanArena.unity";
    const string KitKey = "AshLan.TrainingClientBuild.Kit";
    const string OutputKey = "AshLan.TrainingClientBuild.Output";
    const string ProcessedKey = "AshLan.TrainingClientBuild.Processed";
    static readonly string[] Plugins = { "PapiV8.dll", "PuertsCore.dll", "ashmatch.dll" };
    static readonly string[] BalanceFiles =
    {
        "Balance/Ash-Balance-V2-Training.html",
        "Balance/Data/AshBalanceData.json",
        "Balance/开始使用.txt"
    };

    public static void Windows()
    {
        if (Application.unityVersion != Version)
            throw new BuildFailedException($"训练版需要 Unity {Version}，当前为 {Application.unityVersion}。");

        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string root = Path.GetFullPath(Path.Combine(project, ".."));
        RequireFile(Path.Combine(project, ScenePath));
        RequirePlugins(Path.Combine(Application.dataPath, "Plugins", "x86_64"), false);
        MatchResources.Sync();

        string id = Guid.NewGuid().ToString("N");
        string stage = Path.Combine(project, "Library", "AshTraining", id);
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        string folder = Path.Combine(project, "Builds", "Windows-Training-" + stamp + "-" + id.Substring(0, 8));
        string output = Path.Combine(folder, "AshTraining.exe");
        if (Directory.Exists(folder) || File.Exists(folder))
            throw new BuildFailedException("训练版输出路径已存在 " + folder);

        // Node creates this GUID directory exclusively and owns cleanup on preparation failure.
        string cleanupFailure = null;
        Prepare(root, id);
        try
        {
            string kit = Path.Combine(stage, "Kit.json");
            RequireFile(kit);
            foreach (string relative in BalanceFiles) RequireFile(Path.Combine(stage, relative));

            BuildPlayer(kit, output);
            RequireFile(output);
            RequireFile(Path.Combine(folder, "UnityPlayer.dll"));
            RequirePlugins(Path.Combine(folder, "AshTraining_Data", "Plugins"), true);

            // The kit itself is serialized into the scene. Publish only the three user-facing files.
            foreach (string relative in BalanceFiles)
            {
                string destination = Path.Combine(folder, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(Path.Combine(stage, relative), destination, false);
                RequireFile(destination);
            }
        }
        finally
        {
            try
            {
                if (Directory.Exists(stage)) Directory.Delete(stage, true);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // Keep the original build error if both the build and cleanup failed.
                cleanupFailure = $"无法清理训练暂存目录 {stage}\n{error.Message}";
                Debug.LogWarning(cleanupFailure);
            }
        }
        if (cleanupFailure != null) throw new BuildFailedException(cleanupFailure);
        Debug.Log("ASH_TRAINING_BUILD_PASS " + folder);
    }

    static void Prepare(string root, string id)
    {
        const string script = "tools/ash-balance/client.cjs";
        RequireFile(Path.Combine(root, script));
        string node = Environment.GetEnvironmentVariable("ASH_TRAINING_NODE");
        if (string.IsNullOrWhiteSpace(node)) node = "node.exe";
        var start = new ProcessStartInfo(node, script + " --prepare " + id)
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        using var process = new Process { StartInfo = start };
        try
        {
            if (!process.Start()) throw new InvalidOperationException("Process.Start returned false.");
        }
        catch (Exception error)
        {
            throw new BuildFailedException($"无法启动 {node}，请检查 ASH_TRAINING_NODE。工作目录 {root}\n{error.Message}");
        }

        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        string log = stdout.GetAwaiter().GetResult();
        string errors = stderr.GetAwaiter().GetResult();
        if (process.ExitCode != 0)
            throw new BuildFailedException($"训练数据生成失败（{process.ExitCode}） {Path.Combine(root, script)}\n{errors}\n{log}");
    }

    static void BuildPlayer(string kit, string output)
    {
        string originalName = PlayerSettings.productName;
        var originalMode = PlayerSettings.fullScreenMode;
        bool originalNative = PlayerSettings.defaultIsNativeResolution;
        bool originalResizable = PlayerSettings.resizableWindow;
        int originalWidth = PlayerSettings.defaultScreenWidth;
        int originalHeight = PlayerSettings.defaultScreenHeight;
        try
        {
            PlayerSettings.productName = "灰烬交汇 独立训练版";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            SessionState.SetString(KitKey, kit);
            SessionState.SetString(OutputKey, output);
            SessionState.SetBool(ProcessedKey, false);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                extraScriptingDefines = new[] { "ASH_BALANCE_TRAINING" },
                options = BuildOptions.CleanBuildCache
            });
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"训练版构建失败 {report?.summary.result}，请检查 Editor.log 和 {output}");
            if (!SessionState.GetBool(ProcessedKey, false))
                throw new BuildFailedException($"训练数据未嵌入 {ScenePath}，输出路径 {output}");
        }
        finally
        {
            SessionState.EraseString(KitKey);
            SessionState.EraseString(OutputKey);
            SessionState.EraseBool(ProcessedKey);
            PlayerSettings.productName = originalName;
            PlayerSettings.fullScreenMode = originalMode;
            PlayerSettings.defaultIsNativeResolution = originalNative;
            PlayerSettings.defaultScreenWidth = originalWidth;
            PlayerSettings.defaultScreenHeight = originalHeight;
            PlayerSettings.resizableWindow = originalResizable;
            AssetDatabase.SaveAssets();
        }
    }

    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || report.summary.platform != BuildTarget.StandaloneWindows64 || scene.path != ScenePath) return;
        string expected = SessionState.GetString(OutputKey, "");
        string actual = report.summary.outputPath;
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(actual) ||
            !string.Equals(Path.GetFullPath(actual), expected, StringComparison.OrdinalIgnoreCase)) return;

        // Modify only the temporary scene supplied by the player build, never the open editor scene.
        string kit = SessionState.GetString(KitKey, "");
        RequireFile(kit);
        foreach (var root in scene.GetRootGameObjects())
        {
            if (!root.activeInHierarchy || !root.GetComponent<AshLan.LanClient>()) continue;
            try
            {
                root.AddComponent<AshLan.TrainingKit>().Install(File.ReadAllText(kit, new UTF8Encoding(false, true)));
            }
            catch (Exception error)
            {
                throw new BuildFailedException($"无法嵌入训练数据 {kit}\n{error.Message}");
            }
            SessionState.SetBool(ProcessedKey, true);
            return;
        }
        throw new BuildFailedException("找不到启用的 LanClient 根对象 " + ScenePath);
    }

    static void RequireFile(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path) || new FileInfo(path).Length == 0)
            throw new BuildFailedException("训练版所需文件缺失或为空 " + path);
    }

    static void RequirePlugins(string folder, bool recursive)
    {
        var missing = new List<string>();
        foreach (string dll in Plugins)
        {
            bool found = false;
            if (Directory.Exists(folder))
            {
                var scope = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                foreach (string file in Directory.EnumerateFiles(folder, dll, scope))
                    if (new FileInfo(file).Length > 0) { found = true; break; }
            }
            if (!found) missing.Add(dll);
        }
        if (missing.Count > 0)
            throw new BuildFailedException($"缺少 Windows x64 插件 {string.Join("、", missing)}，请检查 {folder}");
    }
}
#endif
