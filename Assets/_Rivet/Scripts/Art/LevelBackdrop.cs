// Procedural, full-bleed, per-level parallax backgrounds. Generated at runtime (no texture downloads).
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRivet
{
    public sealed class LevelBackdrop : MonoBehaviour
    {
        private Camera cam;
        private readonly List<Transform> layers = new List<Transform>();
        private readonly List<float> factors = new List<float>();
        private readonly List<Material> mats = new List<Material>();
        private Vector3 origin;
        private float coverW, coverH;
        private Color skyHaze = Color.white;

        private struct Theme
        {
            public Color SkyTop, SkyBottom, Far, Near, Ground, Orb;
            public bool Night, Stars, Moon, Clouds, Ocean;
        }

        public static void Create(LevelRuntime runtime, LevelDefinition level, Camera camera)
        {
            GameObject go = new GameObject("Level backdrop");
            LevelBackdrop bd = go.AddComponent<LevelBackdrop>();
            bd.Build(level.Index, camera);
            runtime.Objects.Add(go);
        }

        private static Color H(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }

        private static Theme ThemeFor(int i)
        {
            switch (i)
            {
                case 1: return new Theme { SkyTop = H("05081A"), SkyBottom = H("2A1B4E"), Far = H("141A33"), Near = H("0B0E1F"), Ground = H("070912"), Orb = H("E8ECFF"), Night = true, Stars = true, Moon = true };
                case 2: return new Theme { SkyTop = H("3E7CC4"), SkyBottom = H("F2C48A"), Far = H("B4573A"), Near = H("8A3E28"), Ground = H("6E3120"), Orb = H("FFF1C9"), Clouds = true };
                case 3: return new Theme { SkyTop = H("5E9BD6"), SkyBottom = H("E6F1FA"), Far = H("A9BED3"), Near = H("7E94AB"), Ground = H("EDF3F8"), Orb = H("FFFFFF"), Clouds = true };
                case 4: return new Theme { SkyTop = H("1E2452"), SkyBottom = H("E8784A"), Far = H("3A3358"), Near = H("26223C"), Ground = H("1A1828"), Orb = H("FFB36B"), Stars = true };
                case 5: return new Theme { SkyTop = H("2F7FD1"), SkyBottom = H("DCEFFC"), Far = H("B79A6A"), Near = H("8E7448"), Ground = H("A98A55"), Orb = H("FFFBE0") };
                case 6: return new Theme { SkyTop = H("030614"), SkyBottom = H("14213D"), Far = H("0E1830"), Near = H("080E1E"), Ground = H("05080F"), Orb = H("F2F4FF"), Night = true, Stars = true, Moon = true, Ocean = true };
                case 7: return new Theme { SkyTop = H("2C3440"), SkyBottom = H("6E7A86"), Far = H("3E4650"), Near = H("2A3038"), Ground = H("1E232A"), Orb = H("9AA4AE"), Clouds = true, Ocean = true };
                case 8: return new Theme { SkyTop = H("6FA8DC"), SkyBottom = H("FFE3C2"), Far = H("6E9A6A"), Near = H("4C7A4C"), Ground = H("3C643C"), Orb = H("FFF4D0"), Clouds = true };
                case 9: return new Theme { SkyTop = H("01020A"), SkyBottom = H("0E1A3A"), Far = H("121A33"), Near = H("0A0F22"), Ground = H("060914"), Orb = H("BFD8FF"), Night = true, Stars = true, Moon = true };
                default: return new Theme { SkyTop = H("87CEEB"), SkyBottom = H("FFA500"), Far = H("6D5A78"), Near = H("4A3D55"), Ground = H("2E5F86"), Orb = H("FFE2A0"), Ocean = true, Clouds = true };
            }
        }

        private Material Mat(Texture tex)
        {
            Shader shader = Shader.Find("Sprites/Default");
            Material m = new Material(shader != null ? shader : Shader.Find("Unlit/Texture"));
            if (tex != null) m.mainTexture = tex;
            mats.Add(m);
            return m;
        }


        private static Texture2D SkyGradient(Theme th)
        {
            const int h = 1024;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false)
            {
                name = "Sky gradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color mid = Color.Lerp(th.SkyTop, th.SkyBottom, 0.5f);
            // Gentle horizon glow: slightly warmer/lighter near the horizon.
            Color horizon = Color.Lerp(th.SkyBottom, Color.white, th.Night ? 0.04f : 0.12f);
            for (int y = 0; y < h; y++)
            {
                float u = y / (float)(h - 1); // 0 bottom, 1 top
                Color c;
                if (u > 0.5f)
                {
                    float k = Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.5f);
                    c = Color.Lerp(mid, th.SkyTop, k);
                }
                else
                {
                    float k = Mathf.SmoothStep(0f, 1f, u / 0.5f);
                    c = Color.Lerp(horizon, mid, k);
                }
                c.a = 1f;
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply(false);
            return tex;
        }

        private static Texture2D White()
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            t.Apply();
            return t;
        }

        private MeshRenderer AddMesh(string name, List<Vector3> v, List<Color> c, List<int> t, int order, float factor, Transform parent)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat(White());
            mr.sortingOrder = order;
            if (factor >= 0f) { layers.Add(go.transform); factors.Add(factor); }
            return mr;
        }

        private void Build(int index, Camera camera)
        {
            cam = camera;
            Theme th = ThemeFor(index);
            skyHaze = th.SkyBottom;
            origin = cam != null ? cam.transform.position : Vector3.zero;
            coverW = 80f; coverH = 40f;

            // Sky: locked to the camera, generously oversized so no clear-color margin ever shows.
            {
                var v = new List<Vector3> { new Vector3(-coverW, coverH, 8f), new Vector3(coverW, coverH, 8f), new Vector3(-coverW, -coverH, 8f), new Vector3(coverW, -coverH, 8f) };
                var c = new List<Color> { th.SkyTop, th.SkyTop, th.SkyBottom, th.SkyBottom };
                var t = new List<int> { 0, 1, 2, 1, 3, 2 };
                MeshRenderer skyMr = AddMesh("Sky", v, c, t, -120, -1f, transform);
                // Smooth high-resolution multi-stop gradient texture removes banding / hard seams.
                skyMr.sharedMaterial.mainTexture = SkyGradient(th);
                Mesh skyMesh = skyMr.GetComponent<MeshFilter>().sharedMesh;
                skyMesh.SetUVs(0, new List<Vector2> { new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f) });
                skyMesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            }
            var rng = new System.Random(1000 + index * 77);

            if (th.Stars)
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                int count = index == 9 ? 220 : 120;
                for (int s = 0; s < count; s++)
                {
                    float x = (float)rng.NextDouble() * 120f - 60f;
                    float y = (float)rng.NextDouble() * 26f - 6f;
                    float r = 0.025f + (float)rng.NextDouble() * 0.045f;
                    float a = 0.45f + (float)rng.NextDouble() * 0.55f;
                    Quad(v, c, t, x, y, r, r, new Color(1f, 1f, 1f, a));
                }
                AddMesh("Stars", v, c, t, -116, 0.03f, transform);
            }

            // Sun / moon disc with soft halo.
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                float ox = index == 0 ? 6f : (index % 2 == 0 ? -7f : 8f);
                float oy = th.Night ? 4.2f : (index == 0 || index == 4 ? 0.6f : 3.6f);
                float radius = th.Moon ? 0.9f : 1.5f;
                Disc(v, c, t, ox, oy, radius * 2.4f, new Color(th.Orb.r, th.Orb.g, th.Orb.b, 0.0f), new Color(th.Orb.r, th.Orb.g, th.Orb.b, 0.28f));
                Disc(v, c, t, ox, oy, radius, th.Orb, th.Orb);
                AddMesh("Orb", v, c, t, -114, 0.02f, transform);
            }

            if (th.Clouds)
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                Color cc = index == 7 ? new Color(0.25f, 0.27f, 0.30f, 0.75f) : new Color(1f, 1f, 1f, 0.35f);
                for (int k = 0; k < 9; k++)
                {
                    float x = k * 13f - 58f + (float)rng.NextDouble() * 5f;
                    float y = 0.6f + (float)rng.NextDouble() * 1.0f;
                    for (int p = 0; p < 4; p++)
                        Disc(v, c, t, x + p * 0.9f - 1.3f, y + Mathf.Sin(p * 1.7f) * 0.25f, 0.35f + (p == 1 || p == 2 ? 0.15f : 0f), cc, cc);
                }
                AddMesh("Clouds", v, c, t, -112, 0.08f, transform);
            }

            if (index == 1)
            {
                List<Vector3> gv = new List<Vector3>();
                List<Color> gc = new List<Color>();
                List<int> gt = new List<int>();
                float startY = -2.2f;
                float endY = 1.2f;
                float bandHeight = 0.1f;
                int bandCount = Mathf.CeilToInt((endY - startY) / bandHeight);
                Color glowColor = new Color(0.3f, 0.2f, 0.5f, 1.0f);
                for (int i = 0; i < bandCount; i++)
                {
                    float y = startY + i * bandHeight;
                    float alpha = Mathf.Clamp01(1.0f - Mathf.Abs(y) / 2.0f);
                    Color c = new Color(glowColor.r, glowColor.g, glowColor.b, alpha * 0.45f);
                    Quad(gv, gc, gt, 0, y, coverW, bandHeight * 0.5f, c);
                }
                AddMesh("Horizon glow", gv, gc, gt, -113, 0.05f, transform);
            }

            Silhouette("Far silhouette", index, th.Far, -110, 0.15f, 0.0f, 1.0f, rng);
            Silhouette("Near silhouette", index, th.Near, -106, 0.35f, 1.7f, 0.72f, rng);

            if (th.Ocean)
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                Color top = th.Ground; Color bot = th.Ground * 0.6f; bot.a = 1f;
                v.Add(new Vector3(-coverW, -1.6f, 6f)); v.Add(new Vector3(coverW, -1.6f, 6f));
                v.Add(new Vector3(-coverW, -coverH, 6f)); v.Add(new Vector3(coverW, -coverH, 6f));
                c.Add(top); c.Add(top); c.Add(bot); c.Add(bot);
                t.AddRange(new[] { 0, 1, 2, 1, 3, 2 });
                AddMesh("Water", v, c, t, -104, 0.5f, transform);
                if (index == 0)
                {
                    // Level 1: wide misty band blending sky into ocean so the horizon is not a hard line.
                    var mv = new List<Vector3>(); var mc = new List<Color>(); var mt = new List<int>();
                    Color horizon = th.SkyBottom;
                    Color mistTop = new Color(horizon.r, horizon.g, horizon.b, 0f);
                    Color mistMid = Color.Lerp(horizon, top, 0.45f); mistMid.a = 0.55f;
                    Color mistLow = top; mistLow.a = 0.0f;
                    float[] ys = { 0.6f, -1.6f, -3.2f };
                    Color[] cs = { mistTop, mistMid, mistLow };
                    for (int k = 0; k < 3; k++)
                    {
                        mv.Add(new Vector3(-coverW, ys[k], 5.5f)); mv.Add(new Vector3(coverW, ys[k], 5.5f));
                        mc.Add(cs[k]); mc.Add(cs[k]);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        int a0 = k * 2;
                        mt.AddRange(new[] { a0, a0 + 1, a0 + 2, a0 + 1, a0 + 3, a0 + 2 });
                    }
                    AddMesh("Horizon mist", mv, mc, mt, -105, 0.5f, transform);
                }
            }
            LateUpdate();
        }

        private void Silhouette(string name, int index, Color color, int order, float factor, float phase, float scale, System.Random rng)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            bool city = index == 1 || index == 9 || index == 4;
            const float step = 0.6f;
            float baseY = -1.6f;
            for (float x = -coverW; x < coverW; x += step)
            {
                float h0 = Height(index, x + phase * 10f, scale, city, phase);
                float h1 = Height(index, x + step + phase * 10f, scale, city, phase);
                int b = v.Count;
                v.Add(new Vector3(x, baseY + h0, 7f));
                v.Add(new Vector3(x + step, baseY + h1, 7f));
                v.Add(new Vector3(x, -coverH, 7f));
                v.Add(new Vector3(x + step, -coverH, 7f));
                Color haze = Color.Lerp(color, skyHaze, factor < 0.2f ? 0.28f : 0.08f); haze.a = 1f;
                Color deep = color * 0.82f; deep.a = 1f;
                c.Add(haze); c.Add(haze); c.Add(deep); c.Add(deep);
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b + 1); t.Add(b + 3); t.Add(b + 2);
            }
            if (city)
            {
                // Lit windows.
                Color lit = index == 1 ? new Color(0.35f, 0.95f, 1f, 0.85f) : new Color(1f, 0.85f, 0.45f, 0.8f);
                for (float x = -coverW + 1f; x < coverW; x += 2.3f)
                {
                    float h = Height(index, x + phase * 10f, scale, true, phase);
                    for (float y = 0.4f; y < h - 0.3f; y += 0.55f)
                        if (rng.NextDouble() > 0.45) Quad(v, c, t, x, baseY + y, 0.12f, 0.16f, lit);
                }
            }
            if (index == 4 && phase < 1f)
            {
                // Launch tower beside the pad.
                Color tc = color * 0.8f; tc.a = 1f;
                Box(v, c, t, 3.2f, baseY, 0.35f, 6.5f, tc);
                for (float y = 0.6f; y < 6.2f; y += 1.1f) Box(v, c, t, 3.2f, baseY + y, 1.1f, 0.12f, tc);
            }
            if (index == 5)
            {
                // Solar array rows.
                Color panel = H("1B2E55");
                for (float x = -coverW; x < coverW; x += 3.2f)
                {
                    Box(v, c, t, x, baseY + 0.1f, 2.2f, 0.55f, panel);
                    Box(v, c, t, x + 1.0f, baseY, 0.1f, 0.2f, color * 0.7f);
                }
            }
            AddMesh(name, v, c, t, order, factor, transform);
        }

        private static float Height(int index, float x, float scale, bool city, float phase)
        {
            if (city)
            {
                float cell = Mathf.Floor(x / 2.2f);
                float r = Mathf.Abs(Mathf.Sin(cell * 12.9898f + phase * 3.1f) * 43758.5453f) % 1f;
                return (1.2f + r * 3.6f) * scale;
            }
            float m = Mathf.PerlinNoise(x * 0.045f + 20f + phase, 0.37f + index * 0.11f);
            float ridge = Mathf.PerlinNoise(x * 0.13f + 5f, 1.7f + index * 0.07f + phase);
            float amp = (index == 3) ? 6.2f : (index == 2 || index == 7 ? 4.6f : 3.2f);
            float h = 0.6f + m * amp + ridge * 0.9f;
            if (index == 2) h = Mathf.Round(h * 2f) / 2f * 0.9f + 0.4f; // mesa steps
            return h * scale;
        }

        private static void Quad(List<Vector3> v, List<Color> c, List<int> t, float x, float y, float hw, float hh, Color col)
        {
            int b = v.Count;
            v.Add(new Vector3(x - hw, y + hh, 7f)); v.Add(new Vector3(x + hw, y + hh, 7f));
            v.Add(new Vector3(x - hw, y - hh, 7f)); v.Add(new Vector3(x + hw, y - hh, 7f));
            for (int k = 0; k < 4; k++) c.Add(col);
            t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b + 1); t.Add(b + 3); t.Add(b + 2);
        }

        private static void Box(List<Vector3> v, List<Color> c, List<int> t, float x, float yBottom, float w, float h, Color col)
        {
            Quad(v, c, t, x, yBottom + h * 0.5f, w * 0.5f, h * 0.5f, col);
        }

        private static void Disc(List<Vector3> v, List<Color> c, List<int> t, float cx, float cy, float r, Color edge, Color center)
        {
            const int seg = 40;
            int mid = v.Count;
            v.Add(new Vector3(cx, cy, 7f)); c.Add(center);
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v.Add(new Vector3(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, 7f));
                c.Add(edge);
            }
            for (int i = 1; i <= seg; i++) { t.Add(mid); t.Add(mid + i); t.Add(mid + i + 1); }
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            Vector3 cp = cam.transform.position;
            transform.position = new Vector3(cp.x, cp.y, 0f);
            Vector3 delta = cp - origin;
            for (int i = 0; i < layers.Count; i++)
            {
                // Parallax: layers lag behind camera motion; sky stays locked (factor -1 means not tracked).
                layers[i].localPosition = new Vector3(-delta.x * factors[i], -delta.y * factors[i] * 0.4f, 0f);
            }
        }

        private void OnDestroy()
        {
            foreach (Material m in mats) if (m != null) Destroy(m);
        }
    }
}
