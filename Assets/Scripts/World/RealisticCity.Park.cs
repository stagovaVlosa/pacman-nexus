using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nexus
{
    /// <summary>
    /// Level 3 "AMUSEMENT PARK" look. v1 (9 Dec): a night fun park. v2 (10 Dec, user: "more abandoned, more children
    /// games, flickering lights, the level ends on the carousel with the tube on top, a bit of snow - lying, not falling"):
    ///  - '#' = overgrown hedges (some dead brown patches), snow on their tops; thick hedge areas = snowy lawns;
    ///  - paths: warm stone paving with dead leaves, litter, cracks, weeds and a little snow along the edges (centre clear,
    ///    so orbs and cores stay readable);
    ///  - lamps: some steady, some flickering, some dead and leaning (ParkPower);
    ///  - 'K' = the carousel in the middle: its floor is walkable, the Generator stands in the centre, a glass tube rises
    ///    from it through a hole in the torn roof and runs off towards the Nexus; the roof fades while Pac-Man is under it;
    ///  - 'F' = a frozen fountain, 'Y' = a children's playground (sandbox, slide, spring riders);
    ///  - around: rusty fence with gaps, the gate with a CLOSED sign, boarded-up stalls, two playgrounds by the gate
    ///    (swings, slide, seesaw, roundabout, sandbox, spring riders), teacups, kiddie bumper cars, a stopped ferris wheel
    ///    with missing cabins, a parked roller coaster, a swing ride, lost teddy bears, pines and bare trees with snow;
    ///  - when the Generator restarts the power returns (ParkPower): lights steady, rides turn, Pac-Man rides up the tube.
    /// 10 Dec (later): snow off by default, greener and brighter again, chipped paint on toys and rides, swings sway and squeak (ParkSwing).
    /// Everything is generated in code (no downloaded assets). Snow on/off: LevelBuilder.parkSnow.
    /// </summary>
    public static partial class RealisticCity
    {
        static bool Park => CityVisuals.CurrentTheme == LevelTheme.AmusementPark;
        static bool parkSnow = false;

        const float HedgeH = 0.6f, HedgeIn = 0.1f;

        static Material pkHedge, pkHedgeDead, pkGrass, pkSnowGround, pkPaving, pkCurb, pkIron, pkRust, pkGold, pkStoneWhite,
            pkRed, pkWhite, pkWood, pkWoodOld, pkTrunk, pkPine, pkLeaf, pkIce, pkNeonViolet, pkNeonBlue, pkSteel, pkCoasterRail,
            pkHorse, pkSeatBlue, pkSign, pkSnow, pkLeafLitter, pkLeafLitter2, pkPaper, pkCrack, pkWeed, pkSand, pkTeddy, pkPaint,
            pkRubber, pkArenaFloor;
        static Material pkBulb, pkBulbFlickA, pkBulbFlickB, pkBulbDead, pkBulbPink, pkBulbBlue;
        static Material pkRoofRed, pkRoofWhite, pkRoofUnder, pkRoofSnow;
        static Material[] pkFlowers, pkCabins;
        static readonly HashSet<Material> pkChipped = new HashSet<Material>();

        // ------------------------------------------------------------------ materials

        static Material Emissive(string name, Color c, Color e) => Plain(name, c, 0f, 0.5f, e);

        static void EnsureParkMaterials(bool newLevel = false)
        {
            EnsureMaterials();
            // power-driven materials are made fresh for every level build (ParkPower changes their emission at runtime)
            if (newLevel || pkBulb == null) MakePowerMaterials();
            if (pkHedge != null) return;
            MakeStaticParkMaterials();
        }

        static void MakePowerMaterials()
        {
            pkBulb = Emissive("ParkBulb", Hex("#FFE7B8"), Hex("#FFC26A") * 3f);
            pkBulbFlickA = Emissive("ParkBulbFlickA", Hex("#FFE7B8"), Hex("#FFC26A") * 3f);
            pkBulbFlickB = Emissive("ParkBulbFlickB", Hex("#FFE7B8"), Hex("#FFB45A") * 3f);
            pkBulbDead = Emissive("ParkBulbDead", Hex("#B8A890"), Hex("#FFC26A") * 2.6f);
            pkBulbPink = Emissive("ParkBulbPink", Hex("#FFC0E6"), Hex("#FF4FB8") * 2.8f);
            pkBulbBlue = Emissive("ParkBulbBlue", Hex("#C8E6FF"), Hex("#3FA8FF") * 2.8f);
            pkNeonViolet = Emissive("ParkNeonViolet", Hex("#D8B8FF"), Hex("#A050FF") * 3.2f);
            pkNeonBlue = Emissive("ParkNeonBlue", Hex("#BFE0FF"), Hex("#3C8CFF") * 2.6f);
            pkSign = Plain("ParkSign", Hex("#3A0A14"), 0f, 0.5f, Hex("#FF3A50") * 0.6f);
            ParkPower.AddMaterial(pkBulb, ParkPower.Mode.Steady, 1.3f);
            ParkPower.AddMaterial(pkBulbFlickA, ParkPower.Mode.Flicker, 5.1f);
            ParkPower.AddMaterial(pkBulbFlickB, ParkPower.Mode.Flicker, 9.7f);
            ParkPower.AddMaterial(pkBulbDead, ParkPower.Mode.Dying, 2.2f);
            ParkPower.AddMaterial(pkBulbPink, ParkPower.Mode.Flicker, 13.4f);
            ParkPower.AddMaterial(pkBulbBlue, ParkPower.Mode.Dying, 17.9f);
            ParkPower.AddMaterial(pkNeonViolet, ParkPower.Mode.Dying, 21.5f);
            ParkPower.AddMaterial(pkNeonBlue, ParkPower.Mode.Dying, 25.2f);
            ParkPower.AddMaterial(pkSign, ParkPower.Mode.Flicker, 29.8f);
            // roof: own see-through materials (ParkPower fades them while Pac-Man is under the carousel)
            pkRoofRed = Plain("ParkRoofRed", Hex("#9A1C26"), 0.05f, 0.45f);
            pkRoofWhite = Plain("ParkRoofWhite", Hex("#CFC6B6"), 0f, 0.45f);
            pkRoofUnder = Plain("ParkRoofUnder", Hex("#3A0E12"), 0f, 0.4f);
            pkRoofSnow = Plain("ParkRoofSnow", Hex("#A9B3C4"), 0f, 0.3f);
        }

        static void MakeStaticParkMaterials()
        {
            pkHedge = Pbr("ParkHedge", MakeHedge(81, false), Color.white);
            pkHedgeDead = Pbr("ParkHedgeDead", MakeHedge(84, true), Color.white);
            pkGrass = Pbr("ParkGrass", MakeGrass(82), Color.white);
            pkSnowGround = Pbr("ParkSnowGround", MakeSnowGround(85), Color.white);
            pkPaving = Pbr("ParkPaving", MakePaving(83), Color.white);
            pkCurb = Plain("ParkCurb", Hex("#8C8476"), 0f, 0.3f);
            pkIron = Plain("ParkIron", Hex("#1A1D22"), 0.7f, 0.5f);
            pkRust = Plain("ParkRust", Hex("#4E2E1E"), 0.45f, 0.3f);
            pkGold = Plain("ParkGold", Hex("#9C7A3A"), 0.8f, 0.55f);
            pkStoneWhite = Plain("ParkStoneWhite", Hex("#9C968C"), 0f, 0.35f);
            pkRed = Plain("ParkRed", Hex("#8E1E26"), 0.1f, 0.45f);
            pkWhite = Plain("ParkWhite", Hex("#C9C1B2"), 0f, 0.45f);
            pkWood = Plain("ParkWood", Hex("#5A3622"), 0f, 0.3f);
            pkWoodOld = Plain("ParkWoodOld", Hex("#6E6050"), 0f, 0.25f);
            pkTrunk = Plain("ParkTrunk", Hex("#2E241C"), 0f, 0.25f);
            pkPine = Plain("ParkPine", Hex("#17361F"), 0f, 0.2f);
            pkLeaf = Plain("ParkLeaf", Hex("#1E4A26"), 0f, 0.2f);
            pkIce = Plain("ParkIce", Hex("#8FAABF"), 0.1f, 0.92f, Hex("#3A7FD0") * 0.25f);
            pkSteel = Plain("ParkSteel", Hex("#9AA0A8"), 0.75f, 0.5f);
            pkSnow = Plain("ParkSnow", Hex("#A9B3C4"), 0f, 0.3f);
            pkLeafLitter = Plain("ParkLeafLitter", Hex("#5C3A1E"), 0f, 0.2f);
            pkLeafLitter2 = Plain("ParkLeafLitter2", Hex("#7A5226"), 0f, 0.2f);
            pkPaper = Plain("ParkPaper", Hex("#A8A49A"), 0f, 0.2f);
            pkCrack = Plain("ParkCrack", Hex("#2A2420"), 0f, 0.15f);
            pkWeed = Plain("ParkWeed", Hex("#3E5A26"), 0f, 0.2f);
            pkSand = Plain("ParkSand", Hex("#8C7A58"), 0f, 0.15f);
            pkTeddy = Plain("ParkTeddy", Hex("#7A4E2C"), 0f, 0.2f);
            pkPaint = Plain("ParkPaint", Hex("#8E8A80"), 0f, 0.3f);
            pkRubber = Plain("ParkRubber", Hex("#202024"), 0f, 0.3f);
            pkArenaFloor = Plain("ParkArenaFloor", Hex("#2A2C34"), 0.3f, 0.6f);
            pkHorse = Pbr("ParkHorseChipped", MakeChipped(91, Hex("#E2DACB")), Color.white);
            pkSeatBlue = Pbr("ParkSeatChipped", MakeChipped(92, Hex("#2A5CA8")), Color.white);
            pkCoasterRail = Pbr("ParkRailChipped", MakeChipped(93, Hex("#B0262E")), Color.white);
            pkFlowers = new[]
            {
                Plain("ParkFlowerPink", Hex("#B85A80"), 0f, 0.3f),
                Plain("ParkFlowerYellow", Hex("#B8963A"), 0f, 0.3f),
                Plain("ParkFlowerWhite", Hex("#C8C4BC"), 0f, 0.3f),
                Plain("ParkFlowerViolet", Hex("#7E5AB8"), 0f, 0.3f),
            };
            // painted toys and rides with chipped paint (rust and grey primer showing through): red, yellow, blue, green
            pkCabins = new[]
            {
                Pbr("ParkPaintRed", MakeChipped(94, Hex("#C23A42")), Color.white),
                Pbr("ParkPaintYellow", MakeChipped(95, Hex("#D9AE34")), Color.white),
                Pbr("ParkPaintBlue", MakeChipped(96, Hex("#3470C8")), Color.white),
                Pbr("ParkPaintGreen", MakeChipped(97, Hex("#34A066")), Color.white),
            };
            pkChipped.Clear();
            foreach (var m in pkCabins) pkChipped.Add(m);
            pkChipped.Add(pkHorse); pkChipped.Add(pkSeatBlue); pkChipped.Add(pkCoasterRail);
        }

        static TexSet MakeHedge(int seed, bool dead)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            var dark = dead ? Hex("#2A2214") : Hex("#0E2613");
            var light = dead ? Hex("#6E5A36") : Hex("#3E7A36");
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    float big = Fbm(u, v, 8, 3, seed);
                    float leaf = Hash(x / 3, y / 3, seed + 1);
                    float n = big * 0.6f + leaf * 0.4f;
                    var col = Color.Lerp(dark, light, n);
                    if (Hash(x / 2, y / 2, seed + 2) > 0.94f) col = Color.Lerp(col, Hex("#1A1410"), 0.6f);           // gaps, twigs
                    c.Set(x, y, col, n, 0f, 0.2f + leaf * 0.1f);
                }
            return c.Build(7f);
        }

        /// <summary>Old paint with chips: patches where the paint flaked off show rust or grey primer, with a darker rim.</summary>
        static TexSet MakeChipped(int seed, Color paint)
        {
            const int T = 128;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    float chip = Fbm(u, v, 6, 4, seed);
                    float fade = Fbm(u, v, 2, 2, seed + 3);
                    var col = Color.Lerp(paint, paint * 0.72f + Hex("#3A3A3A") * 0.28f, fade * 0.6f);   // faded, uneven paint
                    float h = 1f, met = 0f, sm = 0.45f;
                    if (chip > 0.64f)
                    {
                        bool rust = Fbm(u, v, 3, 2, seed + 7) > 0.48f;
                        col = rust ? Color.Lerp(Hex("#5A2E18"), Hex("#8A4A24"), Hash(x, y, seed)) : Color.Lerp(Hex("#6E6C66"), Hex("#8C8A84"), Hash(x, y, seed));
                        h = 0.55f; met = rust ? 0.1f : 0.3f; sm = rust ? 0.15f : 0.3f;
                    }
                    else if (chip > 0.6f) { col *= 0.6f; h = 0.8f; }   // dark edge around each chip
                    c.Set(x, y, col, h, met, sm);
                }
            return c.Build(3f);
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
                    c.Set(x, y, Color.Lerp(Hex("#12291A"), Hex("#2E5A2C"), n), n, 0f, 0.12f);   // first-version green
                }
            return c.Build(3f);
        }

        /// <summary>Thin, patchy snow on frozen grass: white where it lies, dark grass showing through elsewhere.</summary>
        static TexSet MakeSnowGround(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    float cover = Fbm(u, v, 4, 4, seed);
                    float grain = Hash(x, y, seed) * 0.15f;
                    float k = Mathf.SmoothStep(0.38f, 0.55f, cover);
                    var grass = Color.Lerp(Hex("#16241A"), Hex("#2E3A26"), Hash(x, y / 3, seed + 1));
                    var snow = Color.Lerp(Hex("#7E8A9C"), Hex("#A8B2C2"), cover + grain);
                    c.Set(x, y, Color.Lerp(grass, snow, k), 0.4f + k * 0.4f + grain, 0f, Mathf.Lerp(0.12f, 0.45f, k));
                }
            return c.Build(2.5f);
        }

        /// <summary>Warm stone pavers in a running bond, grimy and cracked (the park paths).</summary>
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
                    float grime = Fbm(u, v, 3, 3, seed + 4);
                    col = Color.Lerp(col, Hex("#3A342C"), Mathf.SmoothStep(0.55f, 0.8f, grime) * 0.4f);
                    if (seam) c.Set(x, y, Color.Lerp(col * 0.45f, Hex("#2A3A1E"), Hash(x / 4, y / 4, seed + 3) > 0.7f ? 0.5f : 0f), 0.3f, 0f, 0.2f);   // moss in the seams
                    else c.Set(x, y, col, 0.8f + n * 0.2f, 0f, 0.3f + tone * 0.2f);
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

            /// <summary>Flat horizontal rectangle (centre, size x/z, turned around y).</summary>
            public void Flat(Vector3 c, float sx, float sz, float yaw = 0f)
            {
                var r = Quaternion.Euler(0, yaw, 0);
                var a = r * new Vector3(sx / 2, 0, 0); var b = r * new Vector3(0, 0, sz / 2);
                Quad(c - a - b, c + a - b, c + a + b, c - a + b, Vector3.up);
            }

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

            /// <summary>Cone (open bottom).</summary>
            public void Cone(Vector3 b, float r, float h, int sides)
            {
                var apex = b + Vector3.up * h;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    Tri(b + d0 * r, b + d1 * r, apex, (d0 + d1).normalized * h + Vector3.up * r);
                }
            }

            /// <summary>One wedge of a truncated cone (ring from r0 at y0 to r1 at y1), both sides if 'twoSided'.</summary>
            public void Wedge(float a0, float a1, float r0, float y0, float r1, float y1, bool up, bool down)
            {
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var p0 = d0 * r0 + Vector3.up * y0; var p1 = d1 * r0 + Vector3.up * y0;
                var p2 = d1 * r1 + Vector3.up * y1; var p3 = d0 * r1 + Vector3.up * y1;
                var outN = (d0 + d1).normalized * (y1 - y0) + Vector3.up * (r0 - r1);
                if (up) Quad(p0, p1, p2, p3, outN);
                if (down) Quad(p0, p1, p2, p3, -outN);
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
                get
                {
                    if (!parts.TryGetValue(m, out var pb)) parts[m] = pb = new PB { tile = pkChipped.Contains(m) ? 0.45f : 1f };
                    return pb;
                }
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
                    bool see = p.Key == pkRoofRed || p.Key == pkRoofWhite || p.Key == pkRoofUnder || p.Key == pkRoofSnow;
                    mr.shadowCastingMode = shadows && !see ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = !see;
                }
            }
        }

        static Vector3 PW(LevelBuilder l, float gx, float gy, float y = 0f) =>
            new Vector3(gx * l.cellSize, y, (l.Height - 1 - gy) * l.cellSize);

        /// <summary>AddLight + hands the new light to ParkPower (steady / flickering / dying).</summary>
        static void ParkLight(Vector3 pos, Color c, float range, float intensity, bool lamp, ParkPower.Mode mode, float seed)
        {
            if (lightsRoot == null) return;
            int before = lightsRoot.childCount;
            AddLight(pos, c, range, intensity, lamp);
            if (lightsRoot.childCount > before)
                ParkPower.AddLight(lightsRoot.GetChild(lightsRoot.childCount - 1).GetComponent<Light>(), mode, seed);
        }

        static ParkPower.Mode PickMode(System.Random rng, out Material bulb)
        {
            double v = rng.NextDouble();
            if (v < 0.35) { bulb = pkBulb; return ParkPower.Mode.Steady; }
            if (v < 0.55) { bulb = pkBulbFlickA; return ParkPower.Mode.Flicker; }
            if (v < 0.75) { bulb = pkBulbFlickB; return ParkPower.Mode.Flicker; }
            bulb = pkBulbDead; return ParkPower.Mode.Dying;
        }

        // ------------------------------------------------------------------ maze: hedges, lawns, carousel, fountain, playground

        static void BuildParkWalls(LevelBuilder level, Transform wallsRoot)
        {
            ParkPower.Clear();
            parkSnow = level.parkSnow;
            EnsureParkMaterials(true);
            float cs = level.cellSize, half = cs * 0.5f;
            var root = new GameObject("ParkHedges").transform;
            root.SetParent(level.transform, false);
            var pp = new PP();
            pp[pkHedge].tile = 1.2f;
            pp[pkHedgeDead].tile = 1.2f;
            pp[pkSnowGround].tile = 2.5f;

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

            var curb = pp[pkCurb];
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (Lawn(c)) { LawnCell(level, c, pp); continue; }
                    if (!Hedge(c)) continue;
                    var rng = Rng(c, 501);
                    // dead brown patches come in clumps (noise), not single cells
                    bool dead = Mathf.PerlinNoise(x * 0.23f + 3.1f, y * 0.23f + 7.7f) > 0.77f;   // a few dead clumps only
                    var hedge = pp[dead ? pkHedgeDead : pkHedge];
                    var (x0, x1, z0, z1) = Ext(c);
                    float h = HedgeH;
                    hedge.Quad(new Vector3(x0, h, z0), new Vector3(x1, h, z0), new Vector3(x1, h, z1), new Vector3(x0, h, z1), Vector3.up);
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
                            if (walk && rng.NextDouble() < 0.85)   // low stone curb (some of it broken away)
                            {
                                var mid = P((sg.x + sg.y) * 0.5f, 0.035f) + w * 0.025f;
                                var len = sg.y - sg.x;
                                curb.Box(mid, alongX ? new Vector3(len, 0.07f, 0.05f) : new Vector3(0.05f, 0.07f, len));
                            }
                            if (walk && rng.NextDouble() < 0.25)   // overgrown: a clump bulging into the path
                            {
                                float a = Range(rng, sg.x + 0.15f, Mathf.Max(sg.x + 0.16f, sg.y - 0.15f));
                                hedge.Sphere(P(a, Range(rng, 0.2f, 0.45f)) + w * 0.02f, Range(rng, 0.12f, 0.18f), 1, true, 0.9f);
                            }
                        }
                    }
                    // untrimmed bumps on top (more than a kept garden would have)
                    int bumps = rng.NextDouble() < 0.6 ? 1 + rng.Next(2) : 0;
                    for (int b = 0; b < bumps; b++)
                    {
                        var p = new Vector3(Range(rng, x0 + 0.2f, x1 - 0.2f), h - 0.04f, Range(rng, z0 + 0.2f, z1 - 0.2f));
                        float r = Range(rng, 0.14f, 0.26f);
                        hedge.Sphere(p, r, 1, true, 0.75f);
                        if (parkSnow && rng.NextDouble() < 0.25) pp[pkSnow].Sphere(p + Vector3.up * r * 0.35f, r * 0.7f, 1, true, 0.4f);
                    }
                    // a little snow lying on top: a few soft patches here and there (never on the paths)
                    if (parkSnow && Mathf.PerlinNoise(x * 0.31f + 11.3f, y * 0.31f + 4.2f) > 0.55f && rng.NextDouble() < 0.6)
                        pp[pkSnow].Sphere(new Vector3(Range(rng, x0 + 0.25f, x1 - 0.25f), h - 0.02f, Range(rng, z0 + 0.25f, z1 - 0.25f)), Range(rng, 0.12f, 0.2f), 1, true, 0.18f);
                }
            pp.Finish(root, "Hedge", true);

            // features: the carousel (all 'K' cells, one ride), the fountain ('F') and the playground ('Y')
            var kCells = new List<Vector2Int>();
            var seen = new HashSet<Vector2Int>();
            foreach (var pair in level.FeatureCells)
            {
                if (pair.Value == 'K') { kCells.Add(pair.Key); continue; }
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
                if (pair.Value == 'F') BuildFountain(level, center, radius);
                else BuildInnerPlayground(level, center, radius);
            }
            if (kCells.Count > 0)
            {
                int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
                foreach (var c in kCells) { minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x); minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y); }
                var mid = level.CellToWorld(new Vector2Int((minX + maxX) / 2, (minY + maxY) / 2));
                BuildCarousel(level, mid, (maxX - minX + 1) * cs * 0.5f);
            }
        }

        static void LawnCell(LevelBuilder level, Vector2Int c, PP pp)
        {
            var p = level.CellToWorld(c);
            float h = level.cellSize * 0.5f;
            pp[parkSnow ? pkSnowGround : pkGrass].Quad(p + new Vector3(-h, 0.02f, -h), p + new Vector3(h, 0.02f, -h), p + new Vector3(h, 0.02f, h), p + new Vector3(-h, 0.02f, h), Vector3.up);
            var rng = Rng(c, 502);
            if (rng.NextDouble() < 0.4)
            {
                int n = 3 + rng.Next(5);   // a few wilted flowers
                var mat = pkFlowers[rng.Next(pkFlowers.Length)];
                for (int i = 0; i < n; i++)
                {
                    var f = p + new Vector3(Range(rng, -0.38f, 0.38f), 0.05f, Range(rng, -0.38f, 0.38f));
                    pp[mat].Box(f, new Vector3(0.05f, 0.05f, 0.05f));
                    pp[pkWeed].Box(f - new Vector3(0, 0.03f, 0), new Vector3(0.03f, 0.05f, 0.03f));
                }
            }
            else
            {
                var b = p + new Vector3(Range(rng, -0.15f, 0.15f), 0.2f, Range(rng, -0.15f, 0.15f));
                float r = Range(rng, 0.22f, 0.32f);
                pp[pkLeaf].Sphere(b, r, 1, true, 0.8f);
                if (parkSnow) pp[pkSnow].Sphere(b + Vector3.up * r * 0.4f, r * 0.75f, 1, true, 0.4f);
            }
        }

        /// <summary>
        /// The abandoned carousel in the middle of the park = the end of the level. Its floor is walkable (4 doors), the
        /// Generator stands in the centre, a glass transit tube rises from it through a hole in the torn roof and runs off
        /// towards the Nexus. Stands still until the Generator restarts (ParkPower).
        /// </summary>
        static void BuildCarousel(LevelBuilder level, Vector3 center, float radius)
        {
            float R = radius - 0.05f;   // 2.45 for a 5x5 block
            var root = new GameObject("Carousel").transform;
            root.SetParent(level.transform, false);
            root.position = center;
            var rng = new System.Random(808);

            // static: worn wooden floor (Pac-Man floats over it), a low stone rim with broken gold trim, snow drifts
            var st = new PP();
            st[pkWoodOld].Cyl(Vector3.zero, R, 0.04f, 32);
            st[pkStoneWhite].Cyl(Vector3.zero, R + 0.05f, 0.03f, 32, false);
            for (int i = 0; i < 32; i++)
            {
                if (i % 7 == 3) continue;   // missing trim pieces
                float a0 = i * Mathf.PI * 2f / 32, a1 = (i + 1) * Mathf.PI * 2f / 32;
                st[pkGold].Beam(new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * (R + 0.04f) + Vector3.up * 0.045f,
                    new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * (R + 0.04f) + Vector3.up * 0.045f, 0.03f);
            }
            for (int i = 0; i < 4; i++)   // four leaning lamp posts at the block corners
            {
                var cp = new Vector3((i % 2 == 0 ? -1 : 1) * (radius - 0.2f), 0, (i < 2 ? -1 : 1) * (radius - 0.2f));
                var mode = PickMode(rng, out var bulb);
                LampPost(st, cp, 0.9f, bulb, i == 2 ? 0.12f : 0f);
                if (mode != ParkPower.Mode.Dying) ParkLight(center + cp + Vector3.up * 1.05f, Hex("#FFC27A"), 2.4f, 1.3f, true, mode, 40f + i);
            }
            if (parkSnow)
                for (int i = 0; i < 8; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI / 4f;
                    st[pkSnow].Sphere(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R - 0.15f), 0.28f, 1, true, 0.18f);
                }
            // a fallen horse lying on the floor by the north-east door
            st[pkHorse].Box(new Vector3(1.15f, 0.12f, 0.75f), new Vector3(0.42f, 0.14f, 0.16f), Quaternion.Euler(0, 35f, 80f));
            st.Finish(root, "CarouselBase", true);

            // rotor: poles, horses, torn roof with bulbs (turns once the power is back)
            var rotor = new GameObject("Rotor").transform;
            rotor.SetParent(root, false);
            rotor.localPosition = new Vector3(0, 0.04f, 0);
            var rp = new PP();
            float poleR = R - 0.5f, roofY = 1.95f, roofR = R + 0.15f, holeR = 0.75f, topY = 2.6f;
            const int Horses = 8;
            for (int i = 0; i < Horses; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / Horses;   // between the four doors
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var tan = new Vector3(-dir.z, 0, dir.x);
                var bp = dir * poleR;
                rp[pkGold].Cyl(bp, 0.025f, roofY, 6, false);
                if (i == 1) continue;   // its horse is the fallen one
                float hy = (i % 2 == 0) ? 0.55f : 0.8f;
                var rot = Quaternion.LookRotation(tan, Vector3.up) * Quaternion.Euler(0, 0, i == 5 ? 18f : 0f);   // one hangs crooked
                var body = bp + Vector3.up * hy;
                rp[pkHorse].Box(body, new Vector3(0.14f, 0.16f, 0.42f), rot);
                rp[pkHorse].Beam(body + tan * 0.16f + Vector3.up * 0.05f, body + tan * 0.26f + Vector3.up * 0.25f, 0.08f);
                rp[pkHorse].Box(body + tan * 0.31f + Vector3.up * 0.27f, new Vector3(0.08f, 0.09f, 0.16f), rot);
                for (int l = 0; l < 4; l++)
                {
                    if (i == 6 && l == 0) continue;   // broken leg
                    var lp = body + tan * ((l < 2 ? 1 : -1) * 0.15f) + dir * ((l % 2 == 0 ? 1 : -1) * 0.04f);
                    rp[pkHorse].Beam(lp, lp + Vector3.down * 0.26f + tan * ((l < 2 ? 1 : -1) * 0.06f), 0.035f);
                }
                rp[pkCabins[i % pkCabins.Length]].Box(body + Vector3.up * 0.09f, new Vector3(0.16f, 0.04f, 0.16f), rot);
            }
            // roof: a ring of red / white canvas wedges with a hole in the middle (the tube goes through), some torn away
            const int Seg = 16;
            for (int i = 0; i < Seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / Seg, a1 = (i + 1) * Mathf.PI * 2f / Seg;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                rp[pkGold].Beam(d0 * roofR + Vector3.up * roofY, d0 * holeR + Vector3.up * topY, 0.035f);   // rib
                bool torn = i == 3 || i == 9 || i == 13;
                var m = i % 2 == 0 ? pkRoofRed : pkRoofWhite;
                if (torn)
                {
                    // only a ragged strip left near the top, hanging
                    rp[m].Wedge(a0, a1, holeR + 0.55f, topY - 0.2f, holeR, topY, true, false);
                    rp[pkRoofUnder].Wedge(a0, a1, holeR + 0.55f, topY - 0.2f, holeR, topY, false, true);
                    rp[m].Quad(d0 * (holeR + 0.55f) + Vector3.up * (topY - 0.2f), d1 * (holeR + 0.5f) + Vector3.up * (topY - 0.2f),
                        d1 * (holeR + 0.62f) + Vector3.up * (topY - 0.75f), d0 * (holeR + 0.6f) + Vector3.up * (topY - 0.55f), (d0 + d1).normalized);
                    continue;
                }
                rp[m].Wedge(a0, a1, roofR, roofY, holeR, topY, true, false);
                rp[pkRoofUnder].Wedge(a0, a1, roofR, roofY, holeR, topY, false, true);
                if (parkSnow && i % 3 != 1) rp[pkRoofSnow].Wedge(a0 + 0.04f, a1 - 0.04f, roofR * 0.8f, Mathf.Lerp(roofY, topY, 0.22f) + 0.02f, holeR + 0.12f, topY + 0.015f, true, false);
                // valance (some panels gone)
                if (i % 5 != 2)
                {
                    var vm = i % 2 == 0 ? pkRoofWhite : pkRoofRed;
                    rp[vm].Quad(d0 * roofR + Vector3.up * (roofY - 0.22f), d1 * roofR + Vector3.up * (roofY - 0.22f), d1 * roofR + Vector3.up * roofY, d0 * roofR + Vector3.up * roofY, (d0 + d1).normalized);
                    rp[vm].Quad(d0 * roofR + Vector3.up * (roofY - 0.22f), d1 * roofR + Vector3.up * (roofY - 0.22f), d1 * roofR + Vector3.up * roofY, d0 * roofR + Vector3.up * roofY, -(d0 + d1).normalized);
                }
                // bulbs along the edge and up the ribs: some flicker, some are dead
                var b1 = i % 3 == 0 ? pkBulbFlickA : i % 3 == 1 ? pkBulbDead : pkBulbFlickB;
                rp[b1].Sphere(d0 * (roofR + 0.01f) + Vector3.up * (roofY - 0.22f), 0.04f, 0);
                rp[pkBulbFlickB].Sphere((d0 + d1).normalized * (roofR + 0.01f) + Vector3.up * (roofY - 0.22f), 0.04f, 0);
                for (int k = 1; k <= 2; k++)
                    rp[k == 1 ? pkBulbDead : b1].Sphere(Vector3.Lerp(d0 * roofR + Vector3.up * roofY, d0 * holeR + Vector3.up * topY, k / 3f) + Vector3.up * 0.04f, 0.035f, 0);
            }
            rp.Finish(rotor, "CarouselRotor", true);
            var spin = rotor.gameObject.AddComponent<ParkSpinner>();
            spin.degreesPerSecond = 16f;
            ParkLight(center + Vector3.up * 1.5f, Hex("#FFC880"), 4.5f, 2.2f, false, ParkPower.Mode.Flicker, 33.3f);

            // the glass transit tube: from the Generator up through the roof, then off towards the Nexus (north)
            const float TubeH = 14f, Run = 40f;
            var tube = new GameObject("CarouselTube").transform;
            tube.SetParent(root, false);
            var glass = Visuals.Glass(new Color(0.6f, 0.85f, 1f), 0.08f, Color.black);
            var steel = Visuals.Lit(new Color(0.22f, 0.25f, 0.3f), 0.85f, 0.6f);
            Visuals.Shape(PrimitiveType.Cylinder, "Shaft", tube, new Vector3(0f, TubeH / 2f + 0.05f, 0f), new Vector3(0.95f, TubeH / 2f, 0.95f), glass);
            Visuals.Shape(PrimitiveType.Sphere, "Elbow", tube, Vector3.up * TubeH, Vector3.one * 0.98f, glass);
            var run = Visuals.Shape(PrimitiveType.Cylinder, "Run", tube, Vector3.up * TubeH + Vector3.forward * (Run / 2f), new Vector3(0.95f, Run / 2f, 0.95f), glass);
            run.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Visuals.Shape(PrimitiveType.Cylinder, "Collar", tube, new Vector3(0f, topY + 0.05f, 0f), new Vector3(1.3f, 0.06f, 1.3f), steel);
            var mb = new MeshBuilder();
            for (float y = 0.35f; y < TubeH; y += 0.7f)
                mb.Tube(MeshBuilder.Circle(0.5f, 20, new Vector3(0f, y, 0f), MeshBuilder.Flat), 0.03f, 6, true);
            for (float s = 0.8f; s < Run; s += 1.4f)
                mb.Tube(MeshBuilder.Circle(0.5f, 20, Vector3.up * TubeH + Vector3.forward * s, Quaternion.identity), 0.03f, 6, true);
            var ringLocked = Visuals.GetMaterial(Visuals.CorruptedRed * 0.5f, Visuals.CorruptedRed, 1.2f);
            var ringOpen = Visuals.GetMaterial(Visuals.Cyan * 0.6f, Visuals.Cyan, 3.2f);
            var rings = Visuals.MeshPart("TubeRings", tube, mb.ToMesh("CarouselTubeRings"), ringLocked);
            for (float s = 22f; s < Run; s += 9f)   // pylons only past the rides, under the run
                Visuals.Shape(PrimitiveType.Cylinder, "Pylon", tube, Vector3.forward * s + Vector3.up * (TubeH / 2f), new Vector3(0.15f, TubeH / 2f, 0.15f), steel);
            foreach (var r in tube.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            var glow = new GameObject("TubeGlow").AddComponent<Light>();
            glow.transform.SetParent(tube, false);
            glow.transform.localPosition = Vector3.up * 1.6f;
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.color = Visuals.Cyan;
            glow.range = 6f;
            glow.intensity = 0f;

            var power = root.gameObject.AddComponent<ParkPower>();
            power.center = center;
            power.rings = rings.GetComponent<Renderer>();
            power.ringLocked = ringLocked;
            power.ringOpen = ringOpen;
            power.tubeGlow = glow;
            power.roofMats = new[] { pkRoofRed, pkRoofWhite, pkRoofUnder, pkRoofSnow };
            power.riseTo = TubeH - 1f;
        }

        /// <summary>The fountain garden, frozen over: cracked basin, ice, snow on the rims, no water running.</summary>
        static void BuildFountain(LevelBuilder level, Vector3 center, float radius)
        {
            var root = new GameObject("Fountain").transform;
            root.SetParent(level.transform, false);
            root.position = center;
            var pp = new PP();
            float R = radius - 0.3f;
            pp[parkSnow ? pkSnowGround : pkGrass].Cyl(Vector3.up * 0.001f, radius - 0.02f, 0.01f, 8);
            for (int i = 0; i < 4; i++)
            {
                var cp = new Vector3((i % 2 == 0 ? -1 : 1) * (radius - 0.45f), 0.22f, (i < 2 ? -1 : 1) * (radius - 0.45f));
                pp[i == 1 ? pkHedgeDead : pkLeaf].Sphere(cp, 0.32f, 1, true, 0.8f);
                if (parkSnow) pp[pkSnow].Sphere(cp + Vector3.up * 0.12f, 0.25f, 1, true, 0.4f);
            }
            pp[pkStoneWhite].Cyl(Vector3.zero, R, 0.32f, 8, false);
            pp[pkStoneWhite].Cyl(new Vector3(0, 0.28f, 0), R + 0.08f, 0.06f, 8);
            if (parkSnow) pp[pkSnow].Cyl(new Vector3(0, 0.34f, 0), R + 0.02f, 0.02f, 8, true);
            pp[pkIce].Cyl(new Vector3(0, 0.12f, 0), R - 0.06f, 0.1f, 8);
            pp[pkCrack].Beam(new Vector3(-0.6f, 0.225f, 0.2f), new Vector3(0.5f, 0.225f, -0.3f), 0.02f, 0.005f, Vector3.up);   // crack in the ice
            pp[pkStoneWhite].Cyl(new Vector3(0, 0.22f, 0), 0.22f, 0.55f, 8);
            pp[pkStoneWhite].Cyl(new Vector3(0, 0.75f, 0), 0.75f, 0.08f, 12);
            pp[pkIce].Cyl(new Vector3(0, 0.8f, 0), 0.68f, 0.03f, 12);
            pp[pkStoneWhite].Cyl(new Vector3(0, 0.82f, 0), 0.12f, 0.45f, 8);
            pp[pkStoneWhite].Box(new Vector3(0.2f, 1.25f, 0.1f), new Vector3(0.55f, 0.06f, 0.4f), Quaternion.Euler(0, 20f, 12f));   // broken top bowl, tipped over
            for (int i = 0; i < 10; i++)   // icicles under the bowl
            {
                float a = i * Mathf.PI / 5f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.72f;
                pp[pkIce].Beam(d + Vector3.up * 0.76f, d + Vector3.up * (0.76f - 0.08f - (i % 3) * 0.06f), 0.025f);
            }
            pp.Finish(root, "Fountain", true);
            ParkLight(center + Vector3.up * 0.5f, Hex("#4F88D8"), 3f, 1.2f, false, ParkPower.Mode.Dying, 44f);
        }

        /// <summary>The children's playground inside the maze ('Y'): a sandbox, a slide, spring riders, a bench.</summary>
        static void BuildInnerPlayground(LevelBuilder level, Vector3 center, float radius)
        {
            var root = new GameObject("Playground").transform;
            root.SetParent(level.transform, false);
            root.position = center;
            var pp = new PP();
            pp[parkSnow ? pkSnowGround : pkGrass].Box(new Vector3(0, 0.005f, 0), new Vector3(radius * 2f - 0.05f, 0.01f, radius * 2f - 0.05f));
            for (int i = 0; i < 4; i++)   // low wooden border
            {
                var a = Quaternion.Euler(0, i * 90f, 0);
                pp[pkWoodOld].Box(a * new Vector3(0, 0.08f, radius - 0.1f), a * new Vector3(radius * 2f - 0.1f, 0.16f, 0.06f));
            }
            Sandbox(pp, new Vector3(-0.8f, 0, 0.75f), 0);
            Slide(pp, new Vector3(0.75f, 0, 0.6f), Quaternion.Euler(0, 180f, 0), 1);
            SpringRider(pp, new Vector3(-0.9f, 0, -0.9f), 0, 2);
            SpringRider(pp, new Vector3(0.1f, 0, -1.0f), 2, 3);
            Teddy(pp, new Vector3(1.2f, 0, -0.8f), 30f);
            pp.Finish(root, "Playground", true);
        }

        // ------------------------------------------------------------------ props

        static void LampPost(PP pp, Vector3 b, float h, Material bulb, float lean = 0f)
        {
            var dir = Vector3.up + new Vector3(lean, 0, lean * 0.6f);
            var top = b + dir.normalized * h;
            pp[pkIron].Cyl(b, 0.06f, 0.08f, 6);
            pp[pkIron].Beam(b + Vector3.up * 0.08f, top, 0.05f);
            pp[pkIron].Box(top + Vector3.up * 0.02f, new Vector3(0.1f, 0.03f, 0.1f));
            pp[bulb].Sphere(top + Vector3.up * 0.1f, 0.075f, 1);
            pp[pkIron].Cone(top + Vector3.up * 0.17f, 0.07f, 0.07f, 6);
            if (parkSnow) pp[pkSnow].Sphere(top + Vector3.up * 0.23f, 0.06f, 0, true, 0.5f);
        }

        static void Sandbox(PP pp, Vector3 p, int seed)
        {
            pp[pkWoodOld].Box(p + new Vector3(0, 0.07f, -0.4f), new Vector3(0.9f, 0.14f, 0.07f));
            pp[pkWoodOld].Box(p + new Vector3(0, 0.07f, 0.4f), new Vector3(0.9f, 0.14f, 0.07f));
            pp[pkWoodOld].Box(p + new Vector3(-0.42f, 0.07f, 0), new Vector3(0.07f, 0.14f, 0.8f));
            pp[pkWoodOld].Box(p + new Vector3(0.42f, 0.07f, 0), new Vector3(0.07f, 0.14f, 0.8f));
            pp[parkSnow ? pkSnow : pkSand].Box(p + new Vector3(0, 0.05f, 0), new Vector3(0.78f, 0.06f, 0.74f));
            pp[pkCabins[(seed + 1) % 4]].Cyl(p + new Vector3(0.15f, 0.08f, 0.1f), 0.06f, 0.1f, 8);          // bucket
            pp[pkCabins[(seed + 2) % 4]].Box(p + new Vector3(-0.15f, 0.09f, -0.1f), new Vector3(0.18f, 0.02f, 0.06f), Quaternion.Euler(0, 30f, 0));   // spade
        }

        static void Slide(PP pp, Vector3 p, Quaternion r, int seed)
        {
            Vector3 L(float x, float y, float z) => p + r * new Vector3(x, y, z);
            for (int i = 0; i < 4; i++) pp[pkRust].Beam(L(i < 2 ? -0.15f : 0.15f, 0, i % 2 == 0 ? -0.15f : 0.15f), L(i < 2 ? -0.15f : 0.15f, 0.75f, i % 2 == 0 ? -0.15f : 0.15f), 0.035f);
            pp[pkWoodOld].Box(L(0, 0.75f, 0), new Vector3(0.36f, 0.04f, 0.36f), r);
            for (int k = 1; k < 5; k++) pp[pkRust].Beam(L(-0.15f, k * 0.15f, -0.17f), L(0.15f, k * 0.15f, -0.17f), 0.025f);   // ladder rungs
            var a = L(0, 0.75f, 0.18f); var b = L(0, 0.05f, 0.95f);
            pp[pkCabins[seed % 4]].Beam(a, b, 0.3f, 0.03f, Vector3.up);
            pp[pkCabins[seed % 4]].Beam(a + r * new Vector3(0.15f, 0.05f, 0), b + r * new Vector3(0.15f, 0.05f, 0), 0.025f, 0.08f, Vector3.up);
            pp[pkCabins[seed % 4]].Beam(a + r * new Vector3(-0.15f, 0.05f, 0), b + r * new Vector3(-0.15f, 0.05f, 0), 0.025f, 0.08f, Vector3.up);
            if (parkSnow) pp[pkSnow].Box(L(0, 0.78f, 0), new Vector3(0.3f, 0.025f, 0.3f), r);
        }

        static void SpringRider(PP pp, Vector3 p, int animal, int seed)
        {
            pp[pkRust].Cyl(p, 0.05f, 0.25f, 6, false);   // the spring
            var body = p + Vector3.up * 0.38f;
            var m = pkCabins[seed % 4];
            pp[m].Sphere(body, 0.14f, 1, true, 0.8f);
            pp[m].Sphere(body + new Vector3(0.12f, 0.1f, 0), 0.09f, 1);   // head
            if (animal == 0) pp[pkCabins[1]].Box(body + new Vector3(0.21f, 0.09f, 0), new Vector3(0.07f, 0.03f, 0.06f));   // duck beak
            else { pp[m].Sphere(body + new Vector3(0.12f, 0.2f, 0.05f), 0.035f, 0); pp[m].Sphere(body + new Vector3(0.12f, 0.2f, -0.05f), 0.035f, 0); }   // ears
            pp[pkIron].Beam(body + new Vector3(0.05f, 0.1f, -0.1f), body + new Vector3(0.05f, 0.1f, 0.1f), 0.02f);   // handle
            if (parkSnow) pp[pkSnow].Sphere(body + Vector3.up * 0.09f, 0.1f, 0, true, 0.4f);
        }

        /// <summary>Swing set: the frame goes into 'pp'; each seat is its own object that sways and squeaks (ParkSwing).</summary>
        static void SwingSet(PP pp, Transform root, Vector3 p, Quaternion r, bool broken)
        {
            Vector3 L(float x, float y, float z) => p + r * new Vector3(x, y, z);
            foreach (float x in new[] { -0.9f, 0.9f })
            {
                pp[pkRust].Beam(L(x, 0, -0.35f), L(x, 1.1f, 0), 0.04f);
                pp[pkRust].Beam(L(x, 0, 0.35f), L(x, 1.1f, 0), 0.04f);
            }
            pp[pkRust].Beam(L(-0.95f, 1.1f, 0), L(0.95f, 1.1f, 0), 0.05f);
            var set = new GameObject("SwingSet").transform;
            set.SetParent(root, false);
            set.SetPositionAndRotation(L(0, 1.1f, 0), r);
            var seats = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -0.4f : 0.4f;
                bool hanging = broken && s == 1;   // one swing hangs by a single chain
                var seat = new GameObject("Swing").transform;
                seat.SetParent(set, false);
                seat.localPosition = new Vector3(x, 0, 0);
                var sp = new PP();
                sp[pkIron].Beam(new Vector3(-0.12f, 0, 0), new Vector3(-0.12f, hanging ? -0.9f : -0.75f, hanging ? 0.05f : 0), 0.015f);
                if (!hanging) sp[pkIron].Beam(new Vector3(0.12f, 0, 0), new Vector3(0.12f, -0.75f, 0), 0.015f);
                sp[pkRubber].Box(hanging ? new Vector3(-0.05f, -0.95f, 0.05f) : new Vector3(0, -0.77f, 0), new Vector3(0.3f, 0.03f, 0.12f), Quaternion.Euler(0, 0, hanging ? 65f : 0f));
                sp.Finish(seat, "Swing", true);
                seats[s] = seat;
            }
            var swing = set.gameObject.AddComponent<ParkSwing>();
            swing.seats = seats;
            swing.amplitude = new[] { 13f, broken ? 6f : 10f };
            swing.loudness = new[] { 1f, broken ? 0.6f : 0.85f };
            if (parkSnow) pp[pkSnow].Box(L(0, 1.135f, 0), new Vector3(1.8f, 0.02f, 0.06f), r);
        }

        static void Seesaw(PP pp, Vector3 p, Quaternion r, int seed)
        {
            Vector3 L(float x, float y, float z) => p + r * new Vector3(x, y, z);
            pp[pkRust].Box(L(0, 0.15f, 0), new Vector3(0.1f, 0.3f, 0.2f), r);
            var tilt = r * Quaternion.Euler(0, 0, 14f);
            pp[pkCabins[seed % 4]].Box(L(0, 0.3f, 0), new Vector3(1.5f, 0.05f, 0.14f), tilt);
            pp[pkIron].Beam(L(-0.6f, 0.15f, -0.06f), L(-0.6f, 0.28f, 0.06f), 0.02f);
            pp[pkIron].Beam(L(0.55f, 0.5f, -0.06f), L(0.55f, 0.63f, 0.06f), 0.02f);
        }

        static void Roundabout(PP pp, Vector3 p, int seed)
        {
            pp[pkRust].Cyl(p, 0.08f, 0.12f, 8);
            pp[pkCabins[seed % 4]].Cyl(p + Vector3.up * 0.12f, 0.65f, 0.05f, 16);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + 0.4f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                pp[pkIron].Beam(p + d * 0.55f + Vector3.up * 0.17f, p + d * 0.55f + Vector3.up * 0.5f, 0.025f);
                pp[pkIron].Beam(p + d * 0.55f + Vector3.up * 0.5f, p + Vector3.up * 0.55f, 0.025f);
            }
            if (parkSnow) pp[pkSnow].Cyl(p + Vector3.up * 0.17f, 0.5f, 0.015f, 12);
        }

        static void Teddy(PP pp, Vector3 p, float yaw)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            pp[pkTeddy].Sphere(p + Vector3.up * 0.1f, 0.1f, 1, true, 0.9f);
            pp[pkTeddy].Sphere(p + r * new Vector3(0.02f, 0.22f, 0), 0.075f, 1);   // head, slumped
            pp[pkTeddy].Sphere(p + r * new Vector3(0.0f, 0.29f, 0.05f), 0.025f, 0);
            pp[pkTeddy].Sphere(p + r * new Vector3(0.0f, 0.29f, -0.05f), 0.025f, 0);
            pp[pkTeddy].Sphere(p + r * new Vector3(0.1f, 0.03f, 0.06f), 0.04f, 0);
            pp[pkTeddy].Sphere(p + r * new Vector3(0.1f, 0.03f, -0.06f), 0.04f, 0);
            pp[pkRed].Box(p + r * new Vector3(0.05f, 0.16f, 0), new Vector3(0.04f, 0.03f, 0.12f), r);   // bow
        }

        static void Bin(PP pp, Vector3 p, bool tipped, System.Random rng)
        {
            if (!tipped) { pp[pkCabins[3]].Cyl(p, 0.1f, 0.28f, 8, false); return; }
            pp[pkCabins[3]].Cyl(p + Vector3.up * 0.1f, 0.1f, 0.28f, 8, false, Quaternion.Euler(0, 0, 90f));
            for (int i = 0; i < 5; i++) pp[pkPaper].Flat(p + new Vector3(Range(rng, 0.1f, 0.6f), 0.008f, Range(rng, -0.25f, 0.25f)), 0.1f, 0.13f, Range(rng, 0, 180));
        }

        // ------------------------------------------------------------------ paths

        static void BuildParkFloor(LevelBuilder level, Transform city, int band)
        {
            EnsureParkMaterials();
            float cs = level.cellSize;
            var pp = new PP();
            var groundMat = parkSnow ? pkSnowGround : pkGrass;
            pp[groundMat].tile = parkSnow ? 2.5f : 3f;
            pp[pkPaving].tile = 1.6f;
            float pad = band + 60;
            var g0 = PW(level, -pad, level.Height - 1 + pad, -0.01f) - new Vector3(0.5f, 0, 0.5f) * cs;
            var g1 = PW(level, level.Width - 1 + pad, -pad, -0.01f) + new Vector3(0.5f, 0, 0.5f) * cs;
            pp[groundMat].Quad(g0, new Vector3(g1.x, g0.y, g0.z), g1, new Vector3(g0.x, g0.y, g1.z), Vector3.up);

            var pave = pp[pkPaving];
            void Tile(Vector3 p, float w, float d) =>
                pave.Quad(p + new Vector3(-w, 0.004f, -d), p + new Vector3(w, 0.004f, -d), p + new Vector3(w, 0.004f, d), p + new Vector3(-w, 0.004f, d), Vector3.up);
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!level.IsWalkable(c) || level.FeatureCells.ContainsKey(c)) continue;
                    var p = level.CellToWorld(c);
                    Tile(p, cs * 0.5f, cs * 0.5f);
                    // abandoned: leaves, litter, cracks, weeds, and a little snow along the hedge edges
                    var rng = Rng(c, 503);
                    if (rng.NextDouble() < 0.4)
                        for (int k = 0, n = 2 + rng.Next(4); k < n; k++)
                            pp[rng.NextDouble() < 0.5 ? pkLeafLitter : pkLeafLitter2].Flat(p + new Vector3(Range(rng, -0.4f, 0.4f), 0.007f, Range(rng, -0.4f, 0.4f)), 0.07f, 0.045f, Range(rng, 0, 180));
                    if (rng.NextDouble() < 0.08)
                        pp[pkPaper].Flat(p + new Vector3(Range(rng, -0.3f, 0.3f), 0.008f, Range(rng, -0.3f, 0.3f)), 0.1f, 0.14f, Range(rng, 0, 180));
                    if (rng.NextDouble() < 0.12)
                        pp[pkCrack].Flat(p + new Vector3(Range(rng, -0.25f, 0.25f), 0.006f, Range(rng, -0.25f, 0.25f)), Range(rng, 0.25f, 0.45f), 0.025f, Range(rng, 0, 180));
                    foreach (var d in Dirs)
                    {
                        if (level.IsWalkable(c + d)) continue;
                        var w = new Vector3(d.x, 0, -d.y);
                        var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                        if (parkSnow && rng.NextDouble() < 0.15)   // thin drift at the foot of the hedge
                            pp[pkSnow].Sphere(p + w * (cs * 0.5f - HedgeIn - 0.05f) + along * Range(rng, -0.25f, 0.25f), Range(rng, 0.12f, 0.2f), 1, true, 0.12f);
                        if (rng.NextDouble() < 0.12)   // a weed tuft through the curb
                        {
                            var wb = p + w * (cs * 0.5f - HedgeIn - 0.06f) + along * Range(rng, -0.35f, 0.35f);
                            for (int k = 0; k < 3; k++)
                                pp[pkWeed].Beam(wb, wb + new Vector3(Range(rng, -0.05f, 0.05f), Range(rng, 0.08f, 0.15f), Range(rng, -0.05f, 0.05f)) - w * 0.04f, 0.012f);
                        }
                    }
                }
            var gate = level.PlayerStart;
            for (int k = 1; k <= band + 3; k++) Tile(level.CellToWorld(gate + new Vector2Int(0, k)), cs * 0.9f, cs * 0.5f);
            // faded hopscotch painted on the entrance path, outside the gate
            for (int k = 0; k < 6; k++)
            {
                var hp = PW(level, gate.x, level.Height + 1.9f + k * 0.38f, 0.006f);
                bool pair = k == 2 || k == 4;
                for (int s = 0; s < (pair ? 2 : 1); s++)
                {
                    var q = hp + new Vector3(pair ? (s == 0 ? -0.18f : 0.18f) : 0f, 0, 0);
                    pp[pkPaint].Box(q + new Vector3(0, 0, 0.17f), new Vector3(0.36f, 0.002f, 0.02f));
                    pp[pkPaint].Box(q + new Vector3(0, 0, -0.17f), new Vector3(0.36f, 0.002f, 0.02f));
                    pp[pkPaint].Box(q + new Vector3(0.17f, 0, 0), new Vector3(0.02f, 0.002f, 0.36f));
                    pp[pkPaint].Box(q + new Vector3(-0.17f, 0, 0), new Vector3(0.02f, 0.002f, 0.36f));
                }
            }

            // lamp posts along the paths: steady, flickering, or dead and leaning
            var placed = new List<Vector2Int>();
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!level.IsWalkable(c) || level.FeatureCells.ContainsKey(c) || c == level.PlayerStart) continue;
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
                    var rng = Rng(c, 504);
                    var mode = PickMode(rng, out var bulb);
                    bool dead = mode == ParkPower.Mode.Dying;
                    LampPost(pp, bp, 0.78f, bulb, dead && rng.NextDouble() < 0.6 ? Range(rng, -0.25f, 0.25f) : 0f);
                    if (!dead || rng.NextDouble() < 0.3) ParkLight(bp + Vector3.up * 0.95f, Hex("#FFC27A"), 3.1f, 1.9f, true, mode, x * 1.7f + y * 0.9f);
                }

            // string lights over the entrance avenue, sagging, bulbs missing
            var rngS = new System.Random(505);
            var colors = new[] { pkBulbFlickA, pkBulbPink, pkBulbBlue, pkBulbDead, pkBulbFlickB };
            int top = level.GeneratorCell.y + 3;
            var prevL = Vector3.zero; var prevR = Vector3.zero; bool has = false;
            for (int y = level.Height - 2; y >= top; y -= 3)
            {
                var p = level.CellToWorld(new Vector2Int(gate.x, y));
                var l = p + new Vector3(-0.42f, 1.15f, 0); var r = p + new Vector3(0.42f, 1.15f, 0);
                pp[pkIron].Cyl(l - Vector3.up * 1.15f, 0.02f, 1.15f, 5, false);
                pp[pkIron].Cyl(r - Vector3.up * 1.15f, 0.02f, 1.15f, 5, false);
                if (has)
                    for (int side = 0; side < 2; side++)
                    {
                        var a = side == 0 ? prevL : prevR; var b = side == 0 ? l : r;
                        for (int k = 0; k <= 10; k++)
                        {
                            if (rngS.NextDouble() < 0.25) continue;
                            float t = k / 10f;
                            var q = Vector3.Lerp(a, b, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.32f);
                            pp[colors[(k + side) % colors.Length]].Sphere(q, 0.035f, 0);
                        }
                    }
                prevL = l; prevR = r; has = true;
            }
            pp.Finish(city, "ParkFloor", false);
        }

        // ------------------------------------------------------------------ around the maze

        static void BuildParkBand(LevelBuilder level, Transform city, int band)
        {
            EnsureParkMaterials();
            var root = new GameObject("ParkSurroundings").transform;
            root.SetParent(city.parent, false);   // not under "City": CityVisuals.Optimize must not merge the moving rides
            var pp = new PP();
            var rng = new System.Random(4242);

            // ---- rusty iron fence 1.4 cells outside the maze: missing and leaning posts, a gap for the gate
            float fx0 = -1.4f, fx1 = level.Width - 1 + 1.4f, fy0 = -1.4f, fy1 = level.Height - 1 + 1.4f;
            var gate = level.PlayerStart;
            void FenceRun(Vector3 a, Vector3 b)
            {
                float len = Vector3.Distance(a, b);
                int posts = Mathf.Max(1, Mathf.RoundToInt(len / 0.8f));
                var dir = (b - a).normalized;
                var outw = Vector3.Cross(Vector3.up, dir);
                int gapAt = rng.Next(posts);
                for (int i = 0; i <= posts; i++)
                {
                    if (rng.NextDouble() < 0.07) continue;
                    var p = Vector3.Lerp(a, b, (float)i / posts);
                    var lean = rng.NextDouble() < 0.12 ? outw * Range(rng, -0.25f, 0.25f) : Vector3.zero;
                    pp[pkRust].Beam(p, p + Vector3.up * 0.7f + lean, 0.05f);
                    if (parkSnow && rng.NextDouble() < 0.5) pp[pkSnow].Sphere(p + Vector3.up * 0.72f + lean, 0.035f, 0, true, 0.5f);
                }
                // rails, with one broken section hanging down
                float g0 = (float)gapAt / posts, g1 = (float)(gapAt + 1) / posts;
                foreach (float hy in new[] { 0.6f, 0.2f })
                {
                    pp[pkRust].Beam(a + Vector3.up * hy, Vector3.Lerp(a, b, g0) + Vector3.up * hy, 0.03f);
                    pp[pkRust].Beam(Vector3.Lerp(a, b, g1) + Vector3.up * hy, b + Vector3.up * hy, 0.03f);
                }
                pp[pkRust].Beam(Vector3.Lerp(a, b, g0) + Vector3.up * 0.6f, Vector3.Lerp(a, b, g1) + Vector3.up * 0.05f, 0.03f);
            }
            FenceRun(PW(level, fx0, fy0), PW(level, fx1, fy0));
            FenceRun(PW(level, fx0, fy0), PW(level, fx0, fy1));
            FenceRun(PW(level, fx1, fy0), PW(level, fx1, fy1));
            FenceRun(PW(level, fx0, fy1), PW(level, gate.x - 1.3f, fy1));
            FenceRun(PW(level, gate.x + 1.3f, fy1), PW(level, fx1, fy1));

            // ---- entrance gate: pillars with lanterns (one dead), arch, flickering FUN PARK sign, a CLOSED board
            var gl = PW(level, gate.x - 1.3f, fy1); var gr = PW(level, gate.x + 1.3f, fy1);
            int gi = 0;
            foreach (var gp in new[] { gl, gr })
            {
                pp[pkStoneWhite].Box(gp + Vector3.up * 0.75f, new Vector3(0.42f, 1.5f, 0.42f));
                pp[pkGold].Box(gp + Vector3.up * 1.52f, new Vector3(0.5f, 0.06f, 0.5f));
                if (parkSnow) pp[pkSnow].Box(gp + Vector3.up * 1.565f, new Vector3(0.46f, 0.03f, 0.46f));
                pp[gi == 0 ? pkBulbFlickA : pkBulbDead].Sphere(gp + Vector3.up * 1.64f, 0.07f, 1);
                if (gi == 0) ParkLight(gp + Vector3.up * 1.9f, Hex("#FFC27A"), 2.2f, 0.7f, false, ParkPower.Mode.Flicker, 51f);
                gi++;
            }
            Vector3 Arch(float t) => Vector3.Lerp(gl, gr, t) + Vector3.up * (1.55f + Mathf.Sin(t * Mathf.PI) * 0.55f);
            for (int k = 0; k < 12; k++)
            {
                pp[pkRust].Beam(Arch(k / 12f), Arch((k + 1) / 12f), 0.06f);
                if (k % 3 != 1) pp[k % 2 == 0 ? pkBulbFlickB : pkBulbPink].Sphere(Arch(k / 12f) + Vector3.up * 0.05f, 0.045f, 0);
            }
            var signC = Vector3.Lerp(gl, gr, 0.5f) + Vector3.up * 1.72f;
            var signRot = Quaternion.Euler(35f, 0f, 4f);   // leans back to face the camera, a little crooked
            pp[pkSign].Box(signC, new Vector3(1.9f, 0.42f, 0.06f), signRot);
            pp[pkRust].Box(signC + signRot * new Vector3(0, 0, 0.01f), new Vector3(2.0f, 0.5f, 0.04f), signRot);
            ParkLabel(root, "FUN PARK", signC + signRot * new Vector3(0, 0, -0.05f), signRot, Hex("#C8A050"), 0.045f);
            var closedC = Vector3.Lerp(gl, gr, 0.5f) + new Vector3(0.25f, 1.05f, -0.05f);
            var closedRot = Quaternion.Euler(30f, 0f, -14f);
            pp[pkIron].Beam(Arch(0.42f), closedC + closedRot * new Vector3(-0.25f, 0.12f, 0), 0.012f);
            pp[pkIron].Beam(Arch(0.62f), closedC + closedRot * new Vector3(0.25f, 0.12f, 0), 0.012f);
            pp[pkWhite].Box(closedC, new Vector3(0.62f, 0.22f, 0.03f), closedRot);
            ParkLabel(root, "CLOSED", closedC + closedRot * new Vector3(0, 0, -0.02f), closedRot, Hex("#B01E28"), 0.028f);

            // ---- rides behind the maze (north side, away from the camera)
            float topRow = -band - 1f;
            var wheel = PW(level, level.Width * 0.8f, topRow - 5.5f);
            var coaster = PW(level, level.Width * 0.2f, topRow - 4.5f);
            var swing = PW(level, level.Width * 0.5f - 4.5f, topRow - 3.5f);
            var cups = PW(level, level.Width * 0.5f + 7f, topRow - 2.8f);
            var bumper = PW(level, level.Width + 6.5f, level.Height * 0.5f);
            BuildFerrisWheel(root, wheel);
            BuildCoaster(root, coaster);
            BuildSwingRide(root, swing);
            BuildTeacups(root, cups);
            BuildBumperCars(pp, bumper);

            // ---- boarded-up food stalls along the west and east sides and beside the gate
            var stalls = new List<(Vector3 p, float yaw)>();
            for (int i = 1; i <= 3; i++)
            {
                float gy = level.Height * i / 4f;
                stalls.Add((PW(level, -2.6f, gy), 90f));
                if (i != 2) stalls.Add((PW(level, level.Width + 1.6f, gy), -90f));
            }
            stalls.Add((PW(level, gate.x - 3.6f, level.Height + 1.7f), 180f));
            stalls.Add((PW(level, gate.x + 3.6f, level.Height + 1.7f), 180f));
            int si = 0;
            foreach (var (p, yaw) in stalls) Stall(pp, p, Quaternion.Euler(0, yaw, 0), si++);

            // ---- two playgrounds on both sides of the gate (camera side: everything low)
            var playA = PW(level, gate.x - 12f, level.Height + 2.6f);
            var playB = PW(level, gate.x + 12f, level.Height + 2.6f);
            SwingSet(pp, root, playA + new Vector3(-2.2f, 0, 0), Quaternion.identity, true);
            Slide(pp, playA + new Vector3(0.6f, 0, 0.3f), Quaternion.Euler(0, 90f, 0), 0);
            Seesaw(pp, playA + new Vector3(2.6f, 0, -0.6f), Quaternion.Euler(0, 20f, 0), 1);
            Roundabout(pp, playA + new Vector3(-0.6f, 0, -1.4f), 2);
            Teddy(pp, playA + new Vector3(1.4f, 0, -1.6f), 200f);
            Sandbox(pp, playB + new Vector3(-2.2f, 0, -0.3f), 1);
            SpringRider(pp, playB + new Vector3(-0.4f, 0, -1.2f), 0, 1);
            SpringRider(pp, playB + new Vector3(0.6f, 0, -1.3f), 1, 2);
            SwingSet(pp, root, playB + new Vector3(2.2f, 0, 0.2f), Quaternion.Euler(0, -10f, 0), false);
            Slide(pp, playB + new Vector3(0.1f, 0, 0.6f), Quaternion.Euler(0, -90f, 0), 3);
            Teddy(pp, gl + new Vector3(-0.5f, 0, -0.6f), 120f);   // a lost teddy at the gate
            Bin(pp, playA + new Vector3(3.6f, 0, 0.8f), true, rng);
            Bin(pp, playB + new Vector3(-3.6f, 0, 0.8f), false, rng);
            Bin(pp, PW(level, -2.2f, level.Height * 0.62f), true, rng);
            Bin(pp, PW(level, level.Width + 1.2f, level.Height * 0.4f), true, rng);
            ParkLight(playA + Vector3.up * 1.4f, Hex("#FFB070"), 3.5f, 1.0f, false, ParkPower.Mode.Dying, 61f);
            ParkLight(playB + Vector3.up * 1.4f, Hex("#FFB070"), 3.5f, 1.0f, false, ParkPower.Mode.Flicker, 63f);

            // ---- trees all around: dark pines with snow, bare winter trees; low bushes on the camera side
            var keepOut = new List<(Vector3 c, float r)> { (wheel, 7.5f), (coaster, 12.5f), (swing, 3.2f), (cups, 3f), (bumper, 4.2f), (playA, 4.2f), (playB, 4.2f) };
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
                    Tree(pp, wp, rng, south ? 0.45f : Range(rng, 0.8f, 1.35f), south);
                }
            pp.Finish(root, "Park", true);
            ParkFarCity(level, root, band);
        }

        static void Tree(PP pp, Vector3 p, System.Random rng, float scale, bool bush)
        {
            if (bush)
            {
                pp[rng.NextDouble() < 0.3 ? pkHedgeDead : pkLeaf].Sphere(p + Vector3.up * 0.3f * scale, 0.55f * scale, 1, true, 0.7f);
                if (parkSnow) pp[pkSnow].Sphere(p + Vector3.up * 0.5f * scale, 0.42f * scale, 1, true, 0.35f);
                return;
            }
            if (rng.NextDouble() < 0.4)
            {
                // bare winter tree
                var top = p + Vector3.up * 1.3f * scale;
                pp[pkTrunk].Beam(p, top, 0.1f * scale);
                for (int i = 0, n = 4 + rng.Next(3); i < n; i++)
                {
                    var from = Vector3.Lerp(p, top, Range(rng, 0.45f, 1f));
                    var d = new Vector3(Range(rng, -1f, 1f), Range(rng, 0.4f, 1f), Range(rng, -1f, 1f)).normalized;
                    var to = from + d * Range(rng, 0.4f, 0.8f) * scale;
                    pp[pkTrunk].Beam(from, to, 0.04f * scale);
                    var d2 = new Vector3(Range(rng, -1f, 1f), Range(rng, 0.3f, 1f), Range(rng, -1f, 1f)).normalized;
                    pp[pkTrunk].Beam(to, to + d2 * 0.3f * scale, 0.02f * scale);
                    if (parkSnow && rng.NextDouble() < 0.5) pp[pkSnow].Beam(from + Vector3.up * 0.03f, to + Vector3.up * 0.03f, 0.03f * scale, 0.015f, Vector3.up);
                }
                return;
            }
            // pine: three stacked cones, snow on the tiers
            pp[pkTrunk].Cyl(p, 0.07f * scale, 0.35f * scale, 5, false);
            for (int t = 0; t < 3; t++)
            {
                float y = (0.3f + t * 0.42f) * scale, r = (0.62f - t * 0.16f) * scale, h = 0.75f * scale;
                pp[pkPine].Cone(p + Vector3.up * y, r, h, 7);
                if (parkSnow) pp[pkSnow].Cone(p + Vector3.up * (y + h * 0.45f), r * 0.55f, h * 0.55f + 0.01f, 7);
            }
        }

        static void Stall(PP pp, Vector3 p, Quaternion rot, int index)
        {
            Vector3 L(float x, float y, float z) => p + rot * new Vector3(x, y, z);
            pp[pkWood].Box(L(0, 0.3f, 0.15f), new Vector3(1.3f, 0.6f, 0.5f), rot);          // counter
            pp[pkWood].Box(L(0, 0.55f, -0.3f), new Vector3(1.3f, 1.1f, 0.08f), rot);        // back wall
            for (int i = 0; i < 4; i++)
                pp[pkWhite].Box(L(i < 2 ? -0.6f : 0.6f, 0.55f, i % 2 == 0 ? 0.36f : -0.3f), new Vector3(0.05f, 1.1f, 0.05f), rot);
            // boarded up: planks nailed across the front
            pp[pkWoodOld].Box(L(0, 0.75f, 0.42f), new Vector3(1.35f, 0.1f, 0.03f), rot * Quaternion.Euler(0, 0, 12f));
            pp[pkWoodOld].Box(L(0, 0.85f, 0.43f), new Vector3(1.35f, 0.1f, 0.03f), rot * Quaternion.Euler(0, 0, -9f));
            var tilt = rot * Quaternion.Euler(20f, 0, 0);
            for (int k = 0; k < 7; k++)   // torn striped awning
            {
                if ((k + index) % 4 == 1) continue;
                pp[k % 2 == 0 ? pkRed : pkWhite].Box(L(-0.6f + k * 0.2f, 1.18f, 0.1f), new Vector3(0.2f, 0.04f, (k + index) % 3 == 0 ? 0.6f : 0.95f), tilt);
            }
            if (parkSnow) pp[pkSnow].Box(L(-0.25f + index % 3 * 0.2f, 1.215f, 0.0f), new Vector3(0.45f, 0.02f, 0.35f), tilt);
            for (int k = 0; k < 7; k++) if (k % 2 == index % 2) pp[k % 3 == 0 ? pkBulbDead : pkBulbFlickA].Sphere(L(-0.6f + k * 0.2f, 1.03f, 0.55f), 0.035f, 0);
            // a deflated balloon bunch tied to a post
            var bp = L(0.6f, 0.9f, 0.36f);
            for (int b = 0; b < 3; b++)
            {
                var end = L(0.75f + b * 0.08f, 0.05f, 0.55f + b * 0.06f);
                pp[pkIron].Beam(bp, end, 0.008f);
                pp[pkCabins[(index + b) % 4]].Sphere(end + Vector3.up * 0.03f, 0.06f, 0, true, 0.4f);
            }
        }

        /// <summary>Big ferris wheel (north-east), stopped, a few cabins missing and one fallen on the ground.
        /// Turns once the power is back; the cabins stay upright (ParkSpinner).</summary>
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
                st[pkRust].Beam(new Vector3(-2.8f, 0, sz), axle + new Vector3(0, 0, sz), 0.16f);
                st[pkRust].Beam(new Vector3(2.8f, 0, sz), axle + new Vector3(0, 0, sz), 0.16f);
                st[pkRust].Beam(new Vector3(-1.4f, AxleY * 0.5f, sz), new Vector3(1.4f, AxleY * 0.5f, sz), 0.1f);
            }
            st[pkSteel].Cyl(axle + new Vector3(0, 0, -Half - 0.3f), 0.18f, 2f * Half + 0.6f, 10, true, Quaternion.Euler(90f, 0, 0));
            st[pkStoneWhite].Box(new Vector3(0, 0.12f, 0), new Vector3(6.6f, 0.24f, 2.2f));
            if (parkSnow) st[pkSnow].Box(new Vector3(0, 0.25f, 0), new Vector3(6.4f, 0.03f, 2.0f));
            st[pkWood].Box(new Vector3(0, 0.55f, -1.4f), new Vector3(1.2f, 0.7f, 0.8f));
            st[pkBulbDead].Box(new Vector3(0, 0.95f, -1.4f), new Vector3(1.3f, 0.06f, 0.9f));
            // the fallen cabin, on its side in the snow
            st[pkCabins[2]].Box(new Vector3(-3.6f, 0.22f, -1.6f), new Vector3(0.6f, 0.45f, 0.5f), Quaternion.Euler(0, 25f, 75f));
            st.Finish(root, "WheelFrame", true);

            var rotor = new GameObject("Wheel").transform;
            rotor.SetParent(root, false);
            rotor.localPosition = axle;
            rotor.localRotation = Quaternion.Euler(0, 0, 7f);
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
                    if (i % 9 != 4) wp[pkNeonViolet].Beam(p0 * (R - 0.25f) + Vector3.forward * z, p1 * (R - 0.25f) + Vector3.forward * z, 0.05f, 0.05f, Vector3.forward);
                    if (i % 2 == 0 && i % 6 != 0) wp[i % 4 == 0 ? pkBulbPink : pkBulbBlue].Sphere(p0 * (R + 0.08f) + Vector3.forward * z, 0.06f, 0);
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
                wp[pkSteel].Beam(d * R + Vector3.forward * -Half, d * R + Vector3.forward * Half, 0.07f);
            }
            wp[pkGold].Sphere(Vector3.zero, 0.45f, 1, false);
            wp[pkBulbFlickA].Sphere(Vector3.forward * -0.45f, 0.18f, 1);
            wp.Finish(rotor, "Wheel", false);

            var cabins = new List<Transform>();
            for (int i = 0; i < Spokes; i++)
            {
                if (i == 2 || i == 7 || i == 11) continue;   // missing cabins
                float a = i * Mathf.PI * 2f / Spokes;
                var cab = new GameObject("Cabin").transform;
                cab.SetParent(rotor, false);
                cab.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R;
                var cp = new PP();
                var m = pkCabins[i % pkCabins.Length];
                cp[pkSteel].Beam(Vector3.zero, Vector3.down * 0.35f, 0.04f);
                cp[m].Box(new Vector3(0, -0.6f, 0), new Vector3(0.6f, 0.45f, 0.5f));
                cp[i % 3 == 0 ? pkBulbFlickB : pkBulbDead].Box(new Vector3(0, -0.55f, -0.255f), new Vector3(0.45f, 0.14f, 0.01f));
                cp[pkWhite].Cone(new Vector3(0, -0.37f, 0), 0.38f, 0.16f, 8);
                if (parkSnow) cp[pkSnow].Cone(new Vector3(0, -0.33f, 0), 0.3f, 0.14f, 8);
                cp.Finish(cab, "Cabin", false);
                cabins.Add(cab);
            }
            var spin = rotor.gameObject.AddComponent<ParkSpinner>();
            spin.axis = Vector3.forward;
            spin.degreesPerSecond = 7f;
            spin.keepUpright = cabins.ToArray();
            ParkLight(basePos + axle + Vector3.back * 1.2f, Hex("#B070FF"), 10f, 2.6f, false, ParkPower.Mode.Dying, 71f);
        }

        /// <summary>Roller coaster (north-west): faded red rails on white supports, the train parked at the station
        /// until the power is back.</summary>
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
                if (i % 2 == 0 && i % 26 != 13) pp[pkRust].Beam(p - side * 0.28f + Vector3.down * 0.05f, p + side * 0.28f + Vector3.down * 0.05f, 0.06f);
                if (i % 5 == 0)
                {
                    var g = new Vector3(p.x, center.y, p.z);
                    pp[pkWhite].Beam(g, p + Vector3.down * 0.08f, 0.09f);
                    if (p.y - center.y > 2.4f) pp[pkWhite].Beam(g + side * 0.6f, p + Vector3.down * 0.08f + side * 0.1f, 0.06f);
                    pp[pkStoneWhite].Box(g + Vector3.up * 0.05f, new Vector3(0.28f, 0.1f, 0.28f));
                }
                if (i % 3 == 0 && (i / 3) % 4 != 2) pp[(i / 3) % 3 == 0 ? pkBulbPink : (i / 3) % 3 == 1 ? pkBulbDead : pkBulbBlue].Sphere(p + side * 0.3f, 0.04f, 0);
            }
            mb.Tube(rails[0], 0.05f, 6, true);
            mb.Tube(rails[1], 0.05f, 6, true);
            Visuals.MeshPart("CoasterRails", root, mb.ToMesh("CoasterRails"), pkCoasterRail, true);
            int low = 0;
            for (int i = 0; i < Samples; i++) if (path[i].y < path[low].y) low = i;
            var sp = new Vector3(path[low].x, center.y, path[low].z);
            pp[pkWood].Box(sp + new Vector3(0, 0.35f, -0.9f), new Vector3(1.8f, 0.7f, 0.6f));
            for (int k = 0; k < 9; k++) if (k != 3 && k != 6) pp[k % 2 == 0 ? pkRed : pkWhite].Box(sp + new Vector3(-0.8f + k * 0.2f, 1.25f, 0), new Vector3(0.2f, 0.05f, 1.6f));
            if (parkSnow) pp[pkSnow].Box(sp + new Vector3(0, 1.29f, 0), new Vector3(1.7f, 0.03f, 1.5f));
            for (int i = 0; i < 4; i++) pp[pkWhite].Box(sp + new Vector3(i < 2 ? -0.85f : 0.85f, 0.62f, i % 2 == 0 ? -0.75f : 0.75f), new Vector3(0.06f, 1.24f, 0.06f));
            pp.Finish(root, "Coaster", true);

            var cars = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                var car = new GameObject("CoasterCar").transform;
                car.SetParent(root, false);
                var cp = new PP();
                cp[i == 0 ? pkCabins[1] : pkCabins[0]].Box(new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.24f, 0.62f));
                cp[pkIron].Box(new Vector3(0, 0.36f, -0.05f), new Vector3(0.46f, 0.1f, 0.3f));
                if (parkSnow) cp[pkSnow].Box(new Vector3(0, 0.33f, 0.18f), new Vector3(0.44f, 0.03f, 0.22f));
                cp.Finish(car, "Car", false);
                cars.Add(car);
            }
            root.gameObject.AddComponent<ParkCoaster>().Init(path.ToArray(), cars.ToArray(), 0.68f, low);
            ParkLight(center + Vector3.up * 3f, Hex("#FF5A8A"), 9f, 1.6f, false, ParkPower.Mode.Dying, 81f);
        }

        /// <summary>Swing ride (north): striped canopy on a tower, seats hanging still until the power is back.</summary>
        static void BuildSwingRide(Transform parent, Vector3 basePos)
        {
            var root = new GameObject("SwingRide").transform;
            root.SetParent(parent, false);
            root.position = basePos;
            var st = new PP();
            st[pkStoneWhite].Cyl(Vector3.zero, 2.2f, 0.12f, 20);
            st[pkSteel].Cyl(Vector3.zero, 0.22f, 3.9f, 10);
            for (int k = 0; k < 6; k++) st[k % 2 == 0 ? pkBulbBlue : pkBulbDead].Cyl(new Vector3(0, 0.5f + k * 0.55f, 0), 0.24f, 0.05f, 10);
            st.Finish(root, "SwingTower", true);
            var top = new GameObject("SwingTop").transform;
            top.SetParent(root, false);
            top.localPosition = new Vector3(0, 3.9f, 0);
            var tp = new PP();
            for (int i = 0; i < 16; i++)
            {
                float a0 = i * Mathf.PI * 2f / 16, a1 = (i + 1) * Mathf.PI * 2f / 16;
                tp[i % 2 == 0 ? pkSeatBlue : pkWhite].Wedge(a0, a1, 1.9f, 0f, 0.05f, 0.7f, true, false);
                tp[pkIron].Wedge(a0, a1, 1.9f, 0f, 0.05f, 0.7f, false, true);
                if (parkSnow && i % 2 == 0) tp[pkSnow].Wedge(a0 + 0.05f, a1 - 0.05f, 1.2f, 0.27f, 0.2f, 0.67f, true, false);
            }
            tp[pkGold].Sphere(Vector3.up * 0.78f, 0.12f, 1);
            const int Seats = 12;
            for (int i = 0; i < Seats; i++)
            {
                float a = i * Mathf.PI * 2f / Seats;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var hang = d * 1.7f;
                var seat = hang + Vector3.down * 2.3f;   // hanging straight down: the ride is stopped
                tp[i % 2 == 0 ? pkBulbFlickA : pkBulbDead].Sphere(d * 1.92f, 0.05f, 0);
                if (i == 4) continue;   // a missing seat
                tp[pkIron].Beam(hang, seat + Vector3.up * 0.1f, 0.02f);
                tp[pkSeatBlue].Box(seat, new Vector3(0.22f, 0.08f, 0.22f), Quaternion.LookRotation(new Vector3(-d.z, 0, d.x)));
            }
            tp.Finish(top, "SwingTop", false);
            top.gameObject.AddComponent<ParkSpinner>().degreesPerSecond = 45f;
        }

        /// <summary>Teacup ride (north): five cups on a turning platform, each cup turns too (with power).</summary>
        static void BuildTeacups(Transform parent, Vector3 basePos)
        {
            var root = new GameObject("Teacups").transform;
            root.SetParent(parent, false);
            root.position = basePos;
            var st = new PP();
            st[pkStoneWhite].Cyl(Vector3.zero, 2.4f, 0.1f, 24);
            for (int i = 0; i < 24; i++)
            {
                if (i % 5 == 2) continue;
                float a = i * Mathf.PI * 2f / 24;
                st[i % 2 == 0 ? pkBulbFlickB : pkBulbDead].Sphere(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.42f + Vector3.up * 0.12f, 0.04f, 0);
            }
            st.Finish(root, "TeacupBase", true);
            var plat = new GameObject("Platform").transform;
            plat.SetParent(root, false);
            plat.localPosition = Vector3.up * 0.1f;
            var pp = new PP();
            pp[pkWoodOld].Cyl(Vector3.zero, 2.2f, 0.04f, 24);
            if (parkSnow) pp[pkSnow].Cyl(new Vector3(0.6f, 0.04f, -0.4f), 0.7f, 0.01f, 10);
            pp.Finish(plat, "Platform", true);
            plat.gameObject.AddComponent<ParkSpinner>().degreesPerSecond = -12f;
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5;
                var cup = new GameObject("Cup").transform;
                cup.SetParent(plat, false);
                cup.localPosition = new Vector3(Mathf.Cos(a), 0.04f, Mathf.Sin(a)) * 1.35f;
                var cp = new PP();
                var m = pkCabins[i % 4];
                cp[m].Cyl(Vector3.zero, 0.32f, 0.08f, 12);
                cp[m].Cyl(new Vector3(0, 0.08f, 0), 0.42f, 0.3f, 12, false);
                cp[pkWhite].Cyl(new Vector3(0, 0.38f, 0), 0.44f, 0.04f, 12, false);
                cp[pkIron].Cyl(new Vector3(0, 0.08f, 0), 0.06f, 0.25f, 6);
                cp[pkIron].Cyl(new Vector3(0, 0.33f, 0), 0.2f, 0.03f, 10);   // steering wheel
                cp[m].Beam(new Vector3(0.42f, 0.32f, 0), new Vector3(0.58f, 0.2f, 0), 0.06f);   // handle
                if (parkSnow) cp[pkSnow].Cyl(new Vector3(0, 0.1f, 0), 0.38f, 0.02f, 12);
                cp.Finish(cup, "Cup", true);
                cup.gameObject.AddComponent<ParkSpinner>().degreesPerSecond = (i % 2 == 0 ? 40f : -55f);
            }
            ParkLight(basePos + Vector3.up * 1.6f, Hex("#FF8AD0"), 4.5f, 1.2f, false, ParkPower.Mode.Flicker, 91f);
        }

        /// <summary>Kiddie bumper cars (east, outside the fence): an empty arena, cars left where they stopped, one flipped.</summary>
        static void BuildBumperCars(PP pp, Vector3 c)
        {
            const float W = 5f, D = 3.6f;
            pp[pkArenaFloor].Box(c + Vector3.up * 0.03f, new Vector3(W, 0.06f, D));
            if (parkSnow) { pp[pkSnow].Box(c + new Vector3(-1.4f, 0.065f, 1.1f), new Vector3(1.4f, 0.01f, 0.9f)); pp[pkSnow].Box(c + new Vector3(1.6f, 0.065f, -1.2f), new Vector3(1.0f, 0.01f, 0.7f)); }
            foreach (var s in new[] { -1, 1 })
            {
                pp[pkCabins[1]].Box(c + new Vector3(0, 0.15f, s * D / 2), new Vector3(W, 0.18f, 0.08f));
                pp[pkCabins[1]].Box(c + new Vector3(s * W / 2, 0.15f, 0), new Vector3(0.08f, 0.18f, D));
                for (int i = 0; i < 3; i++)   // posts holding the ceiling grid
                    pp[pkRust].Beam(c + new Vector3(-W / 2 + i * W / 2, 0, s * D / 2), c + new Vector3(-W / 2 + i * W / 2, 1.6f, s * D / 2), 0.06f);
            }
            for (int i = 0; i <= 4; i++) pp[pkIron].Beam(c + new Vector3(-W / 2 + i * W / 4, 1.6f, -D / 2), c + new Vector3(-W / 2 + i * W / 4, 1.6f, D / 2), 0.02f);
            for (int i = 0; i <= 3; i++) pp[pkIron].Beam(c + new Vector3(-W / 2, 1.6f, -D / 2 + i * D / 3), c + new Vector3(W / 2, 1.6f, -D / 2 + i * D / 3), 0.02f);
            var cars = new[] { (new Vector3(-1.6f, 0, -0.8f), 30f), (new Vector3(-0.3f, 0, 0.9f), 150f), (new Vector3(0.9f, 0, -0.4f), 260f), (new Vector3(1.8f, 0, 1.0f), 80f), (new Vector3(-1.9f, 0, 1.1f), 200f) };
            for (int i = 0; i < cars.Length; i++)
            {
                var (o, yaw) = cars[i];
                var r = Quaternion.Euler(i == 2 ? 180f : 0f, yaw, 0);   // one flipped
                var p = c + o + Vector3.up * (i == 2 ? 0.35f : 0.06f);
                pp[pkRubber].Box(p + r * new Vector3(0, 0.08f, 0), new Vector3(0.62f, 0.1f, 0.46f), r);
                pp[pkCabins[i % 4]].Box(p + r * new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.16f, 0.38f), r);
                pp[pkIron].Beam(p + r * new Vector3(-0.15f, 0.25f, 0), p + r * new Vector3(-0.15f, 1.5f, 0), 0.015f);   // pole to the grid
            }
            pp[pkBulbDead].Box(c + new Vector3(0, 1.66f, -D / 2), new Vector3(W * 0.6f, 0.08f, 0.04f));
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

        // ------------------------------------------------------------------ cold night atmosphere

        static void ApplyParkAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex("#0D1124");
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#66709E");
            RenderSettings.ambientEquatorColor = Hex("#454460");
            RenderSettings.ambientGroundColor = Hex("#1E2A1C");

            Light moon = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { moon = l; break; }
            if (moon == null) moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Hex("#A8BCEC");
            moon.intensity = 1.25f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.sun = moon;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#0D1124"); }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.65f;
            bloom.threshold.value = 1.0f;
            bloom.scatter.value = 0.65f;
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = 0.8f;
            color.contrast.value = 12f;
            color.saturation.value = 6f;   // 10 Dec: greener and brighter, like the first version
            var split = profile.Add<SplitToning>(true);
            split.shadows.value = Hex("#34406E");
            split.highlights.value = Hex("#FFC890");
            split.balance.value = -12f;
            var vignette = profile.Add<Vignette>(true);
            vignette.color.value = Color.black;
            vignette.intensity.value = 0.34f;
            vignette.smoothness.value = 0.45f;
            var grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Thin1;
            grain.intensity.value = 0.08f;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var volume = new GameObject("RealisticPostFX").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 11f;
            volume.sharedProfile = profile;
        }
    }
}
