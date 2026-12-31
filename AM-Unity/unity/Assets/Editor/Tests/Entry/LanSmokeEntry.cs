using UnityEditor;
using UnityEditor.SceneManagement;

public static class LanSmokeEntry
{
    public static void Play()
    {
        EditorSceneManager.OpenScene("Assets/LanArena.unity");
        EditorApplication.EnterPlaymode();
    }
}
