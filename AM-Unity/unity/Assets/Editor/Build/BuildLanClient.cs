using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildLanClient
{
    const string PreviewNumber = "33";
    const string ScenePath = "Assets/LanArena.unity";

    public static void VerifiedWindows()
    {
        VerifyClient();
        if (Application.isBatchMode)
        {
            ClientRegression.Verify();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-skillFixtures") >= 0)
                SkillEffectsSmoke.Run();
        }
        Windows();
    }

    public static void VerifyClient()
    {
        // Sync first even when invoked before InitializeOnLoad's delayCall.
        MatchResources.Sync();
        OperatorMotionSmoke.Verify();
        Debug.Log(AshLan.BattleAudioSmoke.Verify());
        Debug.Log("MOBILE_INPUT_PASS " + AshLan.MobileBattleInputSmoke.Verify());
#if UNITY_EDITOR_WIN
        AshLan.GoldHudSmoke27.Run();
#endif
        EmbeddedMatchSmoke.Verify();
        DeploymentSmoke.Verify();
        MovementInputSmoke.Run();
        SanctuaryReplaySmoke.Verify();
        UnityRoomSmoke.Verify();
        UnityRoomSmoke.VerifyFiveVsFive();
        UnityRoomSmoke.VerifyResilience();
    }

    // Keep the installed LAN builds available during cross-network tests.
    public static void InternetWindows()=>Build(BuildTarget.StandaloneWindows64,"Builds/Windows-Relay/AshLAN.exe");
    public static void FiveWindows()=>Build(BuildTarget.StandaloneWindows64,"Builds/Windows-5v5/AshLAN.exe");
    public static void LobbyAndroid()=>BuildRelayAndroid("Builds/Android-Lobby/AshLAN.apk");
    public static void FiveAndroid()=>BuildRelayAndroid("Builds/Android-5v5/AshLAN.apk");
    public static void InternetAndroid()=>BuildRelayAndroid("Builds/Android-Relay/AshLAN.apk");

    // The public endpoint is intentionally untracked. A clean checkout must not
    // silently produce an ordinary, capacity-limited package for a ten-player test.
    public static void TenWindows()
    {
        RequireDomesticRelay();
        FiveWindows();
        PackageRoomHost("Builds/Windows-5v5");
    }

    // Package exactly two executables. Never copy the user's RoomRelay folder.
    static void PackageRoomHost(string output)
    {
#if UNITY_EDITOR_WIN
        var folder=System.IO.Path.GetFullPath(System.IO.Path.Combine(output,"RoomRelay"));
        var source=System.IO.Path.GetFullPath("../tools/room-relay");
        var compiler=System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Windows),
            @"Microsoft.NET\Framework64\v4.0.30319\csc.exe");
        var client=System.IO.Path.Combine(source,"RoomRelay","frpc.exe");
        if(!System.IO.File.Exists(client))
            client=System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                "AMUnity","RoomRelay","frpc.exe");
        System.IO.Directory.CreateDirectory(folder);
        string exe=System.IO.Path.Combine(folder,"AshRoomHost.exe");
        using(var csc=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(compiler,
            "/nologo /codepage:65001 /target:exe /main:AshRoomHost /r:System.Web.Extensions.dll /out:\""+exe+
            "\" AshRoomHost.cs SakuraRoomHost.cs"){WorkingDirectory=source,UseShellExecute=false,CreateNoWindow=true}))
        {
            csc.WaitForExit();
            if(csc.ExitCode!=0)throw new UnityEditor.Build.BuildFailedException("Failed to compile AshRoomHost");
        }
        using(var sha=System.Security.Cryptography.SHA256.Create())
        using(var input=System.IO.File.OpenRead(client))
            if(System.BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")!=
                "64234A5178AF28DF1A91D416D5CD26012447EB74D0856D06FEBFB1C8606B0B5F")
                throw new UnityEditor.Build.BuildFailedException("Unexpected frpc version");
        System.IO.File.Copy(client,System.IO.Path.Combine(folder,"frpc.exe"),true);
        Debug.Log("ASH_ROOM_HOST_PACKAGED");
#else
        throw new UnityEditor.Build.BuildFailedException("Use a Windows editor to package the Windows room host.");
#endif
    }
    public static void TenAndroid() { RequireDomesticRelay(); FiveAndroid(); }

    static void RequireDomesticRelay()
    {
        if(!AshLan.NativeRoom.DomesticEndpointConfigured)
            throw new UnityEditor.Build.BuildFailedException("Missing or invalid public endpoint in Assets/Resources/AMRelay.txt");
        Debug.Log("ASH_DOMESTIC_RELAY_CONFIGURED");
    }

    static void BuildRelayAndroid(string output)
    {
        int original=PlayerSettings.Android.bundleVersionCode;
        try
        {
            PlayerSettings.Android.bundleVersionCode=System.Math.Max(9,original);
            AndroidBuild(output);
        }
        finally {PlayerSettings.Android.bundleVersionCode=original;}
    }

#if UNITY_EDITOR_WIN
    [MenuItem("LAN/Ash Balance/构建独立训练版 Windows")]
    public static void TrainingWindows() => TrainingClientBuild.Windows();
