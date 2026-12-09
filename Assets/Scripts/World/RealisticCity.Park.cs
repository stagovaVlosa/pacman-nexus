using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nexus
{
    /// <summary>
    /// Level 3 "AMUSEMENT PARK" look (9 Dec 2026, user: "make the third level more like a park", reference image of a
    /// night fun park). Used instead of the city when the level theme is LevelTheme.AmusementPark and
    /// LevelBuilder.realisticLook is on. Same grid and gameplay as every level; Pac-Man and the Bugs are not touched.
    ///  - wall cells '#' are trimmed hedges (low, so the top-down camera sees every path) with a stone curb;
    ///    walls thicker than 2 cells become small sunken lawns with flowers;
    ///  - walkable cells are warm stone paving, lit by Victorian lamp posts; string lights over the entrance avenue;
    ///  - 'K' = the carousel in the middle (turns), 'F' = the two fountains;
    ///  - around the maze: iron fence with the FUN PARK entrance gate (south), food stalls, trees with fairy lights,
    ///    a ferris wheel (north-east), a roller coaster with a running train (north-west), a swing ride (north),
    ///    and the lit Nexus city far behind;
    ///  - night lighting: moonlight, warm lamps, purple/blue accents, soft bloom.
    /// Everything is generated in code (no downloaded assets). The old Underground look stays in RealisticCity.Underground.cs.
    /// </summary>
    public static partial class RealisticCity
    {
        static bool Park => CityVisuals.CurrentTheme == LevelTheme.AmusementPark;

        const float HedgeH = 0.6f, HedgeIn = 0.1f;

        static Material pkHedge, pkGrass, pkPaving, pkCurb, pkIron, pkGold, pkBulb, pkBulbPink, pkBulbBlue, pkStoneWhite,
            pkRed, pkWhite, pkRoofUnder, pkWood, pkTrunk, pkLeaf, pkLeaf2, pkWater, pkJet, pkNeonViolet, pkNeonBlue,
            pkSteel, pkCoasterRail, pkHorse, pkSeatBlue, pkSign;
        static Material[] pkFlowers, pkCabins;

        // ------------------------------------------------------------------ materials

        static void EnsureParkMaterials()
        {
            EnsureMaterials();
            if (pkHedge != null) return;
            pkHedge = Pbr("ParkHedge", MakeHedge(81), Color.white);
            pkGrass = Pbr("ParkGrass", MakeGrass(82), Color.white);
            pkPaving = Pbr("ParkPaving", MakePaving(83), Color.white);
            pkCurb = Plain("ParkCurb", Hex("#A39887"), 0f, 0.35f);
            pkIron = Plain("ParkIron", Hex("#1A1D22"), 0.7f, 0.5f);
            pkGold = Plain("ParkGold", Hex("#C99A3C"), 0.85f, 0.7f, Hex("#FFB040") * 0.25f);
            pkBulb = Plain("ParkBulb", Hex("#FFE7B8"), 0f, 0.5f, Hex("#FFC26A") * 3.2f);
            pkBulbPink = Plain("ParkBulbPink", Hex("#FFC0E6"), 0f, 0.5f, Hex("#FF4FB8") * 3f);
            pkBulbBlue = Plain("ParkBulbBlue", Hex("#C8E6FF"), 0f, 0.5f, Hex("#3FA8FF") * 3f);
            pkStoneWhite = Plain("ParkStoneWhite", Hex("#B8B0A2"), 0f, 0.4f);
            pkRed = Plain("ParkRed", Hex("#C21E2C"), 0.1f, 0.55f, Hex("#FF2030") * 0.12f);
            pkWhite = Plain("ParkWhite", Hex("#F1EBDD"), 0f, 0.5f, Hex("#FFF1D8") * 0.1f);
            pkRoofUnder = Plain("ParkRoofUnder", Hex("#5A1218"), 0f, 0.4f, Hex("#FF9A50") * 0.15f);
            pkWood = Plain("ParkWood", Hex("#6B4026"), 0f, 0.35f);
            pkTrunk = Plain("ParkTrunk", Hex("#3B2A1E"), 0f, 0.25f);
            pkLeaf = Plain("ParkLeaf", Hex("#1E4A26"), 0f, 0.2f);
            pkLeaf2 = Plain("ParkLeaf2", Hex("#2C5E2C"), 0f, 0.2f);
            pkWater = Plain("ParkWater", Hex("#0A2A55"), 0.2f, 0.95f, Hex("#1E7BFF") * 0.55f);
            pkJet = Plain("ParkJet", Hex("#BFE8FF"), 0f, 0.9f, Hex("#7CC8FF") * 1.8f);
            pkNeonViolet = Plain("ParkNeonViolet", Hex("#D8B8FF"), 0f, 0.5f, Hex("#A050FF") * 3.2f);
            pkNeonBlue = Plain("ParkNeonBlue", Hex("#BFE0FF"), 0f, 0.5f, Hex("#3C8CFF") * 2.6f);
            pkSteel = Plain("ParkSteel", Hex("#C9CDD4"), 0.8f, 0.6f);
            pkCoasterRail = Plain("ParkCoasterRail", Hex("#D02030"), 0.5f, 0.6f, Hex("#FF2A3A") * 0.35f);
            pkHorse = Plain("ParkHorse", Hex("#F4EEE2"), 0f, 0.55f);
            pkSeatBlue = Plain("ParkSeatBlue", Hex("#2A6BD8"), 0.2f, 0.5f);
            pkSign = Plain("ParkSign", Hex("#3A0A14"), 0f, 0.5f, Hex("#FF3A50") * 0.25f);
            pkFlowers = new[]
            {
                Plain("ParkFlowerPink", Hex("#FF6FAE"), 0f, 0.3f, Hex("#FF6FAE") * 0.25f),
                Plain("ParkFlowerYellow", Hex("#FFD54A"), 0f, 0.3f, Hex("#FFD54A") * 0.2f),
                Plain("ParkFlowerWhite", Hex("#F4F0E8"), 0f, 0.3f, Hex("#FFFFFF") * 0.15f),
                Plain("ParkFlowerViolet", Hex("#B07CFF"), 0f, 0.3f, Hex("#B07CFF") * 0.25f),
            };
            pkCabins = new[]
            {
                Plain("ParkCabinRed", Hex("#D8343F"), 0.2f, 0.6f, Hex("#FF4050") * 0.2f),
                Plain("ParkCabinYellow", Hex("#E8B92E"), 0.2f, 0.6f, Hex("#FFC830") * 0.2f),
                Plain("ParkCabinBlue", Hex("#2F74E0"), 0.2f, 0.6f, Hex("#3C8CFF") * 0.2f),
                Plain("ParkCabinGreen", Hex("#2FAE6A"), 0.2f, 0.6f, Hex("#30D080") * 0.2f),
            };
        }

        static TexSet MakeHedge(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    float big = Fbm(u, v, 8, 3, seed);
                    float leaf = Hash(x / 3, y / 3, seed + 1);
                    float n = big * 0.6f + leaf * 0.4f;
                    var col = Color.Lerp(Hex("#0E2613"), Hex("#3E7A36"), n);
                    if (Hash(x / 2, y / 2, seed + 2) > 0.93f) col = Color.Lerp(col, Hex("#6FA055"), 0.5f);   // light leaf tips
                    c.Set(x, y, col, n, 0f, 0.22f + leaf * 0.12f);
                }
            return c.Build(7f);
        }

        static TexSet MakeGrass(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    float n = Fbm(u, v, 6, 3, seed) * 0.6f + Hash(x, y / 3, seed) * 0.4f;
                    c.Set(x, y, Color.Lerp(Hex("#12291A"), Hex("#2E5A2C"), n), n, 0f, 0.12f);
                }
            return c.Build(3f);
        }

        /// <summary>Warm stone pavers in a running bond (the park paths).</summary>
        static TexSet MakePaving(int seed)
        {
            const int T = 256, RH = 32, BW = 48;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    int row = y / RH;
                    int sx = x + (row % 2) * (BW / 2);
                    int stone = sx / BW;
                    bool seam = y % RH < 2 || sx % BW < 2;
                    float tone = Hash(stone, row, seed);
                    float n = Fbm(u, v, 8, 3, seed) * 0.5f + Hash(x, y, seed) * 0.25f;
                    var col = Color.Lerp(Hex("#6A5A4A"), Hex("#A08A72"), tone * 0.6f + n * 0.4f);
                    if (seam) c.Set(x, y, col * 0.45f, 0.3f, 0f, 0.2f);
                    else c.Set(x, y, col, 0.8f + n * 0.2f, 0f, 0.38f + tone * 0.2f);
                }
            return c.Build(4f);
        }

        // ------------------------------------------------------------------ tiny mesh builder (any orientation)

        /// <summary>Flat-shaded triangle soup with world-projected UVs; winding is fixed from an outward hint.</summary>
        class PB
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> tri = new List<int>();
            public float tile = 1f;
            public bool Empty => v.Count == 0;

            Vector2 UV(Vector3 p, Vector3 nrm)
            {
                float ax = Mathf.Abs(nrm.x), ay = Mathf.Abs(nrm.y), az = Mathf.Abs(nrm.z);
                if (ay >= ax && ay >= az) return new Vector2(p.x, p.z) / tile;
                if (ax >= az) return new Vector2(p.z, p.y) / tile;
                return new Vector2(p.x, p.y) / tile;
            }

            void Add(Vector3 p, Vector3 nrm) { tri.Add(v.Count); v.Add(p); n.Add(nrm); uv.Add(UV(p, nrm)); }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 hint)
            {
                var f = Vector3.Cross(b - a, c - a);
                if (f.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(f, hint) < 0f) { var t = b; b = c; c = t; f = -f; }
                var nrm = f.normalized;
                Add(a, nrm); Add(b, nrm); Add(c, nrm);
            }

            /// <summary>Smooth triangle (own vertex normals), winding from the normals.</summary>
            public void TriS(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
            {
                var f = Vector3.Cross(b - a, c - a);
                if (f.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(f, na + nb + nc) < 0f) { (b, c) = (c, b); (nb, nc) = (nc, nb); }
                tri.Add(v.Count); v.Add(a); n.Add(na); uv.Add(UV(a, na));
                tri.Add(v.Count); v.Add(b); n.Add(nb); uv.Add(UV(b, nb));
                tri.Add(v.Count); v.Add(c); n.Add(nc); uv.Add(UV(c, nc));
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint) { Tri(a, b, c, hint); Tri(a, c, d, hint); }

            public void Box(Vector3 c, Vector3 s, Quaternion r)
            {
                for (int ax = 0; ax < 3; ax++)
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        int j = (ax + 1) % 3, k = (ax + 2) % 3;
                        Vector3 P(float pj, float pk)
                        {
                            var l = Vector3.zero; l[ax] = sg; l[j] = pj; l[k] = pk;
                            return c + r * Vector3.Scale(l, s * 0.5f);
                        }
                        var h = Vector3.zero; h[ax] = sg;
                        Quad(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), r * h);
                    }
            }

            public void Box(Vector3 c, Vector3 s) => Box(c, s, Quaternion.identity);

            /// <summary>Square beam from a to b (w across, h along 'up').</summary>
            public void Beam(Vector3 a, Vector3 b, float w, float h, Vector3 up)
            {
                var d = b - a;
                if (d.sqrMagnitude < 1e-8f) return;
                if (Mathf.Abs(Vector3.Dot(d.normalized, up.normalized)) > 0.98f) up = Mathf.Abs(d.normalized.x) < 0.9f ? Vector3.right : Vector3.forward;
                Box((a + b) * 0.5f, new Vector3(w, h, d.magnitude), Quaternion.LookRotation(d, up));
            }

            public void Beam(Vector3 a, Vector3 b, float w) => Beam(a, b, w, w, Vector3.up);

            /// <summary>Cylinder along 'axis' (default up) from 'b' for length h.</summary>
            public void Cyl(Vector3 b, float r, float h, int sides, bool caps = true, Quaternion? rot = null)
            {
                var q = rot ?? Quaternion.identity;
                var up = q * Vector3.up;
                var top = b + up * h;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    var d0 = q * new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                    var d1 = q * new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    var mid = (d0 + d1).normalized;
                    Quad(b + d0 * r, b + d1 * r, top + d1 * r, top + d0 * r, mid);
                    if (caps)
                    {
                        Tri(top, top + d0 * r, top + d1 * r, up);
                        Tri(b, b + d1 * r, b + d0 * r, -up);
                    }
                }
            }

            /// <summary>Cone (open bottom unless under=true).</summary>
            public void Cone(Vector3 b, float r, float h, int sides, int first = 0, int step = 1, bool under = false)
            {
                var apex = b + Vector3.up * h;
                for (int i = first; i < sides; i += step)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    var mid = (d0 + d1).normalized;
                    if (under) Tri(b + d0 * r, b + d1 * r, apex - Vector3.up * 0.02f, Vector3.down);
                    else Tri(b + d0 * r, b + d1 * r, apex, mid * h + Vector3.up * r);
                }
            }

            public void Sphere(Vector3 c, float r, int detail = 1, bool smooth = true, float squashY = 1f)
            {
                foreach (var f in MeshBuilder.IcoFaces(detail))
                {
                    var s = new Vector3(1f, squashY, 1f);
                    var a = c + Vector3.Scale(f[0], s) * r;
                    var b = c + Vector3.Scale(f[1], s) * r;
                    var d = c + Vector3.Scale(f[2], s) * r;
                    if (smooth) TriS(a, b, d, f[0], f[1], f[2]);
                    else Tri(a, b, d, f[0] + f[1] + f[2]);
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
        }

        /// <summary>One PB per material; Finish makes one renderer per material under 'parent'.</summary>
        class PP
        {
            readonly Dictionary<Material, PB> parts = new Dictionary<Material, PB>();
            public PB this[Material m]
            {
                get { if (!parts.TryGetValue(m, out var pb)) parts[m] = pb = new PB(); return pb; }
            }
            public void Finish(Transform parent, string name, bool shadows)
            {
                foreach (var p in parts)
                {
                    if (p.Value.Empty) continue;
                    var go = new GameObject(name + "_" + p.Key.name);
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = p.Value.ToMesh(go.name);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = p.Key;
                    mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
            }
        }

        static Vector3 PW(LevelBuilder l, float gx, float gy, float y = 0f) =>
            new Vector3(gx * l.cellSize, y, (l.Height - 1 - gy) * l.cellSize);

        // ------------------------------------------------------------------ maze: hedges, lawns, carousel, fountains

        static void BuildParkWalls(LevelBuilder level, Transform wallsRoot)
        {
            EnsureParkMaterials();
            float cs = level.cellSize, half = cs * 0.5f;
            var root = new GameObject("ParkHedges").transform;
            root.SetParent(level.transform, false);
            var pp = new PP();
            pp[pkHedge].tile = 1.2f;

            bool Feature(Vector2Int c) => level.FeatureCells.ContainsKey(c);
            bool Solid(Vector2Int c) => !level.InBounds(c) || !level.IsWalkable(c);
            bool Lawn(Vector2Int c)
            {
                if (!level.InBounds(c) || level.IsWalkable(c) || Feature(c)) return false;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var q = c + new Vector2Int(dx, dy);
                        if (!Solid(q) || (level.InBounds(q) && Feature(q))) return false;
                    }
                return true;
            }
            bool Hedge(Vector2Int c) => level.InBounds(c) && !level.IsWalkable(c) && !Feature(c) && !Lawn(c);
            (float x0, float x1, float z0, float z1) Ext(Vector2Int c)
            {
                var p = level.CellToWorld(c);
                float x0 = p.x - half, x1 = p.x + half, z0 = p.z - half, z1 = p.z + half;
                if (level.IsWalkable(c + E)) x1 -= HedgeIn;
                if (level.IsWalkable(c + W)) x0 += HedgeIn;
                if (level.IsWalkable(c + N)) z1 -= HedgeIn;
                if (level.IsWalkable(c + S)) z0 += HedgeIn;
                return (x0, x1, z0, z1);
            }

            var hedge = pp[pkHedge];
            var curb = pp[pkCurb];
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (Lawn(c)) { LawnCell(level, c, pp); continue; }
                    if (!Hedge(c)) continue;
                    var (x0, x1, z0, z1) = Ext(c);
                    float h = HedgeH;
                    hedge.Quad(new Vector3(x0, h, z0), new Vector3(x1, h, z0), new Vector3(x1, h, z1), new Vector3(x0, h, z1), Vector3.up);
                    // the four sides: drawn where no hedge continues, or where the neighbour hedge is narrower
                    foreach (var d in Dirs)
                    {
                        var nb = c + d;
                        bool walk = level.IsWalkable(nb);
                        var segs = new List<Vector2>();
                        bool alongX = d.y != 0;   // north/south faces run along x
                        float a0 = alongX ? x0 : z0, a1 = alongX ? x1 : z1;
                        if (Hedge(nb))
                        {
                            var ne = Ext(nb);
                            float n0 = alongX ? ne.x0 : ne.z0, n1 = alongX ? ne.x1 : ne.z1;
                            if (n0 > a0 + 0.001f) segs.Add(new Vector2(a0, Mathf.Min(n0, a1)));
                            if (n1 < a1 - 0.001f) segs.Add(new Vector2(Mathf.Max(n1, a0), a1));
                        }
                        else segs.Add(new Vector2(a0, a1));
                        var w = new Vector3(d.x, 0, -d.y);
                        float plane = d == E ? x1 : d == W ? x0 : d == N ? z1 : z0;
                        foreach (var sg in segs)
                        {
                            if (sg.y - sg.x < 0.001f) continue;
                            Vector3 P(float a, float yy) => alongX ? new Vector3(a, yy, plane) : new Vector3(plane, yy, a);
                            hedge.Quad(P(sg.x, 0f), P(sg.y, 0f), P(sg.y, h), P(sg.x, h), w);
                            if (walk)   // low stone curb along the path
                            {
                                var mid = P((sg.x + sg.y) * 0.5f, 0.035f) + w * 0.025f;
                                var len = sg.y - sg.x;
                                curb.Box(mid, alongX ? new Vector3(len, 0.07f, 0.05f) : new Vector3(0.05f, 0.07f, len));
                            }
                        }
                    }
                    // soft leafy bumps on top
                    var rng = Rng(c, 501);
                    if (rng.NextDouble() < 0.35)
                    {
                        var p = new Vector3(Range(rng, x0 + 0.2f, x1 - 0.2f), h - 0.05f, Range(rng, z0 + 0.2f, z1 - 0.2f));
                        hedge.Sphere(p, Range(rng, 0.14f, 0.21f), 1, true, 0.7f);
                    }
                }
            pp.Finish(root, "Hedge", true);

            // features: carousel (K) and fountains (F), each a 5x5 block
            var seen = new HashSet<Vector2Int>();
            foreach (var pair in level.FeatureCells)
            {
                if (seen.Contains(pair.Key)) continue;
                var group = new List<Vector2Int>();
                var q = new Queue<Vector2Int>();
                q.Enqueue(pair.Key); seen.Add(pair.Key);
                while (q.Count > 0)
                {
                    var c = q.Dequeue(); group.Add(c);
                    foreach (var d in Dirs)
                    {
                        var nb = c + d;
                        if (!seen.Contains(nb) && level.FeatureCells.TryGetValue(nb, out var ch) && ch == pair.Value) { seen.Add(nb); q.Enqueue(nb); }
                    }
                }
                var center = Vector3.zero;
                foreach (var c in group) center += level.CellToWorld(c);
                center /= group.Count;
                float radius = Mathf.Sqrt(group.Count) * cs * 0.5f;
                if (pair.Value == 'K') BuildCarousel(level, center, radius);
                else BuildFountain(level, center, radius);
            }
        }

        static void LawnCell(LevelBuilder level, Vector2Int c, PP pp)
        {
            var p = level.CellToWorld(c);
            float h = level.cellSize * 0.5f;
            pp[pkGrass].Quad(p + new Vector3(-h, 0.02f, -h), p + new Vector3(h, 0.02f, -h), p + new Vector3(h, 0.02f, h), p + new Vector3(-h, 0.02f, h), Vector3.up);
            var rng = Rng(c, 502);
            if (rng.NextDouble() < 0.5)
            {
                int n = 6 + rng.Next(8);
                var mat = pkFlowers[rng.Next(pkFlowers.Length)];
                for (int i = 0; i < n; i++)
                {
                    var f = p + new Vector3(Range(rng, -0.38f, 0.38f), 0.07f, Range(rng, -0.38f, 0.38f));
                    pp[mat].Box(f, new Vector3(0.06f, 0.08f, 0.06f));
                    pp[pkLeaf2].Box(f - new Vector3(0, 0.04f, 0), new Vector3(0.04f, 0.06f, 0.04f));
                }
            }
            else pp[pkLeaf].Sphere(p + new Vector3(Range(rng, -0.15f, 0.15f), 0.2f, Range(rng, -0.15f, 0.15f)), Range(rng, 0.22f, 0.32f), 1, true, 0.8f);
        }

        /// <summary>The carousel in the middle of the park: a red-and-white roof full of bulbs, gold poles, white horses. Turns.</summary>
        static void BuildCarousel(LevelBuilder level, Vector3 center, float radius)
        {
            float R = Mathf.Min(radius - 0.25f, 2.3f);
            var root = new GameObject("Carousel").transform;
            root.SetParent(level.transform, false);
            root.position = center;
            var st = new PP();
            st[pkPaving].Cyl(Vector3.zero + Vector3.up * 0.001f, radius, 0.012f, 32);
            st[pkStoneWhite].Cyl(Vector3.zero, R, 0.2f, 32);
            st[pkGold].Cyl(new Vector3(0, 0.2f, 0), R + 0.03f, 0.05f, 32);
            for (int i = 0; i < 4; i++)   // four lamp posts at the block corners
            {
                var cp = new Vector3((i % 2 == 0 ? -1 : 1) * (radius - 0.25f), 0, (i < 2 ? -1 : 1) * (radius - 0.25f));
                LampPost(st, cp, 0.9f);
            }
            st.Finish(root, "CarouselBase", true);

            var rotor = new GameObject("Rotor").transform;
            rotor.SetParent(root, false);
            rotor.localPosition = new Vector3(0, 0.25f, 0);
            var rp = new PP();
            float floorR = R - 0.2f, poleR = R - 0.55f, roofY = 1.55f, roofR = R + 0.1f, apex = 2.45f;
            rp[pkRed].Cyl(Vector3.zero, floorR, 0.06f, 28);
            rp[pkGold].Cyl(Vector3.zero, 0.3f, roofY, 12);
            rp[pkWhite].Cyl(new Vector3(0, 0.3f, 0), 0.34f, 0.9f, 12, false);
            const int Horses = 10;
            for (int i = 0; i < Horses; i++)
            {
                float a = i * Mathf.PI * 2f / Horses;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var tan = new Vector3(-dir.z, 0, dir.x);
                var bp = dir * poleR;
                rp[pkGold].Cyl(bp + Vector3.up * 0.06f, 0.025f, roofY - 0.06f, 6, false);
                float hy = (i % 2 == 0) ? 0.55f : 0.78f;
                var rot = Quaternion.LookRotation(tan, Vector3.up);
                var body = bp + Vector3.up * hy;
                rp[pkHorse].Box(body, new Vector3(0.14f, 0.16f, 0.42f), rot);
                rp[pkHorse].Beam(body + tan * 0.16f + Vector3.up * 0.05f, body + tan * 0.26f + Vector3.up * 0.25f, 0.08f);   // neck
                rp[pkHorse].Box(body + tan * 0.31f + Vector3.up * 0.27f, new Vector3(0.08f, 0.09f, 0.16f), rot);               // head
                for (int l = 0; l < 4; l++)
                {
                    var lp = body + tan * ((l < 2 ? 1 : -1) * 0.15f) + dir * ((l % 2 == 0 ? 1 : -1) * 0.04f);
                    rp[pkHorse].Beam(lp, lp + Vector3.down * 0.26f + tan * ((l < 2 ? 1 : -1) * 0.06f), 0.035f);
                }
                rp[pkCabins[i % pkCabins.Length]].Box(body + Vector3.up * 0.09f, new Vector3(0.16f, 0.04f, 0.16f), rot);   // saddle
            }
            // roof: alternating red / white wedges, dark underside, valance, bulbs, gold finial
            const int Seg = 16;
            rp[pkRed].Cone(new Vector3(0, roofY, 0), roofR, apex - roofY, Seg, 0, 2);
            rp[pkWhite].Cone(new Vector3(0, roofY, 0), roofR, apex - roofY, Seg, 1, 2);
            rp[pkRoofUnder].Cone(new Vector3(0, roofY, 0), roofR, apex - roofY, Seg, 0, 1, true);
            for (int i = 0; i < Seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / Seg, a1 = (i + 1) * Mathf.PI * 2f / Seg;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * roofR;
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * roofR;
                var mid = (d0 + d1).normalized;
                var m = i % 2 == 0 ? pkWhite : pkRed;
                rp[m].Quad(d0 + Vector3.up * (roofY - 0.22f), d1 + Vector3.up * (roofY - 0.22f), d1 + Vector3.up * roofY, d0 + Vector3.up * roofY, mid);
                rp[m].Quad(d0 + Vector3.up * (roofY - 0.22f), d1 + Vector3.up * (roofY - 0.22f), d1 + Vector3.up * roofY, d0 + Vector3.up * roofY, -mid);
                // bulbs along the valance and up each roof ridge
                rp[pkBulb].Sphere(d0 * 1.01f + Vector3.up * (roofY - 0.22f), 0.04f, 0);
                rp[pkBulb].Sphere((d0 + d1) * 0.505f + Vector3.up * (roofY - 0.22f), 0.04f, 0);
                for (int k = 1; k <= 3; k++)
                {
                    float t = k / 4f;
                    rp[pkBulb].Sphere(Vector3.Lerp(d0 + Vector3.up * roofY, Vector3.up * apex, t) + Vector3.up * 0.03f, 0.035f, 0);
                }
            }
            rp[pkGold].Sphere(new Vector3(0, apex + 0.08f, 0), 0.12f, 1);
            rp[pkGold].Cyl(new Vector3(0, apex + 0.15f, 0), 0.015f, 0.35f, 5, false);
            rp[pkRed].Box(new Vector3(0.1f, apex + 0.42f, 0), new Vector3(0.18f, 0.1f, 0.01f));
            rp.Finish(rotor, "CarouselRotor", true);
            rotor.gameObject.AddComponent<ParkSpinner>().degreesPerSecond = 16f;
            AddLight(center + Vector3.up * 1.2f, Hex("#FFC880"), 5f, 2.6f, false);
            AddLight(center + new Vector3(0, 0.6f, -R - 0.4f), Hex("#FFB070"), 3f, 1.4f, false);
        }

        /// <summary>A two-tier stone fountain in a pool of lit blue water.</summary>
        static void BuildFountain(LevelBuilder level, Vector3 center, float radius)
        {
            var root = new GameObject("Fountain").transform;
            root.SetParent(level.transform, false);
            root.position = center;
            var pp = new PP();
            float R = radius - 0.3f;
            pp[pkGrass].Cyl(Vector3.up * 0.001f, radius - 0.02f, 0.01f, 8);
            for (int i = 0; i < 4; i++)   // round bushes in the corners
            {
                var cp = new Vector3((i % 2 == 0 ? -1 : 1) * (radius - 0.45f), 0.22f, (i < 2 ? -1 : 1) * (radius - 0.45f));
                pp[pkLeaf].Sphere(cp, 0.32f, 1, true, 0.8f);
                pp[pkFlowers[i]].Sphere(cp + new Vector3(0.12f, 0.18f, 0.05f), 0.07f, 0);
            }
            pp[pkStoneWhite].Cyl(Vector3.zero, R, 0.32f, 8, false);
            pp[pkStoneWhite].Cyl(new Vector3(0, 0.28f, 0), R + 0.08f, 0.06f, 8);
            pp[pkWater].Cyl(new Vector3(0, 0.1f, 0), R - 0.06f, 0.14f, 8);
            pp[pkStoneWhite].Cyl(new Vector3(0, 0.24f, 0), 0.22f, 0.55f, 8);
            pp[pkStoneWhite].Cyl(new Vector3(0, 0.75f, 0), 0.75f, 0.08f, 12);
            pp[pkWater].Cyl(new Vector3(0, 0.8f, 0), 0.68f, 0.04f, 12);
            pp[pkStoneWhite].Cyl(new Vector3(0, 0.82f, 0), 0.12f, 0.45f, 8);
            pp[pkStoneWhite].Cyl(new Vector3(0, 1.22f, 0), 0.38f, 0.06f, 10);
            pp[pkJet].Cyl(new Vector3(0, 1.25f, 0), 0.05f, 0.55f, 6);
            pp[pkJet].Sphere(new Vector3(0, 1.82f, 0), 0.1f, 1);
            for (int i = 0; i < 8; i++)   // falling water curtains from the upper bowl, jets around the pool
            {
                float a = i * Mathf.PI / 4f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                pp[pkJet].Beam(d * 0.7f + Vector3.up * 0.8f, d * 0.85f + Vector3.up * 0.25f, 0.03f);
                pp[pkJet].Beam(d * (R - 0.25f) + Vector3.up * 0.25f, d * (R - 0.55f) + Vector3.up * 0.75f, 0.025f);
            }
            pp.Finish(root, "Fountain", true);
            AddLight(center + Vector3.up * 0.5f, Hex("#4FA8FF"), 3.5f, 2.2f, false);
        }

        // ------------------------------------------------------------------ paths, lamps, string lights

        static void LampPost(PP pp, Vector3 b, float h)
        {
            pp[pkIron].Cyl(b, 0.06f, 0.08f, 6);
            pp[pkIron].Cyl(b + Vector3.up * 0.08f, 0.028f, h - 0.08f, 6, false);
            pp[pkIron].Box(b + Vector3.up * (h + 0.02f), new Vector3(0.1f, 0.03f, 0.1f));
            pp[pkBulb].Sphere(b + Vector3.up * (h + 0.1f), 0.075f, 1);
            pp[pkIron].Cone(b + Vector3.up * (h + 0.17f), 0.07f, 0.07f, 6);
        }

        static void BuildParkFloor(LevelBuilder level, Transform city, int band)
        {
            EnsureParkMaterials();
            float cs = level.cellSize;
            var pp = new PP();
            pp[pkGrass].tile = 3f;
            pp[pkPaving].tile = 1.6f;
            float pad = band + 60;
            var g0 = PW(level, -pad, level.Height - 1 + pad, -0.01f) - new Vector3(0.5f, 0, 0.5f) * cs;
            var g1 = PW(level, level.Width - 1 + pad, -pad, -0.01f) + new Vector3(0.5f, 0, 0.5f) * cs;
            pp[pkGrass].Quad(g0, new Vector3(g1.x, g0.y, g0.z), g1, new Vector3(g0.x, g0.y, g1.z), Vector3.up);

            // paving on every path cell and under the features; the entrance path runs out through the gate
            var pave = pp[pkPaving];
            void Tile(Vector3 p, float w, float d) =>
                pave.Quad(p + new Vector3(-w, 0.004f, -d), p + new Vector3(w, 0.004f, -d), p + new Vector3(w, 0.004f, d), p + new Vector3(-w, 0.004f, d), Vector3.up);
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (level.IsWalkable(c)) Tile(level.CellToWorld(c), cs * 0.5f, cs * 0.5f);
                }
            var gate = level.PlayerStart;
            for (int k = 1; k <= band + 3; k++) Tile(level.CellToWorld(gate + new Vector2Int(0, k)), cs * 0.9f, cs * 0.5f);

            // Victorian lamp posts along the paths (about every 3 cells, on a hedge side) with warm light
            var placed = new List<Vector2Int>();
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!level.IsWalkable(c) || c == level.GeneratorCell || c == level.PlayerStart) continue;
                    bool near = false;
                    foreach (var q in placed) { int dx = q.x - c.x, dy = q.y - c.y; if (dx * dx + dy * dy < 10) { near = true; break; } }
                    if (near) continue;
                    var sides = new List<Vector2Int>();
                    foreach (var d in Dirs) if (!level.IsWalkable(c + d) && !level.FeatureCells.ContainsKey(c + d)) sides.Add(d);
                    if (sides.Count == 0 || sides.Count >= 3) continue;
                    var side = sides[(x + y) % sides.Count];
                    placed.Add(c);
                    var w = new Vector3(side.x, 0, -side.y);
                    var bp = level.CellToWorld(c) + w * (cs * 0.36f);
                    LampPost(pp, bp, 0.78f);
                    AddLight(bp + Vector3.up * 0.95f, Hex("#FFC27A"), 2.6f, 1.5f, true);
                }

            // string lights over the entrance avenue (gate -> carousel), poles every 3 cells
            var colors = new[] { pkBulb, pkBulbPink, pkBulbBlue, pkBulb };
            int top = level.GeneratorCell.y + 1;
            var prevL = Vector3.zero; var prevR = Vector3.zero; bool has = false;
            for (int y = level.Height - 2; y >= top; y -= 3)
            {
                var c = new Vector2Int(gate.x, y);
                var p = level.CellToWorld(c);
                var l = p + new Vector3(-0.42f, 1.15f, 0); var r = p + new Vector3(0.42f, 1.15f, 0);
                pp[pkIron].Cyl(l - Vector3.up * 1.15f, 0.02f, 1.15f, 5, false);
                pp[pkIron].Cyl(r - Vector3.up * 1.15f, 0.02f, 1.15f, 5, false);
                if (has)
                {
                    for (int side = 0; side < 2; side++)
                    {
                        var a = side == 0 ? prevL : prevR; var b = side == 0 ? l : r;
                        for (int k = 0; k <= 10; k++)
                        {
                            float t = k / 10f;
                            var q = Vector3.Lerp(a, b, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.22f);
                            pp[colors[(k + side) % colors.Length]].Sphere(q, 0.035f, 0);
                        }
                    }
                }
                // a swag across the avenue
                for (int k = 1; k < 6; k++)
                {
                    float t = k / 6f;
                    pp[colors[k % colors.Length]].Sphere(Vector3.Lerp(l, r, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.15f), 0.035f, 0);
                }
                prevL = l; prevR = r; has = true;
            }
            pp.Finish(city, "ParkFloor", false);
        }

        // ------------------------------------------------------------------ around the maze

        static void BuildParkBand(LevelBuilder level, Transform city, int band)
        {
            EnsureParkMaterials();
            float cs = level.cellSize;
            var root = new GameObject("ParkSurroundings").transform;
            root.SetParent(city.parent, false);   // not under "City": CityVisuals.Optimize must not merge the moving rides
            var pp = new PP();

            // ---- iron fence 1.4 cells outside the maze, a gap for the gate
            float fx0 = -1.4f, fx1 = level.Width - 1 + 1.4f, fy0 = -1.4f, fy1 = level.Height - 1 + 1.4f;
            var gate = level.PlayerStart;
            void FenceRun(Vector3 a, Vector3 b)
            {
                float len = Vector3.Distance(a, b);
                int posts = Mathf.Max(1, Mathf.RoundToInt(len / 0.8f));
                for (int i = 0; i <= posts; i++)
                {
                    var p = Vector3.Lerp(a, b, (float)i / posts);
                    pp[pkIron].Box(p + Vector3.up * 0.35f, new Vector3(0.05f, 0.7f, 0.05f));
                    pp[pkGold].Sphere(p + Vector3.up * 0.73f, 0.035f, 0);
                }
                pp[pkIron].Beam(a + Vector3.up * 0.6f, b + Vector3.up * 0.6f, 0.03f);
                pp[pkIron].Beam(a + Vector3.up * 0.2f, b + Vector3.up * 0.2f, 0.03f);
            }
            FenceRun(PW(level, fx0, fy0), PW(level, fx1, fy0));
            FenceRun(PW(level, fx0, fy0), PW(level, fx0, fy1));
            FenceRun(PW(level, fx1, fy0), PW(level, fx1, fy1));
            FenceRun(PW(level, fx0, fy1), PW(level, gate.x - 1.3f, fy1));
            FenceRun(PW(level, gate.x + 1.3f, fy1), PW(level, fx1, fy1));

            // ---- entrance gate: two stone pillars with lanterns, a lit arch and the FUN PARK sign
            var gl = PW(level, gate.x - 1.3f, fy1); var gr = PW(level, gate.x + 1.3f, fy1);
            foreach (var gp in new[] { gl, gr })
            {
                pp[pkStoneWhite].Box(gp + Vector3.up * 0.75f, new Vector3(0.42f, 1.5f, 0.42f));
                pp[pkGold].Box(gp + Vector3.up * 1.52f, new Vector3(0.5f, 0.06f, 0.5f));
                pp[pkBulb].Sphere(gp + Vector3.up * 1.64f, 0.07f, 1);
                AddLight(gp + Vector3.up * 1.9f, Hex("#FFC27A"), 2.2f, 0.7f, false);   // dim: the white pillars burned out
            }
            Vector3 Arch(float t) => Vector3.Lerp(gl, gr, t) + Vector3.up * (1.55f + Mathf.Sin(t * Mathf.PI) * 0.55f);
            for (int k = 0; k < 12; k++)
            {
                pp[pkGold].Beam(Arch(k / 12f), Arch((k + 1) / 12f), 0.06f);
                pp[k % 2 == 0 ? pkBulb : pkBulbPink].Sphere(Arch(k / 12f) + Vector3.up * 0.05f, 0.045f, 0);
            }
            var signC = Vector3.Lerp(gl, gr, 0.5f) + Vector3.up * 1.72f;
            var signRot = Quaternion.Euler(35f, 0f, 0f);   // leans back so it faces the camera above
            pp[pkSign].Box(signC, new Vector3(1.9f, 0.42f, 0.06f), signRot);
            pp[pkGold].Box(signC + signRot * new Vector3(0, 0, 0.01f), new Vector3(2.0f, 0.5f, 0.04f), signRot);
            ParkLabel(root, "FUN PARK", signC + signRot * new Vector3(0, 0, -0.05f), signRot, Hex("#FFD36A"), 0.045f);

            // ---- rides behind the maze (north side, away from the camera)
            float top = -band - 1f;   // first row outside the north band
            var wheel = PW(level, level.Width * 0.8f, top - 5.5f);
            var coaster = PW(level, level.Width * 0.2f, top - 4.5f);
            var swing = PW(level, level.Width * 0.5f - 0.5f, top - 3.5f);
            BuildFerrisWheel(root, wheel);
            BuildCoaster(root, coaster);
            BuildSwingRide(root, swing);

            // ---- food stalls along the west and east sides and beside the gate
            var stalls = new List<(Vector3 p, float yaw)>();
            for (int i = 1; i <= 3; i++)
            {
                float gy = level.Height * i / 4f;
                stalls.Add((PW(level, -2.6f, gy), 90f));
                stalls.Add((PW(level, level.Width + 1.6f, gy), -90f));
            }
            stalls.Add((PW(level, gate.x - 6f, level.Height + 1.7f), 180f));
            stalls.Add((PW(level, gate.x + 6f, level.Height + 1.7f), 180f));
            int si = 0;
            foreach (var (p, yaw) in stalls) Stall(pp, root, p, Quaternion.Euler(0, yaw, 0), si++);

            // ---- trees all around (low bushes on the camera side), some with fairy lights
            var rng = new System.Random(4242);
            var keepOut = new List<(Vector3 c, float r)> { (wheel, 7.5f), (coaster, 12.5f), (swing, 3.5f) };
            foreach (var (p, _) in stalls) keepOut.Add((p, 1.4f));
            for (float gy = -band - 26; gy < level.Height + band + 6; gy += 2.6f)
                for (float gx = -band - 18; gx < level.Width + band + 18; gx += 2.6f)
                {
                    float jx = gx + Range(rng, -0.7f, 0.7f), jy = gy + Range(rng, -0.7f, 0.7f);
                    bool inMaze = jx > fx0 - 0.9f && jx < fx1 + 0.9f && jy > fy0 - 0.9f && jy < fy1 + 0.9f;
                    if (inMaze) continue;
                    if (Mathf.Abs(jx - gate.x) < 2.2f && jy > level.Height) continue;   // gate path
                    var wp = PW(level, jx, jy);
                    bool blocked = false;
                    foreach (var (c, r) in keepOut) if ((new Vector2(wp.x - c.x, wp.z - c.z)).magnitude < r) { blocked = true; break; }
                    if (blocked || rng.NextDouble() < 0.18) continue;
                    bool south = jy > level.Height;
                    Tree(pp, wp, rng, south ? 0.45f : Range(rng, 0.8f, 1.35f), !south && rng.NextDouble() < 0.3);
                }
            pp.Finish(root, "Park", true);
            ParkFarCity(level, root, band);
        }

        static void Tree(PP pp, Vector3 p, System.Random rng, float scale, bool fairy)
        {
            pp[pkTrunk].Cyl(p, 0.08f * scale, 0.7f * scale, 5, false);
            int blobs = 2 + rng.Next(2);
            for (int i = 0; i < blobs; i++)
            {
                var c = p + new Vector3(Range(rng, -0.25f, 0.25f), Range(rng, 0.85f, 1.25f), Range(rng, -0.25f, 0.25f)) * scale;
                float r = Range(rng, 0.45f, 0.65f) * scale;
                pp[rng.NextDouble() < 0.5 ? pkLeaf : pkLeaf2].Sphere(c, r, 1, true, 0.9f);
                if (fairy)
                    for (int k = 0; k < 7; k++)
                    {
                        var d = new Vector3(Range(rng, -1f, 1f), Range(rng, -0.3f, 1f), Range(rng, -1f, 1f)).normalized;
                        pp[pkBulb].Sphere(c + d * r * 1.02f, 0.03f, 0);
                    }
            }
        }

        static void Stall(PP pp, Transform root, Vector3 p, Quaternion rot, int index)
        {
            Vector3 L(float x, float y, float z) => p + rot * new Vector3(x, y, z);
            pp[pkWood].Box(L(0, 0.3f, 0.15f), new Vector3(1.3f, 0.6f, 0.5f), rot);          // counter
            pp[pkWood].Box(L(0, 0.55f, -0.3f), new Vector3(1.3f, 1.1f, 0.08f), rot);        // back wall
            for (int i = 0; i < 4; i++)
                pp[pkWhite].Box(L(i < 2 ? -0.6f : 0.6f, 0.55f, i % 2 == 0 ? 0.36f : -0.3f), new Vector3(0.05f, 1.1f, 0.05f), rot);
            var tilt = rot * Quaternion.Euler(20f, 0, 0);
            for (int k = 0; k < 7; k++)   // striped awning
                pp[k % 2 == 0 ? pkRed : pkWhite].Box(L(-0.6f + k * 0.2f, 1.18f, 0.1f), new Vector3(0.2f, 0.04f, 0.95f), tilt);
            for (int k = 0; k < 7; k++) pp[pkBulb].Sphere(L(-0.6f + k * 0.2f, 1.03f, 0.55f), 0.035f, 0);
            pp[pkCabins[index % pkCabins.Length]].Box(L(0, 0.68f, 0.15f), new Vector3(0.5f, 0.12f, 0.3f), rot);   // goods
            AddLight(L(0, 0.9f, 0.6f), Hex("#FFB86A"), 2.2f, 1.2f, false);
        }

        /// <summary>Big lit ferris wheel (north-east). The wheel turns, the cabins stay upright (ParkSpinner).</summary>
        static void BuildFerrisWheel(Transform parent, Vector3 basePos)
        {
            const float R = 5.6f, AxleY = 6.6f, Half = 0.35f;
            var root = new GameObject("FerrisWheel").transform;
            root.SetParent(parent, false);
            root.position = basePos;
            var st = new PP();
            var axle = new Vector3(0, AxleY, 0);
            foreach (float sz in new[] { -Half - 0.25f, Half + 0.25f })
            {
                st[pkSteel].Beam(new Vector3(-2.8f, 0, sz), axle + new Vector3(0, 0, sz), 0.16f);
                st[pkSteel].Beam(new Vector3(2.8f, 0, sz), axle + new Vector3(0, 0, sz), 0.16f);
                st[pkSteel].Beam(new Vector3(-1.4f, AxleY * 0.5f, sz), new Vector3(1.4f, AxleY * 0.5f, sz), 0.1f);
            }
            st[pkSteel].Cyl(axle + new Vector3(0, 0, -Half - 0.3f), 0.18f, 2f * Half + 0.6f, 10, true, Quaternion.Euler(90f, 0, 0));
            st[pkStoneWhite].Box(new Vector3(0, 0.12f, 0), new Vector3(6.6f, 0.24f, 2.2f));
            st[pkWood].Box(new Vector3(0, 0.55f, -1.4f), new Vector3(1.2f, 0.7f, 0.8f));
            st[pkBulb].Box(new Vector3(0, 0.95f, -1.4f), new Vector3(1.3f, 0.06f, 0.9f));
            st.Finish(root, "WheelFrame", true);

            var rotor = new GameObject("Wheel").transform;
            rotor.SetParent(root, false);
            rotor.localPosition = axle;
            var wp = new PP();
            const int Seg = 48, Spokes = 16;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * Half;
                for (int i = 0; i < Seg; i++)
                {
                    float a0 = i * Mathf.PI * 2f / Seg, a1 = (i + 1) * Mathf.PI * 2f / Seg;
                    var p0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0); var p1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                    wp[pkSteel].Beam(p0 * R + Vector3.forward * z, p1 * R + Vector3.forward * z, 0.1f, 0.1f, Vector3.forward);
                    wp[pkNeonViolet].Beam(p0 * (R - 0.25f) + Vector3.forward * z, p1 * (R - 0.25f) + Vector3.forward * z, 0.05f, 0.05f, Vector3.forward);
                    if (i % 2 == 0) wp[i % 4 == 0 ? pkBulbPink : pkBulbBlue].Sphere(p0 * (R + 0.08f) + Vector3.forward * z, 0.06f, 0);
                }
                for (int i = 0; i < Spokes; i++)
                {
                    float a = i * Mathf.PI * 2f / Spokes;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    wp[pkNeonBlue].Beam(d * 0.35f + Vector3.forward * z, d * R + Vector3.forward * z, 0.045f, 0.045f, Vector3.forward);
                }
            }
            for (int i = 0; i < Spokes; i++)
            {
                float a = i * Mathf.PI * 2f / Spokes;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                wp[pkSteel].Beam(d * R + Vector3.forward * -Half, d * R + Vector3.forward * Half, 0.07f);   // cross bars
            }
            wp[pkGold].Sphere(Vector3.zero, 0.45f, 1, false);
            wp[pkBulb].Sphere(Vector3.forward * -0.45f, 0.18f, 1);
            wp.Finish(rotor, "Wheel", false);

            // cabins: own objects, kept upright while the wheel turns
            var cabins = new List<Transform>();
            for (int i = 0; i < Spokes; i++)
            {
                float a = i * Mathf.PI * 2f / Spokes;
                var cab = new GameObject("Cabin").transform;
                cab.SetParent(rotor, false);
                cab.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R;
                var cp = new PP();
                var m = pkCabins[i % pkCabins.Length];
                cp[pkSteel].Beam(Vector3.zero, Vector3.down * 0.35f, 0.04f);
                cp[m].Box(new Vector3(0, -0.6f, 0), new Vector3(0.6f, 0.45f, 0.5f));
                cp[pkBulb].Box(new Vector3(0, -0.55f, -0.255f), new Vector3(0.45f, 0.14f, 0.01f));   // lit window
                cp[pkWhite].Cone(new Vector3(0, -0.37f, 0), 0.38f, 0.16f, 8);
                cp.Finish(cab, "Cabin", false);
                cabins.Add(cab);
            }
            var spin = rotor.gameObject.AddComponent<ParkSpinner>();
            spin.axis = Vector3.forward;
            spin.degreesPerSecond = 7f;
            spin.keepUpright = cabins.ToArray();
            AddLight(basePos + axle + Vector3.back * 1.2f, Hex("#B070FF"), 10f, 3f, false);
            AddLight(basePos + new Vector3(0, 1.2f, -2f), Hex("#FFB070"), 4f, 1.5f, false);
        }

        /// <summary>Roller coaster (north-west): red rails on white supports, chaser lights, a train running round.</summary>
        static void BuildCoaster(Transform parent, Vector3 center)
        {
            var root = new GameObject("RollerCoaster").transform;
            root.SetParent(parent, false);
            const int Samples = 180;
            float Bump(float t, float c, float w) { float d = Mathf.DeltaAngle(t * Mathf.Rad2Deg, c * Mathf.Rad2Deg) * Mathf.Deg2Rad / w; return Mathf.Exp(-d * d); }
            var path = new List<Vector3>();
            for (int i = 0; i < Samples; i++)
            {
                float t = i * Mathf.PI * 2f / Samples;
                float x = Mathf.Cos(t) * 10.5f + Mathf.Cos(3f * t) * 1.2f;
                float z = Mathf.Sin(t) * 4.2f + Mathf.Sin(2f * t) * 1.4f;
                float y = 0.9f + 4.6f * Bump(t, 1.4f, 0.55f) + 2.6f * Bump(t, 2.9f, 0.45f) + 1.8f * Bump(t, 4.3f, 0.4f) + 1.1f * Bump(t, 5.5f, 0.3f);
                path.Add(center + new Vector3(x, y, z));
            }
            var mb = new MeshBuilder();
            var rails = new List<Vector3>[2] { new List<Vector3>(), new List<Vector3>() };
            var pp = new PP();
            for (int i = 0; i < Samples; i++)
            {
                var p = path[i];
                var tan = (path[(i + 1) % Samples] - path[(i - 1 + Samples) % Samples]).normalized;
                var side = Vector3.Cross(Vector3.up, tan).normalized;
                rails[0].Add(p + side * 0.22f);
                rails[1].Add(p - side * 0.22f);
                if (i % 2 == 0) pp[pkIron].Beam(p - side * 0.28f + Vector3.down * 0.05f, p + side * 0.28f + Vector3.down * 0.05f, 0.06f);
                if (i % 5 == 0)
                {
                    var g = new Vector3(p.x, center.y, p.z);
                    pp[pkWhite].Beam(g, p + Vector3.down * 0.08f, 0.09f);
                    if (p.y - center.y > 2.4f) pp[pkWhite].Beam(g + side * 0.6f, p + Vector3.down * 0.08f + side * 0.1f, 0.06f);
                    pp[pkStoneWhite].Box(g + Vector3.up * 0.05f, new Vector3(0.28f, 0.1f, 0.28f));
                }
                if (i % 3 == 0) pp[(i / 3) % 3 == 0 ? pkBulbPink : (i / 3) % 3 == 1 ? pkBulb : pkBulbBlue].Sphere(p + side * 0.3f, 0.04f, 0);
            }
            mb.Tube(rails[0], 0.05f, 6, true);
            mb.Tube(rails[1], 0.05f, 6, true);
            Visuals.MeshPart("CoasterRails", root, mb.ToMesh("CoasterRails"), pkCoasterRail, true);
            // station hut at the lowest point
            int low = 0;
            for (int i = 0; i < Samples; i++) if (path[i].y < path[low].y) low = i;
            var sp = new Vector3(path[low].x, center.y, path[low].z);
            pp[pkWood].Box(sp + new Vector3(0, 0.35f, -0.9f), new Vector3(1.8f, 0.7f, 0.6f));
            for (int k = 0; k < 9; k++) pp[k % 2 == 0 ? pkRed : pkWhite].Box(sp + new Vector3(-0.8f + k * 0.2f, 1.25f, 0), new Vector3(0.2f, 0.05f, 1.6f));
            for (int i = 0; i < 4; i++) pp[pkWhite].Box(sp + new Vector3(i < 2 ? -0.85f : 0.85f, 0.62f, i % 2 == 0 ? -0.75f : 0.75f), new Vector3(0.06f, 1.24f, 0.06f));
            pp.Finish(root, "Coaster", true);

            // the train
            var cars = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                var car = new GameObject("CoasterCar").transform;
                car.SetParent(root, false);
                var cp = new PP();
                cp[i == 0 ? pkCabins[1] : pkCabins[0]].Box(new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.24f, 0.62f));
                cp[pkIron].Box(new Vector3(0, 0.36f, -0.05f), new Vector3(0.46f, 0.1f, 0.3f));
                cp[pkBulb].Box(new Vector3(0, 0.25f, 0.32f), new Vector3(0.3f, 0.06f, 0.01f));
                cp.Finish(car, "Car", false);
                cars.Add(car);
            }
            root.gameObject.AddComponent<ParkCoaster>().Init(path.ToArray(), cars.ToArray(), 0.68f);
            AddLight(center + Vector3.up * 3f, Hex("#FF5A8A"), 9f, 2f, false);
        }

        /// <summary>Swing ride (north, behind the Hunter's corner): striped canopy turning on a lit tower.</summary>
        static void BuildSwingRide(Transform parent, Vector3 basePos)
        {
            var root = new GameObject("SwingRide").transform;
            root.SetParent(parent, false);
            root.position = basePos;
            var st = new PP();
            st[pkStoneWhite].Cyl(Vector3.zero, 2.2f, 0.12f, 20);
            st[pkSteel].Cyl(Vector3.zero, 0.22f, 3.9f, 10);
            for (int k = 0; k < 6; k++) st[k % 2 == 0 ? pkBulbBlue : pkBulb].Cyl(new Vector3(0, 0.5f + k * 0.55f, 0), 0.24f, 0.05f, 10);
            st.Finish(root, "SwingTower", true);
            var top = new GameObject("SwingTop").transform;
            top.SetParent(root, false);
            top.localPosition = new Vector3(0, 3.9f, 0);
            var tp = new PP();
            tp[pkNeonBlue].Cone(Vector3.zero, 1.9f, 0.7f, 16, 0, 2);
            tp[pkWhite].Cone(Vector3.zero, 1.9f, 0.7f, 16, 1, 2);
            tp[pkRoofUnder].Cone(Vector3.zero, 1.9f, 0.7f, 16, 0, 1, true);
            tp[pkGold].Sphere(Vector3.up * 0.78f, 0.12f, 1);
            const int Seats = 12;
            for (int i = 0; i < Seats; i++)
            {
                float a = i * Mathf.PI * 2f / Seats;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var hang = d * 1.7f;
                var seat = d * 2.3f + Vector3.down * 1.75f;   // swung out by the spin
                tp[pkBulb].Sphere(d * 1.92f, 0.05f, 0);
                tp[pkIron].Beam(hang, seat + Vector3.up * 0.1f, 0.02f);
                tp[pkSeatBlue].Box(seat, new Vector3(0.22f, 0.08f, 0.22f), Quaternion.LookRotation(new Vector3(-d.z, 0, d.x)) * Quaternion.Euler(0, 0, 0));
            }
            tp.Finish(top, "SwingTop", false);
            top.gameObject.AddComponent<ParkSpinner>().degreesPerSecond = 45f;
            AddLight(basePos + Vector3.up * 3.5f, Hex("#5AA8FF"), 6f, 1.8f, false);
        }

        /// <summary>Lit towers of Nexus City far behind the park (only beyond the trees).</summary>
        static void ParkFarCity(LevelBuilder level, Transform root, int band)
        {
            const int Far = 50, Step = 3, Min = 30;
            var rng = new System.Random(78);
            var parts = new Dictionary<Material, RB>();
            RB Get(Material m) { if (!parts.TryGetValue(m, out var rb)) parts[m] = rb = new RB(Vector3.zero); return rb; }
            float cs = level.cellSize;
            for (int gy = -band - Far; gy < level.Height + band + Far; gy += Step)
                for (int gx = -band - Far; gx < level.Width + band + Far; gx += Step)
                {
                    float dist = Mathf.Max(Mathf.Max(-band - gx, gx - level.Width - band), Mathf.Max(-band - gy, gy - level.Height - band));
                    if (dist < Min || gy > level.Height + band || rng.NextDouble() < 0.15) continue;   // nothing on the camera side
                    float sx = Range(rng, 1.2f, 2.6f) * cs, sz = Range(rng, 1.2f, 2.6f) * cs;
                    var p = level.CellToWorld(new Vector2Int(gx, gy));
                    float top = Range(rng, 3f, 9f) + Mathf.Min(dist - Min, 20f) * 0.25f;
                    if (rng.NextDouble() < 0.12) top *= 1.6f;
                    double v = rng.NextDouble();
                    var m = v < 0.45 ? officeMats[rng.Next(officeMats.Length)] : v < 0.8 ? glassMats[rng.Next(glassMats.Length)] : brickMats[rng.Next(brickMats.Length)];
                    var c = new Vector3(p.x + sx / 2f, top / 2f, p.z - sz / 2f);
                    var size = new Vector3(sx, top, sz);
                    Get(m).Sides(c, size, 2f, 2f, rng.Next(8) * 0.25f);
                    Get(roofMat).Top(c, size, 2f);
                }
            foreach (var pair in parts) Part("FarCity", root, pair.Value, pair.Key, false, false);
        }

        static void ParkLabel(Transform parent, string text, Vector3 pos, Quaternion rot, Color col, float size)
        {
            if (labelFont == null) labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = labelFont;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = col;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = labelFont.material;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ night atmosphere

        static void ApplyParkAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex("#0D1124");
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#56609A");
            RenderSettings.ambientEquatorColor = Hex("#3C3858");
            RenderSettings.ambientGroundColor = Hex("#1A2418");

            Light moon = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { moon = l; break; }
            if (moon == null) moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Hex("#AFC0F0");
            moon.intensity = 1.0f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.sun = moon;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#0D1124"); }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.7f;
            bloom.threshold.value = 1.0f;
            bloom.scatter.value = 0.65f;
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = 0.55f;
            color.contrast.value = 12f;
            color.saturation.value = 10f;
            var split = profile.Add<SplitToning>(true);
            split.shadows.value = Hex("#3A3E70");
            split.highlights.value = Hex("#FFC890");
            split.balance.value = -5f;
            var vignette = profile.Add<Vignette>(true);
            vignette.color.value = Color.black;
            vignette.intensity.value = 0.3f;
            vignette.smoothness.value = 0.45f;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var volume = new GameObject("RealisticPostFX").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 11f;
            volume.sharedProfile = profile;
        }
    }
}
