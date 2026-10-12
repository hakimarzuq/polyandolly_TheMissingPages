using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    public static class SceneSwitcherTool
    {
        private const string CharacterSelectScenePath = "Assets/Scenes/CharacterSelectScene.unity";
        private const string GameplayScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Poly & Olly/Play From Character Select Scene %&p", priority = 0)]
        public static void PlayFromCharacterSelect()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(CharacterSelectScenePath);
                EditorApplication.isPlaying = true;
            }
        }

        [MenuItem("Poly & Olly/Open Character Select Scene", priority = 10)]
        public static void OpenCharacterSelectScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(CharacterSelectScenePath);
            }
        }

        [MenuItem("Poly & Olly/Open Gameplay Scene (SampleScene)", priority = 11)]
        public static void OpenGameplayScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(GameplayScenePath);
            }
        }
    }
}
