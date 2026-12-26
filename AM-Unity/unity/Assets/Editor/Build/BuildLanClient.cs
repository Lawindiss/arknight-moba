using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildLanClient
{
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
        EmbeddedMatchSmoke.Verify();
        MovementInputSmoke.Run();
        SanctuaryReplaySmoke.Verify();
        UnityRoomSmoke.Verify();
        UnityRoomSmoke.VerifyFiveVsFive();
        UnityRoomSmoke.VerifyResilience();
    }

    // Keep the installed LAN builds available during cross-network tests.
    public static void InternetWindows()=>Build(BuildTarget.StandaloneWindows64,"Builds/Windows-Relay/AshLAN.exe");
    public static void FiveWindows()=>Build(BuildTarget.StandaloneWindows64,"Builds/Windows-5v5/AshLAN.exe");
    public static void FiveAndroid()=>BuildRelayAndroid("Builds/Android-5v5/AshLAN.apk");
    public static void InternetAndroid()=>BuildRelayAndroid("Builds/Android-Relay/AshLAN.apk");

    static void BuildRelayAndroid(string output)
    {
        int original=PlayerSettings.Android.bundleVersionCode;
        try
        {
            PlayerSettings.Android.bundleVersionCode=System.Math.Max(5,original);
            AndroidBuild(output);
        }
        finally {PlayerSettings.Android.bundleVersionCode=original;}
    }

    [MenuItem("LAN/Build Windows client")]
    public static void Windows()
    {
        bool playtest=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-isolatedPlaytest")>=0;
        Build(BuildTarget.StandaloneWindows64, playtest?"Builds/Windows-Playtest/AshLAN.exe":"Builds/Windows/AshLAN.exe");
    }

    [MenuItem("LAN/Build Android client")]
    public static void Android()=>AndroidBuild("Builds/Android/AshLAN.apk");

    static void AndroidBuild(string output)
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "org.ashcrossroads.lanprototype");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        Build(BuildTarget.Android, output);
    }

    static void Build(BuildTarget target, string output)
    {
        var args=System.Environment.GetCommandLineArgs();
        int marker=System.Array.IndexOf(args,"-ashRevision");
        if(marker>=0)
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
        PlayerSettings.productName = "灰烬交汇";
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