#endif

    [MenuItem("LAN/Build Windows client")]
    public static void Windows()
    {
        bool playtest=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-isolatedPlaytest")>=0;
        if(!playtest){Build(BuildTarget.StandaloneWindows64,"Builds/Windows/AshLAN.exe");return;}
        var originalName=PlayerSettings.productName;
        var originalVersion=PlayerSettings.bundleVersion;
        var timing=PlayerSettings.enableFrameTimingStats;
        try
        {
            MatchResources.Sync();
            PlayerSettings.enableFrameTimingStats=true;
            PlayerSettings.bundleVersion="2.5.10-unity.mig"+PreviewNumber;
            var folder=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-versionedPlaytest")>=0
                ? "Builds/Windows-Playtest-"+PreviewNumber : "Builds/Windows-Playtest";
            // Only the isolated Windows preview can use a caller-provided, empty build directory.
            var custom=System.Environment.GetEnvironmentVariable("ASH_PC_PREVIEW_DIR");
            if(!string.IsNullOrEmpty(custom))
            {
                if(!System.IO.Path.IsPathRooted(custom) || !System.IO.Directory.Exists(custom)
                    || System.IO.Directory.GetFileSystemEntries(custom).Length!=0)
                    throw new System.IO.IOException("Expected an empty absolute preview directory: "+custom);
                folder=System.IO.Path.GetFullPath(custom);
            }
            Build(BuildTarget.StandaloneWindows64,folder+"/AshLAN.exe",true);
        }
        finally
        {
            PlayerSettings.productName=originalName;
            PlayerSettings.enableFrameTimingStats=timing;
            PlayerSettings.bundleVersion=originalVersion;
            AssetDatabase.SaveAssets();
        }
    }

    // A standalone, versioned PC distribution must not inherit a migration or test stamp.
    public static void OfflineWindows()
    {
        var args=System.Environment.GetCommandLineArgs();
        foreach(string conflicting in new[]{"-ashRevision", "-isolatedPlaytest", "-versionedPlaytest"})
            if(System.Array.IndexOf(args,conflicting)>=0)
                throw new System.ArgumentException("Unexpected preview option "+conflicting);
        const string version="0.5.13";
        const string folder="Builds/Windows-Offline-"+version;
        if(System.IO.Directory.Exists(folder))
            throw new System.IO.IOException("Output already exists: "+folder);
        var originalName=PlayerSettings.productName;
        var originalVersion=PlayerSettings.bundleVersion;
        var originalTiming=PlayerSettings.enableFrameTimingStats;
        try
        {
            MatchResources.Sync();
            PlayerSettings.productName="灰烬交汇";
            PlayerSettings.bundleVersion=version;
            PlayerSettings.enableFrameTimingStats=true;
            Build(BuildTarget.StandaloneWindows64,folder+"/AshLAN.exe");
            Debug.Log($"ASH_PC_LOCAL_RELEASE version={version} product={PlayerSettings.productName}");
        }
        finally
        {
            PlayerSettings.productName=originalName;
            PlayerSettings.bundleVersion=originalVersion;
            PlayerSettings.enableFrameTimingStats=originalTiming;
            AssetDatabase.SaveAssets();
        }
    }

    [MenuItem("LAN/Build Android client")]
    public static void Android()=>AndroidBuild("Builds/Android/AshLAN.apk");

    static void AndroidBuild(string output)
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "cn.prts.arknightmoba.unity");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        Build(BuildTarget.Android, output);
    }

    static void Build(BuildTarget target, string output, bool migrationPreview=false)
    {
        var args=System.Environment.GetCommandLineArgs();
        int marker=System.Array.IndexOf(args,"-ashRevision");
        if(marker>=0 && !migrationPreview)
        {
            if(marker+1>=args.Length || !System.Text.RegularExpressions.Regex.IsMatch(args[marker+1],"^[a-f0-9]{40}$"))
                throw new System.ArgumentException("Expected the full source commit after -ashRevision");
            PlayerSettings.bundleVersion="1.9.7-dev."+args[marker+1].Substring(0,12);
            if(target==BuildTarget.Android)
            {
                // Previous test APK used code 1. Never read a private signing key
                // from the editor profile for these local test packages.
                PlayerSettings.Android.useCustomKeystore=false;
                PlayerSettings.Android.bundleVersionCode=2;
                EditorUserBuildSettings.buildAppBundle=false;
            }
            Debug.Log($"ASH_BUILD source={args[marker+1]} version={PlayerSettings.bundleVersion} target={target}");
        }
        if (!System.IO.File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        PlayerSettings.productName = migrationPreview ? "灰烬交汇 Unity 移植预览 "+PreviewNumber : "灰烬交汇";
        PlayerSettings.defaultScreenWidth = 960;
        PlayerSettings.defaultScreenHeight = 640;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, output, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception(target + " build " + report.summary.result);
        if (target == BuildTarget.StandaloneWindows64)
            WriteDx12Launcher(output);
        Debug.Log($"ASH_BUILD_PASS target={target} bytes={report.summary.totalSize}");
    }

    // Keep the usual renderer available on older PCs. The alternate entry
    // point travels with the player and only affects the process it starts.
    static void WriteDx12Launcher(string output)
    {
        var folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(output));
        const string script = "@echo off\r\nsetlocal DisableDelayedExpansion\r\n" +
            "start \"\" /D \"%~dp0.\" \"%~dp0AshLAN.exe\" -force-d3d12\r\n";
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "AshLAN-DX12.cmd"),
            script, System.Text.Encoding.ASCII);
    }
}
