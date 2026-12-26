// One-shot: opens FirstFlight and enters Play mode the next time the editor loads, then removes itself.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectRivet.Editor
{
    [InitializeOnLoad]
    public static class RivetAutoPlay
    {
        private const string Flag = "Library/RivetAutoPlay.flag";

        static RivetAutoPlay()
        {
            if (!File.Exists(Flag)) return;
            EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Run;
                return;
            }
            try { File.Delete(Flag); } catch { }
            if (EditorApplication.isPlaying) return;
            EditorSceneManager.OpenScene("Assets/_Rivet/Scenes/FirstFlight.unity");
            EditorApplication.isPlaying = true;
            Debug.Log("RIVET_AUTOPLAY: FirstFlight entered Play mode");
        }
    }
}
