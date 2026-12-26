// Instantiates a LevelDefinition into physics objects, art, and the player car.
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRivet
{
    public sealed class LevelRuntime
    {
        public readonly List<GameObject> Objects = new List<GameObject>();
        public readonly List<ConveyorBelt> Conveyors = new List<ConveyorBelt>();
        public readonly List<ToggleBridge> Bridges = new List<ToggleBridge>();
        public readonly List<ElevatorPlatform> Elevators = new List<ElevatorPlatform>();
        public readonly List<EnergyGate> Gates = new List<EnergyGate>();
        public WingoController Car;
        public ChargerDock Dock;
        public LineRenderer Aim;
        public int CoinCount;
        public Vector3 GoalPos;
    }

    public sealed class LevelBuilder
    {
        private readonly GameManager game;
        private readonly System.Func<string, Sprite> artwork;
        private readonly List<Material> materials;

        public LevelBuilder(GameManager owner, System.Func<string, Sprite> art, List<Material> mats)
        {
            game = owner;
            artwork = art;
            materials = mats;
        }

        public LevelRuntime Build(LevelDefinition level, Camera camera)
        {
            var runtime = new LevelRuntime();
            LevelBackdrop.Create(runtime, level, camera);
            AddBounds(runtime, level);

            for (int pieceIndex = 0; pieceIndex < level.Pieces.Count; pieceIndex++)
            {
                PieceDef piece = level.Pieces[pieceIndex];
                if (piece.Kind == PieceKind.RoadSlope)
                {
                    // Merge consecutive road segments into one continuous, snag-free surface.
                    var chain = new List<PieceDef>();
                    while (pieceIndex < level.Pieces.Count && level.Pieces[pieceIndex].Kind == PieceKind.RoadSlope)
                    {
                        chain.Add(level.Pieces[pieceIndex]);
                        pieceIndex++;
                    }
                    pieceIndex--;
                    AddRoad(runtime, chain);
                    continue;
                }
                switch (piece.Kind)
                {
                    case PieceKind.Platform: AddPlatform(runtime, piece, "platform"); break;
                    case PieceKind.Conveyor: AddConveyor(runtime, piece); break;
                    case PieceKind.Spring: AddSpring(runtime, piece); break;
                    case PieceKind.Bumper: AddBumper(runtime, piece); break;
                    case PieceKind.Fan: AddFan(runtime, piece); break;
                    case PieceKind.Seesaw: AddSeesaw(runtime, piece); break;
                    case PieceKind.Elevator: AddElevator(runtime, piece); break;
                    case PieceKind.Crate: AddBreakable(runtime, piece, "crate", 0.55f); break;
                    case PieceKind.Cone: AddBreakable(runtime, piece, "cone", 0.42f); break;
                    case PieceKind.Coin: AddCoin(runtime, piece); break;
                    case PieceKind.Switch: AddSwitch(runtime, piece, false); break;
                    case PieceKind.Plate: AddSwitch(runtime, piece, true); break;
                    case PieceKind.Gate: AddGate(runtime, piece); break;
                    case PieceKind.ChargePad: AddChargePad(runtime, piece); break;
                    case PieceKind.Bridge: AddBridge(runtime, piece); break;
                    case PieceKind.Goal: AddGoal(runtime, piece); break;
                    case PieceKind.Checkpoint: AddCheckpoint(runtime, piece); break;
                    case PieceKind.ChargeOrb: AddOrb(runtime, piece); break;
                }
            }

            SpawnCar(runtime, level.Spawn, camera);
            CreateAim(runtime);
            return runtime;
        }

        private void AddBounds(LevelRuntime runtime, LevelDefinition level)
        {
            float left = level.CamMin.x - 0.4f;
            float right = level.CamMax.x + 0.4f;
            float bottom = level.KillY - 0.6f;
            MakeBound(runtime, new Vector3(left, 0f, 0f), new Vector3(0.35f, 16f, 1f));
            MakeBound(runtime, new Vector3(right, 0f, 0f), new Vector3(0.35f, 16f, 1f));
            // Intentionally no bottom floor collider: missing a pad falls to KillY and respawns cleanly.
        }

        private void MakeBound(LevelRuntime runtime, Vector3 pos, Vector3 size)
        {
            GameObject bound = Invisible("Safety bound", pos, size);
            bound.layer = GameManager.SolidLayer;
            runtime.Objects.Add(bound);
        }

        private void AddRoad(LevelRuntime runtime, List<PieceDef> chain)
        {
            var control = new List<Vector2>();
            foreach (PieceDef seg in chain)
            {
                Vector2 a = new Vector2(seg.X, seg.Y);
                Vector2 b = new Vector2(seg.X + Mathf.Max(0.3f, seg.W), seg.Y + seg.Param);
                if (control.Count == 0) control.Add(a);
                else if ((control[control.Count - 1] - a).sqrMagnitude > 0.0004f) control.Add(a);
                control.Add(b);
            }
            // Round every crest and valley: replace each hard corner with a quadratic curve.
            List<Vector2> pts = SmoothRoad(control);

            const float asphalt = 0.34f;   // slate asphalt slab thickness
            const float curb = 0.10f;      // shoulder curb just under the asphalt
            int n = pts.Count;
            float bottom = pts[0].y;
            for (int i = 1; i < n; i++) bottom = Mathf.Min(bottom, pts[i].y);
            bottom -= 9f; // embankment runs well below the kill line so the road reads as grounded terrain

            Color earth, earthDark, curbColor;
            BiomePalette(game.CurrentLevelIndex, out earth, out earthDark, out curbColor);

            GameObject road = new GameObject("Drivable road");
            road.layer = GameManager.SolidLayer;

            // 1) Grounded embankment / cliff skirt: shaded layered terrain with a contact shadow
            //    right under the curb, banded earth/rock strata, fading darker toward the bottom.
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                // (depth below embankment top, brightness, mix toward dark)
                float[] depths = { 0f, 0.18f, 0.55f, 1.3f, 2.6f, 4.5f, 9f };
                float[] bright = { 0.52f, 0.78f, 1.02f, 0.92f, 0.84f, 0.74f, 0.62f };
                float[] darkMix = { 0.55f, 0.18f, 0.0f, 0.12f, 0.30f, 0.55f, 0.85f };
                int rows = depths.Length;
                for (int i = 0; i < n; i++)
                {
                    float top = pts[i].y - asphalt - curb + 0.02f;
                    for (int r = 0; r < rows; r++)
                    {
                        float y = Mathf.Max(bottom, top - depths[r]);
                        if (r == rows - 1) y = bottom;
                        v.Add(new Vector3(pts[i].x, y, 0.05f));
                        float strata = 0.95f + 0.05f * Mathf.Sin(pts[i].x * 1.7f + r * 0.9f)
                                     + 0.035f * Mathf.Sin(pts[i].x * 5.3f - r * 1.7f);
                        // Slight horizontal banding that follows the terrain surface.
                        float band = (r >= 2 && r <= 4) ? 0.96f + 0.04f * Mathf.Sin(depths[r] * 6f) : 1f;
                        Color col = Color.Lerp(earth, earthDark, darkMix[r]) * (bright[r] * strata * band);
                        col.a = 1f;
                        c.Add(col);
                    }
                }
                for (int i = 0; i < n - 1; i++)
                {
                    for (int r = 0; r < rows - 1; r++)
                    {
                        int a0 = i * rows + r, b0 = a0 + 1;
                        int a1 = (i + 1) * rows + r, b1 = a1 + 1;
                        t.Add(a0); t.Add(a1); t.Add(b0);
                        t.Add(a1); t.Add(b1); t.Add(b0);
                        t.Add(a0); t.Add(b0); t.Add(a1);
                        t.Add(a1); t.Add(b0); t.Add(b1);
                    }
                }
                MakeMesh(road, "Road embankment", v, null, c, t, -1);
            }
            // 2) Shoulder curb.
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    v.Add(new Vector3(pts[i].x, pts[i].y - asphalt + 0.02f, 0.02f));
                    v.Add(new Vector3(pts[i].x, pts[i].y - asphalt - curb, 0.02f));
                    Color c0 = curbColor; c0.a = 1f;
                    Color c1 = curbColor * 0.8f; c1.a = 1f;
                    Color trim = Color.Lerp(curbColor, new Color(0.86f, 0.88f, 0.90f), 0.55f); trim.a = 1f;
                    c.Add(trim); c.Add(c1);
                }
                Strip(t, n);
                MakeMesh(road, "Road shoulder", v, null, c, t, 1);
            }
            // 3) Sleek dark slate asphalt with thin edge lines and subtle lane dashes.
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                float dist = 0f;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) dist += Vector2.Distance(pts[i - 1], pts[i]);
                    Vector2 nrm = SurfaceNormal(pts, i);
                    Vector2 top = pts[i];
                    Vector2 bot = pts[i] - nrm * (asphalt / Mathf.Max(0.4f, nrm.y));
                    v.Add(new Vector3(top.x, top.y, 0f));
                    v.Add(new Vector3(bot.x, bot.y, 0f));
                    uv.Add(new Vector2(dist / 3.0f, 1f));
                    uv.Add(new Vector2(dist / 3.0f, 0f));
                }
                Strip(t, n);
                MeshRenderer mr = MakeMesh(road, "Road asphalt", v, uv, null, t, 2);
                Shader shader = Shader.Find("Sprites/Default");
                Material mat = new Material(shader != null ? shader : Shader.Find("Unlit/Texture"));
                mat.mainTexture = AsphaltTexture();
                mat.color = Color.white;
                mr.sharedMaterial = mat;
                materials?.Add(mat);
            }

            // Solid collision: one rotated box per smoothed sample, overlapped at joints so wheels never catch.
            PhysicsMaterial smooth = new PhysicsMaterial("Road glide");
            smooth.staticFriction = 0.25f;
            smooth.dynamicFriction = 0.2f;
            smooth.frictionCombine = PhysicsMaterialCombine.Minimum;
            smooth.bounciness = 0f;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                Vector2 d = b - a;
                float len = d.magnitude;
                if (len < 0.005f) continue;
                Vector2 dir = d / len;
                Vector2 nrm = new Vector2(-dir.y, dir.x);
                if (nrm.y < 0f) nrm = -nrm;
                float overlap = 0.08f;
                Vector2 mid = (a + b) * 0.5f - nrm * (asphalt * 0.5f);
                GameObject seg = new GameObject("Road segment");
                seg.layer = GameManager.SolidLayer;
                seg.transform.position = new Vector3(mid.x, mid.y, 0f);
                seg.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                BoxCollider box = seg.AddComponent<BoxCollider>();
                box.size = new Vector3(len + overlap * 2f, asphalt, 0.85f);
                box.material = smooth;
                seg.AddComponent<RoadSurface>();
                seg.transform.SetParent(road.transform, true);
            }
            runtime.Objects.Add(road);
        }

        private static Vector2 SurfaceNormal(List<Vector2> pts, int i)
        {
            Vector2 d;
            if (i == 0) d = pts[1] - pts[0];
            else if (i == pts.Count - 1) d = pts[i] - pts[i - 1];
            else d = pts[i + 1] - pts[i - 1];
            if (d.sqrMagnitude < 1e-6f) d = Vector2.right;
            d.Normalize();
            Vector2 nrm = new Vector2(-d.y, d.x);
            if (nrm.y < 0f) nrm = -nrm;
            return nrm;
        }

        private static List<Vector2> SmoothRoad(List<Vector2> c)
        {
            var o = new List<Vector2>();
            if (c.Count < 3) { o.AddRange(c); return o; }
            o.Add(c[0]);
            for (int i = 1; i < c.Count - 1; i++)
            {
                Vector2 prev = c[i - 1], cur = c[i], next = c[i + 1];
                Vector2 inDir = cur - prev, outDir = next - cur;
                float lin = inDir.magnitude, lout = outDir.magnitude;
                if (lin < 0.01f || lout < 0.01f) { o.Add(cur); continue; }
                inDir /= lin; outDir /= lout;
                float turn = Mathf.Abs(Mathf.Atan2(inDir.x * outDir.y - inDir.y * outDir.x, Vector2.Dot(inDir, outDir)));
                if (turn < 0.02f) { o.Add(cur); continue; }
                float cut = Mathf.Min(1.1f, lin * 0.42f, lout * 0.42f);
                Vector2 a = cur - inDir * cut;
                Vector2 b = cur + outDir * cut;
                const int steps = 10;
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    // Quadratic bezier a -> cur -> b rounds the corner smoothly.
                    Vector2 q = (1f - t) * (1f - t) * a + 2f * (1f - t) * t * cur + t * t * b;
                    if ((o[o.Count - 1] - q).sqrMagnitude > 1e-5f) o.Add(q);
                }
            }
            Vector2 last = c[c.Count - 1];
            if ((o[o.Count - 1] - last).sqrMagnitude > 1e-5f) o.Add(last);
            return o;
        }

        private static void Strip(List<int> t, int n)
        {
            for (int i = 0; i < n - 1; i++)
            {
                int t0 = i * 2, b0 = i * 2 + 1, t1 = i * 2 + 2, b1 = i * 2 + 3;
                t.Add(t0); t.Add(t1); t.Add(b0);
                t.Add(t1); t.Add(b1); t.Add(b0);
                t.Add(t0); t.Add(b0); t.Add(t1);
                t.Add(t1); t.Add(b0); t.Add(b1);
            }
        }

        private MeshRenderer MakeMesh(GameObject parent, string name, List<Vector3> v, List<Vector2> uv, List<Color> c, List<int> t, int order)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            if (uv != null) mesh.SetUVs(0, uv);
            if (c != null) mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sortingOrder = order;
            if (uv == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                Material mat = new Material(shader != null ? shader : Shader.Find("Unlit/Color"));
                mat.color = Color.white;
                mr.sharedMaterial = mat;
                materials?.Add(mat);
            }
            return mr;
        }

        private static Texture2D asphaltTex;
        private static Texture2D AsphaltTexture()
        {
            if (asphaltTex != null) return asphaltTex;
            const int w = 512, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "Road asphalt",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            Color slate = new Color(0.125f, 0.132f, 0.15f);
            Color trim = new Color(0.80f, 0.82f, 0.85f);
            Color dash = new Color(0.90f, 0.80f, 0.42f);
            for (int y = 0; y < h; y++)
            {
                float vv = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    int hash = (x * 73856093) ^ (y * 19349663);
                    hash = (hash ^ (hash >> 13)) * 1274126177;
                    float fine = ((hash >> 7) & 255) / 255f;
                    float coarse = Mathf.PerlinNoise(x * 0.035f, y * 0.09f);
                    Color col = slate * (0.90f + 0.13f * fine + 0.08f * coarse);
                    col.a = 1f;
                    // Crisp light-gray shoulder trim along the top edge of the slab.
                    if (vv > 0.885f && vv < 0.955f) col = Color.Lerp(col, trim, 0.92f);
                    // Subtle lower edge line.
                    if (vv > 0.04f && vv < 0.075f) col = Color.Lerp(col, trim, 0.45f);
                    // Clean center dashes, ~55% duty cycle, narrow.
                    if (vv > 0.465f && vv < 0.535f && x < w * 0.55f) col = Color.Lerp(col, dash, 0.92f);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(true);
            asphaltTex = tex;
            return tex;
        }

        private static void BiomePalette(int level, out Color earth, out Color dark, out Color curb)
        {
            switch (level)
            {
                case 1: earth = Hex("2B3140"); dark = Hex("141821"); curb = Hex("5B6B86"); break; // cyber concrete
                case 2: earth = Hex("9A4B2F"); dark = Hex("4E2418"); curb = Hex("C98A62"); break; // red sandstone
                case 3: earth = Hex("6E7680"); dark = Hex("343A42"); curb = Hex("B9C2CB"); break; // alpine granite
                case 4: earth = Hex("4A525C"); dark = Hex("23282E"); curb = Hex("8E99A6"); break; // launchpad steel
                case 5: earth = Hex("A8743F"); dark = Hex("5A3A1E"); curb = Hex("D2A56A"); break; // mojave
                case 6: earth = Hex("3A3F4A"); dark = Hex("1B1E25"); curb = Hex("6C7484"); break; // midnight coastal
                case 7: earth = Hex("4B4F55"); dark = Hex("23262B"); curb = Hex("7E858E"); break; // stormy cliffs
                case 8: earth = Hex("4F6B3E"); dark = Hex("26361E"); curb = Hex("8DA874"); break; // emerald valley
                case 9: earth = Hex("2E3448"); dark = Hex("151826"); curb = Hex("6A7396"); break; // orbital
                default: earth = Hex("7A5A3C"); dark = Hex("3E2C1D"); curb = Hex("B89A72"); break; // coastal rock/earth
            }
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }

        private void AddPlatform(LevelRuntime runtime, PieceDef p, string art)
        {
            GameObject deck = Visual(runtime, "Platform art", art, new Vector3(p.X, p.Y, 0f), p.W, 0.38f, 2);
            // Keep the slate deck and its markings crisp when a platform is stretched wide.
            SpriteRenderer deckSr = deck.GetComponent<SpriteRenderer>();
            if (deckSr != null && deckSr.sprite != null && p.W > 3f)
            {
                deckSr.drawMode = SpriteDrawMode.Sliced;
                deckSr.size = new Vector2(p.W, 0.38f);
                deck.transform.localScale = Vector3.one;
            }
            GameObject solid = Invisible("Platform", new Vector3(p.X, p.Y, 0f), new Vector3(p.W - 0.06f, 0.28f, 0.85f));
            solid.layer = GameManager.SolidLayer;
            runtime.Objects.Add(solid);
        }

        private void AddConveyor(LevelRuntime runtime, PieceDef p)
        {
            Visual(runtime, "Conveyor art", "conveyor", new Vector3(p.X, p.Y, 0f), p.W, 0.38f, 3);
            GameObject solid = Invisible("Conveyor", new Vector3(p.X, p.Y, 0f), new Vector3(p.W - 0.06f, 0.28f, 0.85f));
            solid.layer = GameManager.SolidLayer;
            ConveyorBelt belt = solid.AddComponent<ConveyorBelt>();
            belt.Setup(p.Param == 0f ? 1.5f : p.Param, p.Link);
            runtime.Conveyors.Add(belt);
            runtime.Objects.Add(solid);
        }

        private void AddSpring(LevelRuntime runtime, PieceDef p)
        {
            GameObject solid = Invisible("Spring", new Vector3(p.X, p.Y, 0f), new Vector3(0.82f, 0.22f, 0.85f));
            solid.layer = GameManager.SolidLayer;
            GameObject art = Visual(runtime, "Spring art", "spring", Vector3.zero, 0.9f, 0.48f, 6, solid.transform);
            SpringPad pad = solid.AddComponent<SpringPad>();
            pad.Setup(art.transform);
            runtime.Objects.Add(solid);
        }

        private void AddBumper(LevelRuntime runtime, PieceDef p)
        {
            GameObject solid = new GameObject("Bumper");
            solid.transform.position = new Vector3(p.X, p.Y, 0f);
            solid.layer = GameManager.SolidLayer;
            SphereCollider sphere = solid.AddComponent<SphereCollider>();
            sphere.radius = 0.32f;
            Visual(runtime, "Bumper art", "bumper", Vector3.zero, 0.68f, 0.68f, 7, solid.transform);
            solid.AddComponent<PinballBumper>();
            runtime.Objects.Add(solid);
        }

        private void AddFan(LevelRuntime runtime, PieceDef p)
        {
            GameObject zone = Invisible("Fan", new Vector3(p.X, p.Y, 0f), new Vector3(p.W, p.H, 1f));
            zone.GetComponent<BoxCollider>().isTrigger = true;
            // Sleek glowing upward wind-stream with a metallic vent at its base (replaces the boxy spinning fan icon).
            GameObject art = Visual(runtime, "Fan art", "fan", new Vector3(p.X, p.Y, 0f), p.W * 0.95f, p.H, 4);
            UpdraftFan fan = zone.AddComponent<UpdraftFan>();
            fan.Setup(p.Param <= 0f ? 6.5f : p.Param, art.transform);
            runtime.Objects.Add(zone);
        }

        private void AddSeesaw(LevelRuntime runtime, PieceDef p)
        {
            GameObject solid = Invisible("Seesaw", new Vector3(p.X, p.Y, 0f), new Vector3(p.W, 0.18f, 0.85f));
            solid.layer = GameManager.SolidLayer;
            Rigidbody seeRb = solid.AddComponent<Rigidbody>();
            seeRb.isKinematic = true;
            seeRb.interpolation = RigidbodyInterpolation.Interpolate;
            Visual(runtime, "Seesaw art", "seesaw", Vector3.zero, p.W, 0.28f, 3, solid.transform);
            solid.AddComponent<SeesawRamp>().Setup();
            runtime.Objects.Add(solid);
        }

        private void AddElevator(LevelRuntime runtime, PieceDef p)
        {
            GameObject solid = Invisible("Elevator", new Vector3(p.X, p.Y, 0f), new Vector3(p.W, 0.26f, 0.85f));
            solid.layer = GameManager.SolidLayer;
            Rigidbody liftRb = solid.AddComponent<Rigidbody>();
            liftRb.isKinematic = true;
            liftRb.interpolation = RigidbodyInterpolation.Interpolate;
            Visual(runtime, "Elevator art", "elevator", Vector3.zero, p.W, 0.34f, 3, solid.transform);
            ElevatorPlatform lift = solid.AddComponent<ElevatorPlatform>();
            lift.Setup(p.Param <= 0f ? 1.6f : p.Param, p.Link);
            runtime.Elevators.Add(lift);
            runtime.Objects.Add(solid);
        }

        private void AddBreakable(LevelRuntime runtime, PieceDef p, string art, float size)
        {
            GameObject solid = Invisible(art, new Vector3(p.X, p.Y, 0f), new Vector3(size, size, 0.7f));
            solid.layer = GameManager.SolidLayer;
            Rigidbody rb = solid.AddComponent<Rigidbody>();
            rb.mass = 0.35f;
            rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX |
                             RigidbodyConstraints.FreezeRotationY;
            Visual(runtime, art + " art", art, Vector3.zero, size, size, 8, solid.transform);
            solid.AddComponent<BreakableProp>();
            runtime.Objects.Add(solid);
        }

        private void AddCoin(LevelRuntime runtime, PieceDef p)
        {
            GameObject pickup = Invisible("Coin", new Vector3(p.X, p.Y, 0f), new Vector3(0.42f, 0.42f, 0.8f));
            pickup.GetComponent<BoxCollider>().isTrigger = true;
            Visual(runtime, "Coin art", "energy_coin", Vector3.zero, 0.38f, 0.38f, 17, pickup.transform);
            pickup.AddComponent<CoinPickup>().Setup(game);
            runtime.Objects.Add(pickup);
            runtime.CoinCount++;
        }

        private void AddSwitch(LevelRuntime runtime, PieceDef p, bool plate)
        {
            GameObject go = Invisible(plate ? "Plate" : "Switch", new Vector3(p.X, p.Y, 0f),
                new Vector3(plate ? p.W : 0.95f, plate ? 0.28f : 0.5f, 1f));
            go.GetComponent<BoxCollider>().isTrigger = true;
            GameObject art = Visual(runtime, "Switch art", plate ? "pressure_plate" : "relay_switch",
                Vector3.zero, plate ? p.W : 0.7f, plate ? 0.22f : 0.38f, 13, go.transform);
            if (plate) go.AddComponent<PressurePlate>().Setup(game, p.Id, art.GetComponent<SpriteRenderer>());
            else go.AddComponent<SwitchPad>().Setup(game, p.Id, art.GetComponent<SpriteRenderer>());
            SwitchBeacon beacon = go.AddComponent<SwitchBeacon>();
            beacon.Setup(p.Id, plate);
            runtime.Objects.Add(go);
        }

        private void AddGate(LevelRuntime runtime, PieceDef p)
        {
            GameObject gate = Invisible("Energy gate", new Vector3(p.X, p.Y, 0f), new Vector3(0.2f, p.H, 0.8f));
            gate.layer = GameManager.SolidLayer;
            Visual(runtime, "Gate art", "energy_gate", Vector3.zero, 0.22f, p.H, 12, gate.transform);
            EnergyGate eg = gate.AddComponent<EnergyGate>();
            eg.Setup(p.Link);
            runtime.Gates.Add(eg);
            runtime.Objects.Add(gate);
        }

        private void AddChargePad(LevelRuntime runtime, PieceDef p)
        {
            GameObject pad = Invisible("Charge pad", new Vector3(p.X, p.Y, 0f), new Vector3(p.W, 0.22f, 0.9f));
            pad.layer = GameManager.SolidLayer;
            pad.GetComponent<BoxCollider>().isTrigger = false;
            Visual(runtime, "Charge art", "charge_pad", Vector3.zero, p.W, 0.22f, 5, pad.transform);
            pad.AddComponent<ChargePad>();
            runtime.Objects.Add(pad);
        }

        private void AddBridge(LevelRuntime runtime, PieceDef p)
        {
            GameObject solid = Invisible("Bridge", new Vector3(p.X, p.Y, 0f), new Vector3(p.W, 0.2f, 0.85f));
            solid.layer = GameManager.SolidLayer;
            Visual(runtime, "Bridge art", "bridge", Vector3.zero, p.W, 0.24f, 3, solid.transform);
            ToggleBridge bridge = solid.AddComponent<ToggleBridge>();
            bridge.Setup(p.Link);
            runtime.Bridges.Add(bridge);
            runtime.Objects.Add(solid);
        }

        private void AddGoal(LevelRuntime runtime, PieceDef p)
        {
            Visual(runtime, "Hypercharger", "hypercharger", new Vector3(p.X + 0.55f, p.Y + 0.55f, 0.02f), 0.95f, 1.45f, 9);
            GameObject cable = Visual(runtime, "Charge cable", "hypercharger",
                new Vector3(p.X + 0.15f, p.Y + 0.15f, 0f), 0.35f, 0.35f, 10);
            GameObject led = Visual(runtime, "Charge LEDs", "charge_pad",
                new Vector3(p.X + 0.55f, p.Y + 0.95f, -0.02f), 0.42f, 0.12f, 11);
            GameObject zone = Invisible("Charge dock", new Vector3(p.X, p.Y, 0f), new Vector3(1.35f, 1.05f, 1f));
            zone.GetComponent<BoxCollider>().isTrigger = true;
            ChargerDock dock = zone.AddComponent<ChargerDock>();
            dock.Setup(game, cable.transform, led.GetComponent<SpriteRenderer>());
            runtime.Dock = dock;
            runtime.GoalPos = new Vector3(p.X, p.Y, 0f);
            runtime.Objects.Add(zone);
        }

        private void AddCheckpoint(LevelRuntime runtime, PieceDef p)
        {
            GameObject pad = Invisible("Checkpoint", new Vector3(p.X, p.Y, 0f), new Vector3(1.5f, 1.3f, 1f));
            pad.GetComponent<BoxCollider>().isTrigger = true;
            GameObject art = Visual(runtime, "Checkpoint art", "checkpoint",
                new Vector3(p.X + 0.55f, p.Y + 0.35f, 0.02f), 0.62f, 0.95f, 9);
            pad.AddComponent<MiniCheckpoint>().Setup(game, art.GetComponent<SpriteRenderer>());
            runtime.Objects.Add(pad);
        }

        private void AddOrb(LevelRuntime runtime, PieceDef p)
        {
            GameObject orb = Invisible("Charge orb", new Vector3(p.X, p.Y, 0f), new Vector3(0.48f, 0.48f, 0.8f));
            orb.GetComponent<BoxCollider>().isTrigger = true;
            Visual(runtime, "Orb art", "charge_orb", Vector3.zero, 0.42f, 0.42f, 18, orb.transform);
            orb.AddComponent<ChargeOrb>().Setup(game);
            runtime.Objects.Add(orb);
        }

        private void SpawnCar(LevelRuntime runtime, Vector2 spawn, Camera camera)
        {
            CarStats stats = RivetUpgrades.Apply(CarCatalog.Get(SaveData.SelectedCar));
            GameObject car = new GameObject(stats.Name);
            car.transform.position = new Vector3(spawn.x, spawn.y, 0f);
            runtime.Objects.Add(car);
            Rigidbody rb = car.AddComponent<Rigidbody>();
            rb.mass = stats.Mass;
            rb.useGravity = true;
            rb.linearDamping = 0.08f;
            rb.angularDamping = 4.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezePositionZ |
                             RigidbodyConstraints.FreezeRotationX |
                             RigidbodyConstraints.FreezeRotationY;
            // Capsule along X: rounded nose and tail glide over road slope joints without snagging.
            CapsuleCollider box = car.AddComponent<CapsuleCollider>();
            box.direction = 0;
            box.radius = 0.27f;
            box.height = 1.18f;
            box.center = new Vector3(0f, -0.02f, 0f);
            PhysicsMaterial grip = new PhysicsMaterial("EV grip");
            grip.staticFriction = 0.78f;
            grip.dynamicFriction = 0.68f;
            grip.bounciness = 0f; // planted landings: no scrambly bounce
            grip.bounceCombine = PhysicsMaterialCombine.Minimum;
            box.material = grip;
            CarRig rig = CarVisualBuilder.Build(car.transform, stats, artwork);
            WingoController controller = car.AddComponent<WingoController>();
            controller.Setup(game, rb, rig, camera, stats);
            runtime.Car = controller;
        }

        private void CreateAim(LevelRuntime runtime)
        {
            GameObject holder = new GameObject("Launch trajectory guide");
            runtime.Objects.Add(holder);
            LineRenderer line = holder.AddComponent<LineRenderer>();
            line.positionCount = 26;
            line.useWorldSpace = true;
            line.widthMultiplier = 0.07f;
            line.numCapVertices = 4;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                Material mat = new Material(shader);
                materials.Add(mat);
                line.material = mat;
            }
            line.startColor = new Color(0f, 0.83f, 1f, 0.95f);
            line.endColor = new Color(0f, 0.83f, 1f, 0.08f);
            line.textureMode = LineTextureMode.Tile;
            Texture2D dash = new Texture2D(16, 1, TextureFormat.RGBA32, false);
            for (int i = 0; i < 16; i++) dash.SetPixel(i, 0, i < 9 ? Color.white : new Color(1f, 1f, 1f, 0.05f));
            dash.Apply();
            dash.wrapMode = TextureWrapMode.Repeat;
            if (line.material != null) line.material.mainTexture = dash;
            line.sortingOrder = 46;
            line.widthMultiplier = 0.13f;
            runtime.Aim = line;

            GameObject glowGo = new GameObject("Launch trajectory glow");
            runtime.Objects.Add(glowGo);
            LineRenderer glow = glowGo.AddComponent<LineRenderer>();
            glow.positionCount = 26;
            glow.useWorldSpace = true;
            glow.widthMultiplier = 0.30f;
            glow.numCapVertices = 4;
            if (line.material != null) glow.material = line.material;
            glow.startColor = new Color(1f, 0.78f, 0.2f, 0.45f);
            glow.endColor = new Color(1f, 0.35f, 0.25f, 0.05f);
            glow.textureMode = LineTextureMode.Tile;
            glow.sortingOrder = 45;
            game.RegisterAimGlow(glow);
        }

        private GameObject Visual(LevelRuntime runtime, string label, string art, Vector3 position,
            float width, float height, int order, Transform parent = null)
        {
            GameObject go = new GameObject(label);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = parent == null ? position : parent.TransformPoint(position);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            Sprite sprite = artwork(art);
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = order;
            if (sprite != null)
            {
                Vector2 size = sprite.bounds.size;
                go.transform.localScale = new Vector3(width / Mathf.Max(0.001f, size.x),
                    height / Mathf.Max(0.001f, size.y), 1f);
            }
            if (parent == null) runtime.Objects.Add(go);
            return go;
        }

        private static GameObject Invisible(string name, Vector3 position, Vector3 size)
        {
            GameObject result = new GameObject(name);
            result.transform.position = position;
            BoxCollider box = result.AddComponent<BoxCollider>();
            box.size = size;
            return result;
        }
    }
}

namespace ProjectRivet
{
    // Marker on drivable highway colliders: enables slope-following drive, uphill drain, and downhill regen.
    public sealed class RoadSurface : MonoBehaviour { }
}
