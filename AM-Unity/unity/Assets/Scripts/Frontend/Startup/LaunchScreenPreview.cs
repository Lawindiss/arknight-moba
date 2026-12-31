#if UNITY_EDITOR
using AshLan;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// The Game view normally shows the authored battlefield while MonoBehaviours are stopped.
// Draw the launch artwork there without running client initialization or editing the scene.
[ExecuteAlways]
public sealed class LaunchScreenPreview : MonoBehaviour
{
    const string ArenaScene = "Assets/LanArena.unity";
    LanClient client;
    Font previewFont;

    [InitializeOnLoadMethod]
    static void Initialize()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += CreatePreview;
        EditorApplication.playModeStateChanged += state => {
            if (state == PlayModeStateChange.ExitingEditMode)
                foreach (var view in Resources.FindObjectsOfTypeAll<LaunchScreenPreview>())
                    DestroyImmediate(view.gameObject);
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += CreatePreview;
        };
        UnityEditor.SceneManagement.EditorSceneManager.activeSceneChangedInEditMode += (a,b) =>
            EditorApplication.delayCall += CreatePreview;
    }

    static void CreatePreview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ArenaScene ||
            Resources.FindObjectsOfTypeAll<LaunchScreenPreview>().Length != 0) return;
        var root = new GameObject("Launch screen preview") { hideFlags = HideFlags.HideAndDontSave };
        root.AddComponent<LaunchScreenPreview>();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    void OnGUI()
    {
        if (Application.isPlaying || SceneManager.GetActiveScene().path != ArenaScene) return;
        if (client == null) client = FindObjectOfType<LanClient>();
        if (client == null) return;
        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 800f, Screen.height / 480f), .5f, 2.5f);
        var matrix = GUI.matrix;
        var font = GUI.skin.font;
        if (previewFont == null)
            previewFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Noto Sans CJK SC", "Arial" }, 16);
        if (previewFont != null) GUI.skin.font = previewFont;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        client.DrawEditorLaunchPreview(Screen.width / scale, Screen.height / scale);
        GUI.matrix = matrix;
        GUI.skin.font = font;
    }

    void OnDestroy()
    {
        if (client != null && !Application.isPlaying) client.ReleasePreviewFades();
        if (previewFont != null) DestroyImmediate(previewFont);
    }

    [MenuItem("LAN/Play training once")]
    static void PlayTraining()
    {
        SessionState.SetBool("AshLan.PlayTrainingOnce", true);
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("LAN/Play training once", true)]
    static bool CanPlayTraining() =>
        !EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().path == ArenaScene;
}

#endif
