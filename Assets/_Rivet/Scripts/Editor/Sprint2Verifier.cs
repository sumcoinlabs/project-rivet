// Edit-mode smoke test: scene still hosts the FirstFlightGame bootstrapper.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectRivet.Editor
{
    public static class Sprint2Verifier
    {
        public static void Verify()
        {
            const string scene = "Assets/_Rivet/Scenes/FirstFlight.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                throw new Exception("First Flight scene missing: " + scene);
            EditorSceneManager.OpenScene(scene);
            FirstFlightGame game = UnityEngine.Object.FindFirstObjectByType<FirstFlightGame>();
            if (game == null)
                throw new Exception("No FirstFlightGame manager found in saved scene.");
            if (typeof(WingoController).GetMethod("Setup") == null)
                throw new Exception("Expected WingoController API missing.");
            if (typeof(GameManager).GetMethod("EnsureExists") == null)
                throw new Exception("GameManager bootstrap missing.");
            Debug.Log("PROJECT RIVET FLAP N CHARGE SMOKE TEST PASS — scene opens and modular C# systems compile.");
        }
    }
}
