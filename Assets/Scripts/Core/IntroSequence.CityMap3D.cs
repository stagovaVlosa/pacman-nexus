using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nexus
{
    /// <summary>
    /// 3-day plan 3.2 (17 Dec): the City Map as one connected 3D model of Nexus City instead of a flat picture.
    ///  - Ground level, west: Level 1's three sections (A start, B, C Generator) around the old lab, linked by the
    ///    glass tube ring.
    ///  - Raised, north-east: Level 2's three Skyline decks at different heights on pillars, joined by a glass
    ///    elevator (the layered look of Level 2 itself).
    ///  - Centre: the amusement park (Level 3) - carousel, trees, ferris wheel - the city's landmark.
    ///  - Underground, below the park: the Data Core / Bio-Lab (Level 4), seen through the cut-away around the
    ///    park, with the shaft PC Man falls down.
    ///  - South-east: the Nexus spire. Glass tubes join every district to the park.
    /// Built in code far below the level on its own layer and rendered by its own camera into a texture, which the
    /// map screen draws instead of the 2D picture. Labels, brackets and clicks use the model projected to the screen.
    /// Districts that are not reachable yet are dark (no signal), restored ones glow brighter.
    /// </summary>
    public partial class IntroSequence
    {
        static readonly Vector3 Map3DOrigin = new Vector3(0f, -600f, 0f);
        const int Map3DLayer = 30;
        const int RTW = 1600, RTH = 1000;

        GameObject map3D;
        Camera mapCam;
        RenderTexture mapRT;
        float mapSway;
        bool mapClickStart;
        int mapFrames;   // frames the 3D map has been shown (WebGL self-check)

        struct MapGlow { public Material m; public Color e; public float i; public bool glow; }
        readonly List<MapGlow>[] mapGlows = { new List<MapGlow>(), new List<MapGlow>(), new List<MapGlow>(), new List<MapGlow>(), new List<MapGlow>() };

        // district centres and half sizes in model units (x east, y up, z north)
        static readonly Vector3 LabPos = new Vector3(-44f, 0f, -4f);
        static readonly Vector3[] SectionPos = { new Vector3(-58f, 0f, -20f), new Vector3(-60f, 0f, 14f), new Vector3(-30f, 0f, 16f) };
        static readonly Vector3[] DeckPos = { new Vector3(20f, 6f, 27f), new Vector3(34f, 11f, 19f), new Vector3(48f, 16f, 11f) };
        static readonly Vector3 NexusPos = new Vector3(36f, 0f, -30f);
        static readonly Vector3 CorePos = new Vector3(0f, -11f, 0f);
        static readonly Vector3[] D3Center = { LabPos, new Vector3(34f, 11f, 19f), Vector3.zero, CorePos, NexusPos + new Vector3(0f, 12f, 0f) };
        static readonly Vector3[] D3Half = { new Vector3(26f, 4f, 24f), new Vector3(23f, 8f, 14f), new Vector3(13f, 4f, 13f), new Vector3(15f, 3f, 15f), new Vector3(5f, 14f, 5f) };

        bool Map3DReady => map3D != null && mapCam != null && mapRT != null;

        // ---------------------------------------------------------------- build

        void BuildCityMap3D()
        {
            if (map3D != null) return;
            mapFrames = 0;
            map3D = new GameObject("CityMap3D");
            map3D.transform.position = Map3DOrigin;
            var root = map3D.transform;
            var rnd = new System.Random(77);

            // hologram model: every surface glows a little on its own, so the shapes read on the dark map screen
            var dark = Visuals.Lit(new Color(0.06f, 0.08f, 0.12f), 0.3f, 0.55f, new Color(0.035f, 0.05f, 0.085f), 1f);
            var bldg = Visuals.Lit(new Color(0.2f, 0.23f, 0.32f), 0.2f, 0.6f, new Color(0.15f, 0.18f, 0.27f), 1f);
            Material Neon(int d, Color c, float glow) { var m = Visuals.Lit(c * 0.25f, 0f, 0.5f, c, glow); Track(d, m, false); return m; }
            Material GlowM(int d, Color c, float i) { var m = Visuals.Glow(c, i, 0.6f); Track(d, m, true); return m; }

            // base slab with a square opening over the underground (four pieces around it)
            float W = 160f, D = 110f, hole = 34f;
            Part(PrimitiveType.Cube, root, new Vector3(-(W + hole) / 4f, -0.6f, 0f), new Vector3((W - hole) / 2f, 1f, D), dark);
            Part(PrimitiveType.Cube, root, new Vector3((W + hole) / 4f, -0.6f, 0f), new Vector3((W - hole) / 2f, 1f, D), dark);
            Part(PrimitiveType.Cube, root, new Vector3(0f, -0.6f, (D + hole) / 4f), new Vector3(hole, 1f, (D - hole) / 2f), dark);
            Part(PrimitiveType.Cube, root, new Vector3(0f, -0.6f, -(D + hole) / 4f), new Vector3(hole, 1f, (D - hole) / 2f), dark);
            // faint street grid lines on the slab
            var gridM = Visuals.Glow(new Color(0.2f, 0.55f, 0.8f), 0.35f, 0.5f);
            for (float x = -W / 2f + 10f; x < W / 2f; x += 10f)
                if (Mathf.Abs(x) > hole / 2f) Part(PrimitiveType.Cube, root, new Vector3(x, -0.08f, 0f), new Vector3(0.12f, 0.02f, D - 2f), gridM);
            for (float z = -D / 2f + 10f; z < D / 2f; z += 10f)
                if (Mathf.Abs(z) > hole / 2f) Part(PrimitiveType.Cube, root, new Vector3(0f, -0.08f, z), new Vector3(W - 2f, 0.02f, 0.12f), gridM);

            // ---- 0: Level 1 - the old lab and its three sections on the ground
            var acc0 = MapAccent[0];
            var neon0 = Neon(0, acc0, 2.2f);
            var labM = Neon(0, Visuals.Cyan, 1.6f);
            Part(PrimitiveType.Cylinder, root, LabPos + new Vector3(0f, 0.4f, 0f), new Vector3(9f, 0.4f, 9f), bldg);
            Part(PrimitiveType.Sphere, root, LabPos + new Vector3(0f, 0.8f, 0f), new Vector3(7f, 4.5f, 7f), Visuals.Lit(new Color(0.18f, 0.25f, 0.34f), 0.6f, 0.9f, new Color(0.06f, 0.12f, 0.18f), 1f));
            Part(PrimitiveType.Cylinder, root, LabPos + new Vector3(0f, 0.85f, 0f), new Vector3(9.4f, 0.06f, 9.4f), labM);
            for (int s = 0; s < 3; s++)
            {
                var c = SectionPos[s];
                for (int gx = 0; gx < 5; gx++)
                    for (int gz = 0; gz < 4; gz++)
                    {
                        float h = 1f + (float)rnd.NextDouble() * 5f;
                        var p = c + new Vector3((gx - 2f) * 3.4f, h / 2f, (gz - 1.5f) * 3.4f);
                        Part(PrimitiveType.Cube, root, p, new Vector3(2.3f, h, 2.3f), bldg);
                        Part(PrimitiveType.Cube, root, p + new Vector3(0f, h / 2f + 0.06f, 0f), new Vector3(2.35f, 0.12f, 2.35f), neon0);
                    }
            }
            var tubeM = GlowM(0, Visuals.Cyan, 1.4f);
            Ring(root, LabPos + new Vector3(0f, 1.2f, 0f), 21f, 40, 0.5f, tubeM);

            // ---- 1: Level 2 - Skyline decks at three heights, on pillars, glass elevator between them
            var acc1 = MapAccent[1];
            var neon1 = Neon(1, acc1, 2.4f);
            for (int k = 0; k < DeckPos.Length; k++)
            {
                var c = DeckPos[k];
                Part(PrimitiveType.Cube, root, c, new Vector3(16f, 0.6f, 9f), bldg);
                Part(PrimitiveType.Cube, root, c + new Vector3(0f, 0.33f, 4.5f), new Vector3(16f, 0.08f, 0.15f), neon1);
                Part(PrimitiveType.Cube, root, c + new Vector3(0f, 0.33f, -4.5f), new Vector3(16f, 0.08f, 0.15f), neon1);
                foreach (var px in new[] { -6.5f, 6.5f })
                    foreach (var pz in new[] { -3f, 3f })
                        Part(PrimitiveType.Cube, root, new Vector3(c.x + px, c.y / 2f, c.z + pz), new Vector3(0.7f, c.y, 0.7f), dark);
                for (int t = 0; t < 4; t++)
                {
                    float h = 1.5f + (float)rnd.NextDouble() * 3.5f;
                    var p = c + new Vector3(-5f + t * 3.4f, 0.3f + h / 2f, (t % 2 == 0 ? 1.6f : -1.6f));
                    Part(PrimitiveType.Cube, root, p, new Vector3(2f, h, 2f), bldg);
                    Part(PrimitiveType.Cube, root, p + new Vector3(0f, h / 2f + 0.05f, 0f), new Vector3(2.05f, 0.1f, 2.05f), neon1);
                }
            }
            var glassM = GlowM(1, new Color(0.55f, 0.9f, 1f), 0.9f);
            var elev = (DeckPos[0] + DeckPos[2]) / 2f + new Vector3(0f, 0f, -6f);
            Part(PrimitiveType.Cylinder, root, new Vector3(elev.x, 9f, elev.z), new Vector3(1.6f, 9f, 1.6f), glassM);

            // ---- 2: Level 3 - the amusement park in the middle
            var acc2 = MapAccent[2];
            var grass = Visuals.Lit(new Color(0.1f, 0.32f, 0.14f), 0f, 0.25f, new Color(0.03f, 0.12f, 0.05f), 1f);
            var neon2 = Neon(2, acc2, 2f);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, -0.1f, 0f), new Vector3(24f, 0.2f, 24f), grass);
            Ring(root, new Vector3(0f, 0.15f, 0f), 12.2f, 48, 0.25f, neon2);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.5f, 0f), new Vector3(5f, 0.5f, 5f), Visuals.Lit(new Color(0.5f, 0.45f, 0.4f), 0f, 0.4f, new Color(0.15f, 0.12f, 0.1f), 1f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 2.6f, 0f), new Vector3(5.6f, 0.25f, 5.6f), Neon(2, new Color(1f, 0.25f, 0.3f), 1.4f));
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 3.1f, 0f), new Vector3(5.2f, 1.6f, 5.2f), Visuals.Lit(new Color(0.85f, 0.85f, 0.85f), 0f, 0.4f, new Color(0.25f, 0.25f, 0.27f), 1f));
            var leaf = Visuals.Lit(new Color(0.12f, 0.45f, 0.18f), 0f, 0.3f, new Color(0.04f, 0.16f, 0.06f), 1f);
            for (int t = 0; t < 18; t++)
            {
                float an = t / 18f * Mathf.PI * 2f, r = 8.5f + (t % 3) * 0.9f;
                var p = new Vector3(Mathf.Cos(an) * r, 0f, Mathf.Sin(an) * r);
                Part(PrimitiveType.Sphere, root, p + new Vector3(0f, 1.2f, 0f), Vector3.one * (1.4f + (t % 2) * 0.5f), leaf);
            }
            var wheelM = Neon(2, acc2, 2.6f);
            for (int t = 0; t < 16; t++)
            {
                float an = t / 16f * Mathf.PI * 2f;
                Part(PrimitiveType.Cube, root, new Vector3(6.5f, 4f + Mathf.Sin(an) * 3.2f, 6.5f + Mathf.Cos(an) * 3.2f), Vector3.one * 0.45f, wheelM);
            }

            // ---- 3: Level 4 - the Data Core / Bio-Lab under the park, and the shaft down to it
            var leak = MapAccent[3];
            Part(PrimitiveType.Cylinder, root, CorePos + new Vector3(0f, -1.2f, 0f), new Vector3(30f, 0.3f, 30f), Visuals.Lit(new Color(0.05f, 0.1f, 0.07f), 0.2f, 0.5f, new Color(0.02f, 0.07f, 0.04f), 1f));
            Part(PrimitiveType.Sphere, root, CorePos + new Vector3(0f, 1.5f, 0f), Vector3.one * 4.2f, GlowM(3, leak, 2.6f));
            var neon3 = Neon(3, leak, 2.4f);
            for (int k = 0; k < 4; k++)
            {
                float an = (45f + k * 90f) * Mathf.Deg2Rad;
                var p = CorePos + new Vector3(Mathf.Cos(an) * 9.5f, 0.6f, Mathf.Sin(an) * 9.5f);
                Part(PrimitiveType.Cube, root, p, new Vector3(5.5f, 3f, 5.5f), bldg);
                Part(PrimitiveType.Cube, root, p + new Vector3(0f, 1.56f, 0f), new Vector3(5.6f, 0.12f, 5.6f), neon3);
            }
            Ring(root, CorePos + new Vector3(0f, -0.9f, 0f), 13.5f, 48, 0.3f, neon3);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, -5f, 0f), new Vector3(0.8f, 5.5f, 0.8f), GlowM(3, leak, 1.8f));

            // ---- 4: the Nexus spire
            var acc4 = MapAccent[4];
            Part(PrimitiveType.Cylinder, root, NexusPos + new Vector3(0f, 0.3f, 0f), new Vector3(10f, 0.3f, 10f), bldg);
            Part(PrimitiveType.Cube, root, NexusPos + new Vector3(0f, 14f, 0f), new Vector3(2.4f, 28f, 2.4f), Visuals.Lit(new Color(0.2f, 0.21f, 0.27f), 0.6f, 0.8f, new Color(0.08f, 0.08f, 0.11f), 1f));
            var neon4 = Neon(4, acc4, 2.4f);
            for (int k = 0; k < 4; k++) Ring(root, NexusPos + new Vector3(0f, 6f + k * 6f, 0f), 2.6f + (3 - k) * 0.6f, 20, 0.22f, neon4);

            // ---- tubes from every district to the park (one connected city)
            var link = GlowM(2, Visuals.Cyan, 1.1f);
            Tube(root, LabPos + new Vector3(10f, 1.2f, 2f), new Vector3(-12f, 1.2f, 0f), 0.4f, link);
            Tube(root, DeckPos[0] + new Vector3(-8f, -5.5f, -3f), new Vector3(7f, 1.2f, 9f), 0.4f, link);
            Tube(root, NexusPos + new Vector3(-5f, 1.2f, 5f), new Vector3(8f, 1.2f, -9f), 0.4f, link);

            // camera that renders only the model
            var camGo = new GameObject("CityMap3DCamera");
            camGo.transform.SetParent(root, false);
            mapCam = camGo.AddComponent<Camera>();
            mapCam.cullingMask = 1 << Map3DLayer;
            mapCam.clearFlags = CameraClearFlags.SolidColor;
            mapCam.backgroundColor = new Color(0.008f, 0.012f, 0.025f, 1f);
            mapCam.fieldOfView = 30f;
            mapCam.nearClipPlane = 1f; mapCam.farClipPlane = 600f;
            var data = mapCam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
            // WebGL: the plainest render texture (no MSAA, no HDR) - the most widely supported setup in browsers
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            mapRT = new RenderTexture(RTW, RTH, 24, RenderTextureFormat.ARGB32) { name = "CityMap3D", antiAliasing = web ? 1 : 2 };
            mapRT.Create();
            if (web) { mapCam.allowMSAA = false; mapCam.allowHDR = false; }
            mapCam.targetTexture = mapRT;
            var lightGo = new GameObject("CityMap3DLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localRotation = Quaternion.Euler(55f, -30f, 0f);
            var key = lightGo.AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 1.4f; key.color = new Color(0.78f, 0.85f, 1f);
            key.cullingMask = 1 << Map3DLayer; key.shadows = LightShadows.None;
            var fillGo = new GameObject("CityMap3DFill");
            fillGo.transform.SetParent(root, false);
            fillGo.transform.localRotation = Quaternion.Euler(35f, 150f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = 0.55f; fill.color = new Color(0.55f, 0.6f, 0.9f);
            fill.cullingMask = 1 << Map3DLayer; fill.shadows = LightShadows.None;

            SetLayer(root, Map3DLayer);
            if (cam != null) cam.cullingMask &= ~(1 << Map3DLayer);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l != key && l != fill) l.cullingMask &= ~(1 << Map3DLayer);   // the level's lights do not light the model
            UpdateMapCamera();
        }

        bool MapLooksBlack()
        {
            var prev = RenderTexture.active;
            var probe = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            float max = 0f;
            try
            {
                RenderTexture.active = mapRT;
                probe.ReadPixels(new Rect(RTW / 2 - 32, RTH / 2 - 32, 64, 64), 0, 0);
                probe.Apply();
                foreach (var c in probe.GetPixels32()) max = Mathf.Max(max, (c.r + c.g + c.b) / 765f);
            }
            catch { max = 1f; }   // cannot tell: keep the 3D map
            finally { RenderTexture.active = prev; Destroy(probe); }
            return max < 0.03f;
        }

        void Track(int d, Material m, bool glow)
        {
            mapGlows[d].Add(new MapGlow { m = m, glow = glow, e = glow ? Color.black : m.GetColor("_EmissionColor"), i = glow ? m.GetFloat("_Intensity") : 0f });
        }

        static GameObject Part(PrimitiveType type, Transform root, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = Visuals.Shape(type, type.ToString(), root, pos, scale, mat);
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        static void Ring(Transform root, Vector3 c, float radius, int n, float thick, Material m)
        {
            float seg = 2f * Mathf.PI * radius / n * 1.05f;
            for (int i = 0; i < n; i++)
            {
                float an = i / (float)n * Mathf.PI * 2f;
                var go = Part(PrimitiveType.Cube, root, c + new Vector3(Mathf.Cos(an) * radius, 0f, Mathf.Sin(an) * radius), new Vector3(thick, thick, seg), m);
                go.transform.localRotation = Quaternion.Euler(0f, -an * Mathf.Rad2Deg, 0f);
            }
        }

        static void Tube(Transform root, Vector3 a, Vector3 b, float r, Material m)
        {
            var go = Part(PrimitiveType.Cylinder, root, (a + b) / 2f, new Vector3(r * 2f, (b - a).magnitude / 2f, r * 2f), m);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }

        void DestroyCityMap3D()
        {
            if (map3D != null) Destroy(map3D);
            map3D = null; mapCam = null;
            if (mapRT != null) { mapRT.Release(); Destroy(mapRT); mapRT = null; }
        }

        // ---------------------------------------------------------------- per frame

        /// <summary>Gentle sway around the city; ENTER zooms into the selected district (mapZoom 0..1).</summary>
        void UpdateMapCamera()
        {
            if (mapCam == null) return;
            // WebGL safety net: if the model's render texture is still black after a few frames (a browser that
            // cannot render it), fall back to the flat 2D map instead of showing an empty box
            if (Application.platform == RuntimePlatform.WebGLPlayer && ++mapFrames == 12 && MapLooksBlack())
            {
                Debug.LogWarning("[CityMap3D] render texture is black in this browser - using the 2D map");
                DestroyCityMap3D();
                return;
            }
            mapSway += Time.deltaTime;
            float yaw = Mathf.Sin(mapSway * 0.18f) * 7f;
            var focus = Vector3.Lerp(new Vector3(-13f, 2f, 3f), D3Center[selected], Smooth(mapZoom));
            float dist = Mathf.Lerp(168f, 55f, Smooth(mapZoom));
            var rot = Quaternion.Euler(44f, yaw, 0f);
            mapCam.transform.localPosition = focus + rot * new Vector3(0f, 0f, -dist);
            mapCam.transform.localRotation = rot;

            // district state on the model: no signal = dark, locked = dim, restored = brighter
            for (int d = 0; d < mapGlows.Length; d++)
            {
                int st = DistrictState(d);
                float k = st == 2 ? 0.22f : st == 1 ? 0.5f : st == 3 ? 1.35f : 1f;
                if (d == selected && st != 2) k *= 1.15f + 0.25f * Mathf.Sin(Time.time * 4f);
                foreach (var g in mapGlows[d])
                {
                    if (g.m == null) continue;
                    if (g.glow) g.m.SetFloat("_Intensity", g.i * k);
                    else g.m.SetColor("_EmissionColor", g.e * k);
                }
            }
        }

        /// <summary>Model point (relative to the map origin) to a point inside R (GUI space).</summary>
        Vector2 MapProject(Vector3 p, Rect R)
        {
            var v = mapCam.WorldToViewportPoint(Map3DOrigin + p);
            return new Vector2(R.x + v.x * R.width, R.y + (1f - v.y) * R.height);
        }

        Rect MapProjectBox(Vector3 c, Vector3 half, Rect R)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var p = MapProject(c + new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z), R);
                x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
            }
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }

        /// <summary>Nearest district in the pressed direction on screen (arrow keys).</summary>
        int MapNeighbour3D(int from, Vector2 dir)
        {
            if (!Map3DReady) return MapNeighbour(from, dir);
            var R = new Rect(0f, 0f, RTW, RTH);
            int best = from; float bestScore = float.MaxValue;
            var a = MapProject(D3Center[from], R);
            for (int i = 0; i < D3Center.Length; i++)
            {
                if (i == from) continue;
                var d = MapProject(D3Center[i], R) - a;
                float len = d.magnitude; if (len < 1f) continue;
                float cos = Vector2.Dot(d / len, dir);
                if (cos < 0.3f) continue;
                float score = len * (2f - cos);
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        void DrawMap3DContents(Rect R, float a, float ui)
        {
            if (Event.current.type == EventType.Repaint) UpdateMapCamera();   // once per frame, not per GUI event
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(R, mapRT, ScaleMode.StretchToFill, false);
            GUI.color = new Color(0.5f, 0.85f, 1f, 0.04f * a);
            GUI.DrawTextureWithTexCoords(R, noiseTex, new Rect(Time.time * 0.02f, 0f, R.width / 256f, R.height / 256f));

            // selection brackets around the projected district (Level 1: each section)
            int st = DistrictState(selected);
            var c = st == 0 ? Visuals.NeonYellow : new Color(0.85f, 0.87f, 0.9f);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 5f);
            float shake = Time.time - shakeAt < 0.35f ? Mathf.Sin((Time.time - shakeAt) * 60f) * 8f * (1f - (Time.time - shakeAt) / 0.35f) : 0f;
            var bc = new Color(c.r, c.g, c.b, pulse * ui);
            var boxes = new List<Rect>();
            if (selected == 0) for (int s = 0; s < 3; s++) boxes.Add(MapProjectBox(SectionPos[s] + new Vector3(0f, 3f, 0f), new Vector3(9f, 3f, 7.5f), R));
            else boxes.Add(MapProjectBox(D3Center[selected], D3Half[selected], R));
            foreach (var b0 in boxes)
            {
                var b = b0; b.x += shake;
                float L = Mathf.Min(26f, b.width * 0.3f), th = 3f;
                Box(new Rect(b.x, b.y, L, th), bc); Box(new Rect(b.x, b.y, th, L), bc);
                Box(new Rect(b.xMax - L, b.y, L, th), bc); Box(new Rect(b.xMax - th, b.y, th, L), bc);
                Box(new Rect(b.x, b.yMax - th, L, th), bc); Box(new Rect(b.x, b.yMax - L, th, L), bc);
                Box(new Rect(b.xMax - L, b.yMax - th, L, th), bc); Box(new Rect(b.xMax - th, b.yMax - L, th, L), bc);
            }

            // labels above each district; click a district to select it, click it again to start
            for (int i = 0; i < 5; i++)
            {
                int s = DistrictState(i);
                var top = MapProject(D3Center[i] + new Vector3(0f, D3Half[i].y + (i == 3 ? 0f : 2f), 0f), R);
                if (i == 3) top = MapProject(CorePos + new Vector3(16f, 0f, -14f), R);   // underground: label beside the cut-away
                var acc = s == 0 || s == 3 ? MapAccent[i] : new Color(0.6f, 0.63f, 0.7f);
                GUI.color = new Color(1f, 1f, 1f, ui * (i == selected ? 1f : 0.85f));
                mLabel.normal.textColor = s == 2 ? new Color(0.55f, 0.58f, 0.64f) : Color.white;
                string name = (s == 2 ? "SIGNAL LOST" : MapNames[i]) + (i == 3 ? "  ·  UNDERGROUND" : i == 1 ? "  ·  ELEVATED" : "");
                var lr = new Rect(top.x - 10f, top.y - 40f, 360f, 20f);
                Box(new Rect(lr.x - 6f, lr.y - 2f, mLabel.CalcSize(new GUIContent(name)).x + 50f, 40f), new Color(0f, 0f, 0f, 0.45f * ui));
                GUI.color = new Color(1f, 1f, 1f, ui * (i == selected ? 1f : 0.85f));
                GUI.Label(lr, $"<color=#{HexOf(acc)}>{i + 1:00}</color>  {name}", mLabel);
                string chip = s == 0 ? "AVAILABLE" : s == 1 ? "LOCKED" : s == 3 ? "POWER RESTORED" : "NO SIGNAL";
                GUI.Label(new Rect(lr.x + 28f, lr.y + 18f, 300f, 16f), chip, mLabelSmall);

                var hit = i == 0 ? MapProjectBox(LabPos, D3Half[0], R) : MapProjectBox(D3Center[i], D3Half[i], R);
                var e = Event.current;
                if (ui > 0.5f && e.type == EventType.MouseDown && e.button == 0 && (hit.Contains(e.mousePosition) || lr.Contains(e.mousePosition)))
                {
                    e.Use();
                    if (i == selected) mapClickStart = true;
                    else { selected = i; selectAt = Time.time; IntroAudio.Tick(); }
                }
            }
            string[] sec = { "A  START", "B", "C  GENERATOR" };
            for (int s = 0; s < 3; s++)
            {
                var p = MapProject(SectionPos[s] + new Vector3(0f, 7f, 0f), R);
                GUI.color = new Color(1f, 1f, 1f, 0.8f * ui);
                GUI.Label(new Rect(p.x - 30f, p.y - 8f, 140f, 16f), sec[s], mLabelSmall);
            }
            {
                var p = MapProject(LabPos + new Vector3(0f, 5f, 0f), R);
                GUI.color = new Color(1f, 1f, 1f, 0.7f * ui);
                GUI.Label(new Rect(p.x - 20f, p.y - 8f, 140f, 16f), "THE LAB", mLabelSmall);
            }

            // you are here
            int cur = Mathf.Clamp(level != null ? level.levelNumber - 1 : 0, 0, 4);
            {
                var p = MapProject(cur == 0 ? SectionPos[CurSection] + new Vector3(0f, 6.5f, 0f) : D3Center[cur], R);
                float r = 7f + 5f * ((Time.time * 1.2f) % 1f);
                var y = Visuals.NeonYellow;
                Box(new Rect(p.x - r, p.y - r, r * 2f, r * 2f), new Color(y.r, y.g, y.b, 0.25f * (1f - (Time.time * 1.2f) % 1f) * a));
                Box(new Rect(p.x - 5f, p.y - 5f, 10f, 10f), new Color(y.r, y.g, y.b, a));
                GUI.color = new Color(1f, 1f, 1f, ui);
                GUI.Label(new Rect(p.x + 10f, p.y - 8f, 160f, 16f), $"<color=#{HexOf(y)}>PC MAN</color>", mLabelSmall);
            }
            GUI.color = Color.white;
        }
    }
}
