// Builds original layered EV visuals: body sprite, alloy wheels, LED glow, articulated falcon doors.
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
    }

    public static class CarVisualBuilder
    {
        public static CarRig Build(Transform parent, CarStats stats, System.Func<string, Sprite> artwork)
        {
            var rig = new CarRig { Root = parent };

            GameObject body = SpriteChild(parent, "EV body", artwork(stats.BodySprite),
                new Vector3(0f, 0.06f, 0f), 1.72f, 0.86f, 20);
            rig.BodyVisual = body.transform;

            rig.WheelRear = Wheel(parent, artwork("car_wheel"), new Vector3(-0.44f, -0.22f, -0.01f), 22);
            rig.WheelFront = Wheel(parent, artwork("car_wheel"), new Vector3(0.46f, -0.22f, -0.01f), 22);

            rig.DoorLeft = Door(parent, artwork(stats.DoorSprite), new Vector3(-0.18f, 0.28f, -0.02f), 24, false);
            rig.DoorRight = Door(parent, artwork(stats.DoorSprite), new Vector3(0.16f, 0.30f, -0.03f), 23, true);

            rig.Headlight = LightBlob(parent, "LED headlight", new Vector3(0.68f, -0.02f, -0.04f),
                new Color(0.55f, 0.95f, 1f, 0.95f), 26);
            rig.Taillight = LightBlob(parent, "LED taillight", new Vector3(-0.70f, -0.02f, -0.04f),
                new Color(1f, 0.18f, 0.16f, 0.9f), 26);

            TryAttachMetallicAccent(parent, stats);
            return rig;
        }

        public static void AnimateDoors(CarRig rig, bool flapping, float time)
        {
            if (rig == null || rig.DoorLeft == null) return;
            float beat = flapping ? Mathf.Sin(time * 20f) * 10f : 0f;
            float open = flapping ? 72f : 0f;
            rig.DoorLeft.localRotation = Quaternion.Slerp(rig.DoorLeft.localRotation,
                Quaternion.Euler(0f, 0f, open + beat), Time.deltaTime * 16f);
            rig.DoorRight.localRotation = Quaternion.Slerp(rig.DoorRight.localRotation,
                Quaternion.Euler(0f, 0f, -(open + beat)), Time.deltaTime * 16f);
        }

        public static void SpinWheels(CarRig rig, float speed)
        {
            if (rig == null) return;
            float deg = -speed * 220f * Time.deltaTime;
            if (rig.WheelFront != null) rig.WheelFront.Rotate(0f, 0f, deg);
            if (rig.WheelRear != null) rig.WheelRear.Rotate(0f, 0f, deg);
        }

        public static void PulseLights(CarRig rig, bool charging)
        {
            if (rig == null) return;
            float pulse = 0.65f + Mathf.Sin(Time.time * (charging ? 14f : 4f)) * 0.35f;
            if (rig.Headlight != null)
            {
                Color c = rig.Headlight.color;
                c.a = pulse;
                rig.Headlight.color = c;
            }
            if (rig.Taillight != null)
            {
                Color c = rig.Taillight.color;
                c.a = charging ? pulse : 0.75f;
                rig.Taillight.color = c;
            }
        }

        private static Transform Door(Transform parent, Sprite sprite, Vector3 hinge, int order, bool right)
        {
            GameObject pivot = new GameObject(right ? "Falcon door R hinge" : "Falcon door L hinge");
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = hinge;
            GameObject panel = SpriteChild(pivot.transform, "Falcon door panel", sprite,
                new Vector3(right ? 0.20f : 0.18f, 0.04f, 0f), 0.58f, 0.30f, order);
            panel.transform.localRotation = Quaternion.Euler(0f, right ? 180f : 0f, 0f);
            return pivot.transform;
        }

        private static Transform Wheel(Transform parent, Sprite sprite, Vector3 local, int order)
        {
            GameObject go = SpriteChild(parent, "Alloy wheel", sprite, local, 0.34f, 0.34f, order);
            return go.transform;
        }

        private static SpriteRenderer LightBlob(Transform parent, string name, Vector3 local, Color color, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = new Vector3(0.18f, 0.10f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WhiteSprite();
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private static GameObject SpriteChild(Transform parent, string name, Sprite sprite, Vector3 local,
            float width, float height, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (sprite != null)
            {
                Vector2 size = sprite.bounds.size;
                go.transform.localScale = new Vector3(width / Mathf.Max(0.001f, size.x),
                    height / Mathf.Max(0.001f, size.y), 1f);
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

        private static void TryAttachMetallicAccent(Transform parent, CarStats stats)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (lit == null) return;
            GameObject accent = GameObject.CreatePrimitive(PrimitiveType.Cube);
            accent.name = "Metallic belt accent";
            Object.Destroy(accent.GetComponent<Collider>());
            accent.transform.SetParent(parent, false);
            accent.transform.localPosition = new Vector3(0f, -0.08f, 0.12f);
            accent.transform.localScale = new Vector3(1.15f, 0.04f, 0.08f);
            MeshRenderer renderer = accent.GetComponent<MeshRenderer>();
            Material mat = new Material(lit);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", stats.Tint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.82f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.78f);
            renderer.sharedMaterial = mat;
        }
    }
}
