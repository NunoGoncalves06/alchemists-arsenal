#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AlchemistsArsenal.EditorTools
{
    /// <summary>
    /// Unity opens an empty "Untitled" scene when it has no last scene on record (a fresh
    /// clone, or after a command-line build), and Play there shows only the blue default
    /// camera. Once per editor session, swap that empty scene for the boot scene.
    /// </summary>
    [InitializeOnLoad]
    internal static class OpenBootScene
    {
        private const string DoneKey = "AA_OpenBootSceneDone";

        static OpenBootScene()
        {
            if (Application.isBatchMode || SessionState.GetBool(DoneKey, false)) return;
            EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(DoneKey, true);

            Scene scene = SceneManager.GetActiveScene();
            // A named or edited scene is somebody's work: leave it alone.
            if (SceneManager.sceneCount != 1 || scene.path != "" || scene.isDirty) return;
            EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
        }
    }
}
#endif
