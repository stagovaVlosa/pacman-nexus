using System.Collections.Generic;
using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Level 3 THE RING LINE (7 Dec): the middle of the ring maze ('V' cells, not walkable) is the city itself, seen
    /// from the railway that circles it. A miniature of the City Map, in the same places:
    ///   west  = Neon Outskirts (low lit houses, magenta neon)       north = Skyline District (glass towers, a sky bridge)
    ///   east  = Data Core (dark factory halls, green power lines)    south = the Ring Line's central station canopy
    ///   centre = the dead Nexus core (dark spire, red core, cyan glass tube ring + orange metro ring around it).
    /// Heights stay low near the edges so the walkways behind them stay visible; every group is a "Building_" child of
    /// the Walls root, so BuildingFader fades it when it hides Pac-Man or a Bug. Flat glowing labels name the districts.
    /// </summary>
    public static partial class RealisticCity
    {
        static void BuildRingCityView(LevelBuilder level, Transform wallsRoot)
        {
            if (level.ViewCells.Count == 0) return;
            EnsureMaterials();
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (var c in level.ViewCells)
            {
                x0 = Mathf.Min(x0, c.x); y0 = Mathf.Min(y0, c.y); x1 = Mathf.Max(x1, c.x); y1 = Mathf.Max(y1, c.y);
            }
            float cs = level.cellSize;
            // world helpers: grid x/y (y = row, 0 = north) -> world
            Vector3 W(float gx, float gy, float h = 0f) => new Vector3(gx * cs, h, (level.Height - 1 - gy) * cs);
            var rng = new System.Random(3107);
            float w = x1 - x0 + 1, d = y1 - y0 + 1;
            float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f;

            // base: dark city ground with a faint street grid, slightly raised
            {
                var root = Group(wallsRoot, "Building_view_ground", W(cx, cy));
                var b = new BuildingParts(root.position);
                var gc = W(cx, cy, 0.02f);
                b.Get(concreteMat).Box(gc, new Vector3(w * cs, 0.04f, d * cs), 2f);
                var street = SignMat(Hex("#1E3A5C"));
                for (float gx = x0 + 2.5f; gx < x1; gx += 3f)
                    b.Get(street).Box(W(gx, cy, 0.045f), new Vector3(0.04f, 0.01f, d * cs - 0.3f), 1f);
                for (float gy = y0 + 2.5f; gy < y1; gy += 3f)
                    b.Get(street).Box(W(cx, gy, 0.045f), new Vector3(w * cs - 0.3f, 0.01f, 0.04f), 1f);
                b.Finish(root);
            }

            float westEnd = x0 + w * 0.26f, eastStart = x1 - w * 0.26f;

            // WEST: Neon Outskirts - low houses with lit windows, magenta neon on the roofs
            for (float gy = y0 + 0.6f; gy < y1 - 0.4f; gy += 1.6f)
                for (float gx = x0 + 0.6f; gx < westEnd - 0.4f; gx += 1.6f)
                {
                    if (rng.NextDouble() < 0.15) continue;
                    float h = Range(rng, 0.35f, 0.95f);
                    var root = Group(wallsRoot, $"Building_view_out_{gx:0}_{gy:0}", W(gx + 0.6f, gy + 0.6f));
                    var b = new BuildingParts(root.position);
                    var c = W(gx + 0.6f, gy + 0.6f, h / 2f);
                    var s = new Vector3(1.1f * cs, h, 1.1f * cs);
                    var m = rng.NextDouble() < 0.5 ? brickMats[rng.Next(brickMats.Length)] : officeMats[rng.Next(officeMats.Length)];
                    b.Get(m).Sides(c, s, 2f, 2f, rng.Next(8) * 0.25f);
                    b.Get(roofMat).Top(c, s, 2f);
                    if (rng.NextDouble() < 0.5)
                        b.Get(SignMat(rng.NextDouble() < 0.7 ? Hex("#FF4FD8") : Hex("#19E3FF"))).Box(c + Vector3.up * (h / 2f + 0.03f), new Vector3(0.7f * cs, 0.04f, 0.06f), 1f);
                    b.Finish(root);
                }

            // EAST: Data Core - dark factory halls with glowing green power strips, two chimneys
            for (float gy = y0 + 0.5f; gy < y1 - 0.6f; gy += 2.3f)
                for (float gx = eastStart + 0.4f; gx < x1 - 0.6f; gx += 2.6f)
                {
                    float h = Range(rng, 0.5f, 1.2f);
                    var root = Group(wallsRoot, $"Building_view_data_{gx:0}_{gy:0}", W(gx + 1f, gy + 0.9f));
                    var b = new BuildingParts(root.position);
                    var c = W(gx + 1f, gy + 0.9f, h / 2f);
                    var s = new Vector3(2.1f * cs, h, 1.8f * cs);
                    b.Get(darkMetalMat).Sides(c, s, 2f, 2f, 0f);
                    b.Get(concreteMat).Top(c, s, 2f);
                    var green = SignMat(Hex("#3DFF9A"));
                    b.Get(green).Box(c + Vector3.up * (h / 2f + 0.02f), new Vector3(s.x * 0.85f, 0.03f, 0.05f), 1f);
                    b.Get(green).Box(c + new Vector3(0f, -h * 0.2f, -s.z / 2f - 0.01f), new Vector3(s.x * 0.9f, 0.04f, 0.02f), 1f);
                    if (rng.NextDouble() < 0.35)
                    {
                        b.Get(metalMat).Prism(c + new Vector3(s.x * 0.3f, h / 2f, 0f), 0.16f, 1.1f, 8);
                        b.Get(green).Box(c + new Vector3(s.x * 0.3f, h / 2f + 1.12f, 0f), new Vector3(0.34f, 0.04f, 0.34f), 1f);
                    }
                    b.Finish(root);
                }

            // NORTH: Skyline District - slim glass towers along the far edge, one sky bridge
            float skyEnd = y0 + d * 0.32f;
            var towerTops = new List<Vector3>();
            for (float gx = westEnd + 0.5f; gx < eastStart - 0.8f; gx += 1.9f)
            {
                float gy = y0 + Range(rng, 1.4f, 2.2f);
                float h = Range(rng, 1.8f, 3.0f);
                var root = Group(wallsRoot, $"Building_view_sky_{gx:0}", W(gx + 0.6f, gy));
                var b = new BuildingParts(root.position);
                var c = W(gx + 0.6f, gy, h / 2f);
                var s = new Vector3(1.0f * cs, h, 1.0f * cs);
                b.Get(glassMats[rng.Next(glassMats.Length)]).Sides(c, s, 2f, 2f, rng.Next(8) * 0.25f);
                b.Get(roofMat).Top(c, s, 2f);
                b.Get(SignMat(Hex("#FFB36B"))).Box(c + Vector3.up * (h / 2f + 0.02f), new Vector3(0.9f * cs, 0.03f, 0.9f * cs), 1f);
                b.Finish(root);
                towerTops.Add(W(gx + 0.6f, gy, h * 0.7f));
            }
            if (towerTops.Count >= 4)
            {
                var a = towerTops[1]; var e = towerTops[2];
                var root = Group(wallsRoot, "Building_view_skybridge", (a + e) / 2f);
                var b = new BuildingParts(root.position);
                float bh = Mathf.Min(a.y, e.y);
                b.Get(concreteMat).Box(new Vector3((a.x + e.x) / 2f, bh, a.z), new Vector3(Mathf.Abs(e.x - a.x), 0.08f, 0.3f), 1f);
                b.Get(SignMat(Hex("#FFB36B"))).Box(new Vector3((a.x + e.x) / 2f, bh + 0.05f, a.z - 0.16f), new Vector3(Mathf.Abs(e.x - a.x), 0.02f, 0.02f), 1f);
                b.Finish(root);
            }

            // SOUTH: the Ring Line's central station canopy (orange like every Ring Line marking)
            {
                float gy = y1 - 1.6f;
                var root = Group(wallsRoot, "Building_view_station", W(cx, gy));
                var b = new BuildingParts(root.position);
                var c = W(cx, gy, 0.35f);
                var s = new Vector3((eastStart - westEnd - 1f) * cs, 0.06f, 1.8f * cs);
                b.Get(glassDarkMat).Box(c, s, 1f);
                b.Get(SignMat(RingLine.RingColor)).Box(c + new Vector3(0f, 0.04f, -s.z / 2f), new Vector3(s.x, 0.04f, 0.05f), 1f);
                b.Get(SignMat(RingLine.RingColor)).Box(c + new Vector3(0f, 0.04f, s.z / 2f), new Vector3(s.x, 0.04f, 0.05f), 1f);
                for (float px = -s.x / 2f + 0.5f; px < s.x / 2f; px += 2f)
                    b.Get(darkMetalMat).Box(c + new Vector3(px, -0.18f, 0f), new Vector3(0.06f, 0.36f, 0.06f), 1f);
                b.Finish(root);
            }

            // CENTRE: the dead Nexus core
            {
                var centre = W(cx, cy + 0.3f);
                var root = Group(wallsRoot, "Building_view_nexus", centre);
                var b = new BuildingParts(root.position);
                b.Get(darkMetalMat).Prism(centre, 2.6f, 0.18f, 24);
                b.Get(concreteMat).Prism(centre + Vector3.up * 0.18f, 1.7f, 0.25f, 20);
                b.Get(darkMetalMat).Prism(centre + Vector3.up * 0.43f, 0.55f, 1.9f, 12);
                b.Get(SignMat(Visuals.CorruptedRed)).Prism(centre + Vector3.up * 2.33f, 0.3f, 0.12f, 12);
                b.Finish(root);
                // rings: cyan glass tube ring and orange metro ring, like on the City Map
                var mb = new MeshBuilder();
                mb.Tube(MeshBuilder.Circle(3.3f, 48, centre + Vector3.up * 0.25f, MeshBuilder.Flat), 0.07f, 8, true);
                Visuals.MeshPart("TubeRing", root, mb.ToMesh("NexusTubeRing"), Visuals.GetMaterial(Visuals.Cyan * 0.5f, Visuals.Cyan, 2.4f)).transform.position = Vector3.zero;
                var mb2 = new MeshBuilder();
                mb2.Tube(MeshBuilder.Circle(2.85f, 48, centre + Vector3.up * 0.08f, MeshBuilder.Flat), 0.035f, 6, true);
                Visuals.MeshPart("MetroRing", root, mb2.ToMesh("NexusMetroRing"), SignMat(RingLine.RingColor)).transform.position = Vector3.zero;
                var l = new GameObject("CoreLight").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = centre + Vector3.up * 2.6f;
                l.type = LightType.Point; l.color = Visuals.CorruptedRed; l.range = 4f; l.intensity = 2.5f; l.shadows = LightShadows.None;
            }

            // district names lying on the city ground, readable from the play camera
            Label(wallsRoot.parent, "NEON OUTSKIRTS", W((x0 + westEnd) / 2f, y1 - 0.4f, 0.06f), Hex("#FF4FD8"));
            Label(wallsRoot.parent, "SKYLINE DISTRICT", W(cx, skyEnd + 0.4f, 0.06f), Hex("#FFB36B"));
            Label(wallsRoot.parent, "DATA CORE", W((eastStart + x1) / 2f, y1 - 0.4f, 0.06f), Hex("#3DFF9A"));
            Label(wallsRoot.parent, "THE NEXUS", W(cx, cy + 2.9f, 0.06f), Hex("#FFCA28"));
        }

        static Transform Group(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = pos;
            return t;
        }

        static Font labelFont;

        static void Label(Transform parent, string text, Vector3 pos, Color col)
        {
            if (labelFont == null) labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = string.Join(" ", text.ToCharArray()).Replace("   ", "  ");
            tm.font = labelFont;
            tm.fontSize = 64;
            tm.characterSize = 0.03f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = col;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = labelFont.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
