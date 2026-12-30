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
        MovementInputSmoke.Run();
        SanctuaryReplaySmoke.Verify();
        UnityRoomSmoke.Verify();
        UnityRoomSmoke.VerifyFiveVsFive();
        UnityRoomSmoke.VerifyResilience();
    }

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
            PlayerSettings.bundleVersion="2.5.5-unity.mig"+PreviewNumber;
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
        const string version="2.5.10";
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
    public static void Android()
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "org.ashcrossroads.lanprototype");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        Build(BuildTarget.Android, "Builds/Android/AshLAN.apk");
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
        Debug.Log($"ASH_BUILD_PASS target={target} bytes={report.summary.totalSize}");
    }
}
