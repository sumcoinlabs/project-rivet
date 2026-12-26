// Thin scene bootstrapper. FirstFlight.unity still serializes this exact component
// (guid f478d6b30a115478b925aa5574325de9) so Play launches the full game with no missing scripts.
using UnityEngine;

namespace ProjectRivet
{
    public sealed class FirstFlightGame : MonoBehaviour
    {
        public const int SolidLayer = GameManager.SolidLayer;

        public bool IsActive => GameManager.Instance != null && GameManager.Instance.IsActive;
        public bool IsWon => GameManager.Instance != null && GameManager.Instance.IsWon;
        public float FloorY => -3.48f;

        private void Start()
        {
            GameManager.EnsureExists();
        }
    }
}
