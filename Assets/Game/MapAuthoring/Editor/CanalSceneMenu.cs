using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Canel.Game.MapAuthoring.Editor
{
    public static class CanalSceneMenu
    {
        public const string PrototypeScenePath =
            "Assets/Game/Prototype/Prototype.unity";
        public const string MapEditorScenePath =
            "Assets/Game/MapAuthoring/PrototypeMapEditor.unity";

        [MenuItem("Canel/Scenes/Open Prototype Scene", false, 10)]
        static void OpenPrototypeScene()
        {
            OpenScene(PrototypeScenePath);
        }

        [MenuItem("Canel/Scenes/Open Map Editor Scene", false, 11)]
        static void OpenMapEditorScene()
        {
            OpenScene(MapEditorScenePath);
        }

        static void OpenScene(string scene_path)
        {
            if (SceneManager.GetActiveScene().path == scene_path)
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(scene_path, OpenSceneMode.Single);
        }
    }
}
