using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 让编辑器点 Play 时总是从主菜单场景启动，而不是当前打开的场景。
/// 打包后的启动场景由 Build Settings 的第一个场景决定，已经是 MainMenu。
/// </summary>
[InitializeOnLoad]
public static class PlayModeStartSceneSetter
{
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

    static PlayModeStartSceneSetter()
    {
        ApplyMenuAsStartScene();
    }

    [MenuItem("Tools/Set MainMenu As Play Mode Start Scene")]
    public static void ApplyMenuAsStartScene()
    {
        SceneAsset menuScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath);
        if (menuScene == null)
        {
            Debug.LogError("找不到主菜单场景：" + MenuScenePath);
            return;
        }

        if (EditorSceneManager.playModeStartScene != menuScene)
        {
            EditorSceneManager.playModeStartScene = menuScene;
            Debug.Log("Play 模式启动场景已设置为：" + MenuScenePath);
        }
    }
}
