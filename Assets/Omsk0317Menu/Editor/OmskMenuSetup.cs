using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Omsk0317.Editor
{
    internal static class OmskMenuSetup
    {
        private const string Tool = "Tools/Omsk 03-17/Connect Game Scene";
        private const string MenuFile = "Omsk0317_MainMenu.unity";
        private const string MenuPath = "Assets/Omsk0317Menu/Scenes/" + MenuFile;

        [MenuItem(Tool)]
        private static void ConnectGameScene()
        {
            string menu = FindMenuPath();
            if (string.IsNullOrEmpty(menu))
            {
                Debug.LogError("Омск, 03:17. Не найдена сцена Omsk0317_MainMenu.");
                return;
            }

            string level = Selection.activeObject is SceneAsset
                ? AssetDatabase.GetAssetPath(Selection.activeObject)
                : SceneManager.GetActiveScene().path;
            if (string.IsNullOrEmpty(level) || level == menu)
            {
                level = EditorBuildSettings.scenes
                    .FirstOrDefault(s => s.enabled && s.path != menu)?.path;
            }

            if (string.IsNullOrEmpty(level) || AssetDatabase.LoadAssetAtPath<SceneAsset>(level) == null)
            {
                EditorUtility.DisplayDialog("Омск, 03:17",
                    "Выдели сохранённую сцену карты в окне Project и снова запусти Connect Game Scene.", "OK");
                return;
            }

            var startScenes = new[]
            {
                new EditorBuildSettingsScene(menu, true),
                new EditorBuildSettingsScene(level, true)
            };
            EditorBuildSettings.scenes = startScenes.Concat(EditorBuildSettings.scenes
                .Where(s => s.path != menu && s.path != level)).ToArray();
            Debug.Log("Омск, 03:17. Меню открывается первым. Кнопка «Играть» загружает " + level);
        }

        [MenuItem(Tool, true)]
        private static bool CanConnect() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static string FindMenuPath()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath) != null)
                return MenuPath;

            return AssetDatabase.FindAssets("Omsk0317_MainMenu t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(path => path.EndsWith("/" + MenuFile, System.StringComparison.Ordinal));
        }
    }
}
