// Clean single-sprite EV visuals at native aspect ratio, untinted.
// Wheels are part of the sprite; flapping shows crisp air streaks instead of overlay doors.
using UnityEngine;

namespace ProjectRivet
{
    public sealed class CarRig
    {
        public Transform Root;
        public Transform DoorLeft;
        public Transform DoorRight;
        public Transform WheelFront;
        public Transform WheelRear;
        public Transform BodyVisual;
        public SpriteRenderer Headlight;
        public SpriteRenderer Taillight;
        public SpriteRenderer[] Streaks;
        public float FlapPulse;
    }

    public static class CarVisualBuilder
    {
        public static CarRig Build(Transform parent, CarStats stats, System.Func<string, Sprite> artwork)
        {
            var rig = new CarRig { Root = parent };
            Sprite sprite = artwork(stats.BodySprite);
            GameObject body = SpriteNative(parent, "EV body", sprite, new Vector3(0f, 0.02f, 0f), 1.9f, 20);
            rig.BodyVisual = body.transform;

            rig.Streaks = new SpriteRenderer[3];
            for (int i = 0; i < rig.Streaks.Length; i++)
            {
                GameObject go = new GameObject("Air streak " + i);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(-0.55f + i * 0.5f, -0.42f - i * 0.05f, 0.01f);
                go.transform.localScale = new Vector3(0.42f - i * 0.06f, 0.035f, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = WhiteSprite();
                sr.color = new Color(1f, 1f, 1f, 0f);
                sr.sortingOrder = 19;
                rig.Streaks[i] = sr;
            }
            return rig;
        }

        public static void AnimateDoors(CarRig rig, bool flapping, float time)
        {
            if (rig == null || rig.Streaks == null) return;
            rig.FlapPulse = Mathf.MoveTowards(rig.FlapPulse, flapping ? 1f : 0f, Time.deltaTime * (flapping ? 14f : 5f));
            for (int i = 0; i < rig.Streaks.Length; i++)
            {
                SpriteRenderer sr = rig.Streaks[i];
                if (sr == null) continue;
                Color c = sr.color;
                c.a = 0.75f * rig.FlapPulse * (1f - i * 0.18f);
                sr.color = c;
                Vector3 p = sr.transform.localPosition;
                p.y -= Time.deltaTime * 0.9f * rig.FlapPulse;
                if (!flapping && rig.FlapPulse <= 0.01f) p.y = -0.42f - i * 0.05f;
                sr.transform.localPosition = p;
            }
        }

        public static void SpinWheels(CarRig rig, float speed)
        {
        }

        public static void PulseLights(CarRig rig, bool charging)
        {
        }

        private static GameObject SpriteNative(Transform parent, string name, Sprite sprite, Vector3 local,
            float targetWidth, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.sortingOrder = order;
            if (sprite != null)
            {
                // Fit the visible vehicle to targetWidth using the sprite's native aspect ratio.
                float nativeW = Mathf.Max(0.001f, sprite.bounds.size.x);
                float scale = targetWidth / nativeW;
                go.transform.localScale = new Vector3(scale, scale, 1f);
            }
            return go;
        }

        private static Sprite whiteSprite;
        private static Sprite WhiteSprite()
        {
            if (whiteSprite != null) return whiteSprite;
            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            Color[] px = new Color[64];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
            return whiteSprite;
        }
    }
}
