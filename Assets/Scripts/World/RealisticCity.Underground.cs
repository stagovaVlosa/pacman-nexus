using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nexus
{
    /// <summary>
    /// Level 3 "Underground Transit" look. v5 (6 Dec): NEON METRO (user: the rusty orange look was unreadable) -
    /// dark clean tunnel blocks, glossy black floor, every metro line glows in its own colour (A cyan, B magenta,
    /// C yellow) along the maze edges, white platforms, cool white lamps. Before 6 Dec: rusty industrial (24 Nov). Used instead of the city when the level theme is
    /// LevelTheme.UndergroundTransit and LevelBuilder.realisticLook is on. Same grid and gameplay as every level:
    ///  - wall cells become tunnel walls: grimy white metro tiles at the bottom, a coloured line stripe, raw concrete
    ///    with water stains above; pipes, cable trays and fluorescent lamps along the corridors; the open "ceiling"
    ///    (the top of the walls) is dark concrete with vents, so the top-down camera can see in;
    ///  - track cells ('=', '|') get ballast, sleepers and steel rails; tracks run on into dark tunnel mouths at the edge;
    ///  - platform cells ('_') are raised tiled platforms with a yellow safety edge;
    ///  - parked train cells ('T') become abandoned metro carriages (they are walls, so they fade like buildings);
    ///  - red warning lamps along the tracks, line-coloured station signs, a few neon accents;
    ///  - dark cold fog, low ambient light, filmic grading.
    /// Everything is generated in code (no downloaded assets). Lights are capped for weak GPUs.
    /// </summary>
    public static partial class RealisticCity
    {
        static bool Under => CityVisuals.CurrentTheme == LevelTheme.UndergroundTransit;

        const float TunnelH = 1.12f;          // normal tunnel wall height
        const int MaxTunnelLights = 70;       // cool fluorescent point lights
        static int tunnelLights;
        static readonly List<Vector3> tunnelLightSpots = new List<Vector3>();
        static readonly List<Vector3> redLightSpots = new List<Vector3>();

        static Material[] tunnelWallMats;
        static Material stationWallMat, tunnelTopMat, tunnelFloorMat, platformMat, ballastMat, trainMat;
        static Material tunnelLampMat, railSteelMat, sleeperMat, pipeMat, trainRoofMat, signPanelMat, glassDarkMat, copingMat, trackLedMat;
        static Material rockMat, cableMat, ribMat, rustMat;
        static readonly Color Sodium = Hex("#DDF0FF");   // v5: cool white lamps (name kept)

        // metro line colours (v5): line A cyan, line B magenta, line C (north-south) yellow
        static readonly Color LineOrange = Hex("#19E3FF"), LineTeal = Hex("#FF2BD6"), LineRed = Hex("#FFD23A");

        /// <summary>Colour of the metro line a track cell belongs to: the north-south line is yellow, the east-west
        /// lines alternate cyan / magenta from top to bottom.</summary>
        static Color TrackLineColor(LevelBuilder level, Vector2Int c)
        {
            if (level.TrackVertical.TryGetValue(c, out var v) && v) return LineRed;
            var rows = new SortedSet<int>();
            foreach (var t in level.TrackCells) if (level.TrackVertical.TryGetValue(t, out var tv) && !tv) rows.Add(t.y);
            int i = 0;
            foreach (var y in rows) { if (y == c.y) break; i++; }
            return i % 2 == 0 ? LineOrange : LineTeal;
        }

        // ------------------------------------------------------------------ materials

        static void EnsureUndergroundMaterials()
        {
            EnsureMaterials();
            if (tunnelWallMats != null && tunnelWallMats[0] != null) return;
            tunnelWallMats = new[]
            {
                Pbr("FacadeTunnel", MakeTunnelWall(61, LineOrange), Color.white),
                Pbr("FacadeTunnel2", MakeTunnelWall(62, LineTeal), Color.white),
                Pbr("FacadeTunnel3", MakeTunnelWall(63, LineRed), Color.white),
            };
            stationWallMat = Pbr("FacadeStation", MakeTunnelWall(64, LineOrange * 0.85f, true), Color.white);
            tunnelTopMat = Pbr("RoofTunnel", MakeTunnelTop(65), Color.white);   // flat dark panels: the glowing edges outline the maze
            tunnelFloorMat = Pbr("TunnelFloor", MakeTunnelFloor(66), Color.white);
            platformMat = Pbr("PlatformTiles", MakePlatformTiles(67), Color.white);
            ballastMat = Pbr("Ballast", MakeGravel(68), Hex("#5A606A"));
            trainMat = Pbr("FacadeTrain", MakeTrainBody(69), Color.white);
            tunnelLampMat = Plain("TunnelLamp", Hex("#FFC080"), 0f, 0.5f, Sodium * 2.6f);
            rockMat = Pbr("RoofRock", MakeRock(70), Color.white);
            cableMat = Plain("Cables", Hex("#141210"), 0.1f, 0.45f);
            ribMat = Plain("TunnelRib", Hex("#2A2E36"), 0.6f, 0.55f);
            rustMat = Plain("RustSteel", Hex("#2C3038"), 0.7f, 0.5f);   // v5: dark steel (name kept)
            railSteelMat = Plain("RailSteel", Hex("#C4CAD2"), 0.9f, 0.86f, Hex("#8090A0") * 0.12f);
            sleeperMat = Plain("Sleeper", Hex("#3A3E45"), 0f, 0.3f);
            trackLedMat = Plain("TrackLed", Hex("#BFF6FF"), 0f, 0.5f, Hex("#7FEFFF") * 2.2f);
            pipeMat = Plain("Pipe", Hex("#2A2E35"), 0.7f, 0.5f);
            trainRoofMat = Plain("TrainRoof", Hex("#4A4F56"), 0.7f, 0.4f);
            signPanelMat = Plain("SignPanel", Hex("#111418"), 0.3f, 0.6f);
            glassDarkMat = Plain("TrainGlass", Hex("#0C1014"), 0f, 0.95f, Hex("#4A6A80") * 0.15f);
            copingMat = rustMat;
        }

        // ------------------------------------------------------------------ walls (maze blocks + parked trains)

        static void BuildUndergroundWalls(LevelBuilder level, Transform wallsRoot)
        {
            EnsureUndergroundMaterials();
            tunnelLights = 0;
            tunnelLightSpots.Clear();
            redLightSpots.Clear();
            var used = new HashSet<Vector2Int>(level.ParkedTrainCells);
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (level.IsWalkable(c) || used.Contains(c) || level.ViewCells.Contains(c)) continue;
                    var r = GrowRect(c, used, p => level.InBounds(p) && !level.IsWalkable(p) && !level.ParkedTrainCells.Contains(p) && !level.ViewCells.Contains(p), 4, 4);
                    BuildTunnelBlock(level, r, wallsRoot);
                }
            BuildParkedTrains(level, wallsRoot);
            BuildRingCityView(level, wallsRoot);   // Ring Line: the city in the middle of the ring
        }

        static void BuildTunnelBlock(LevelBuilder level, Block r, Transform parent)
        {
            float cs = level.cellSize;
            var rng = Rng(new Vector2Int(r.x, r.y), 13);
            var nw = level.CellToWorld(new Vector2Int(r.x, r.y));
            float xMin = nw.x - cs * 0.5f, xMax = xMin + r.w * cs;
            float zMax = nw.z + cs * 0.5f, zMin = zMax - r.d * cs;

            bool bottom = r.y + r.d - 1 == level.Height - 1;
            bool top = r.y == 0;
            float h = bottom ? 0.5f : top ? 1.55f : TunnelH + Range(rng, 0f, 0.22f);

            // Station wall when the block faces a platform
            bool station = false;
            for (int j = 0; j < r.d && !station; j++)
                for (int i = 0; i < r.w && !station; i++)
                    foreach (var d in Dirs)
                        if (level.PlatformCells.Contains(new Vector2Int(r.x + i, r.y + j) + d)) { station = true; break; }
            var wallMat = station ? stationWallMat : tunnelWallMats[rng.Next(tunnelWallMats.Length)];

            var root = new GameObject($"Building_{r.x}_{r.y}").transform;
            root.SetParent(parent, false);
            root.position = new Vector3((xMin + xMax) / 2f, 0f, (zMin + zMax) / 2f);
            var b = new BuildingParts(root.position);

            var c0 = new Vector3((xMin + xMax) / 2f, h / 2f, (zMin + zMax) / 2f);
            var s0 = new Vector3(xMax - xMin, h, zMax - zMin);
            b.Get(wallMat).Sides(c0, s0, 2f, 1.2f, c0.x + c0.z);
            // Top: flat dark panels (v5) - the glowing line edges outline the maze from above
            b.Get(tunnelTopMat).Top(c0, s0, 2f);

            // Details on every face that looks into a corridor
            for (int j = 0; j < r.d; j++)
                for (int i = 0; i < r.w; i++)
                {
                    var c = new Vector2Int(r.x + i, r.y + j);
                    foreach (var d in Dirs)
                    {
                        var n = c + d;
                        if (!level.IsWalkable(n)) continue;
                        FaceDetails(level, b, c, d, n, h, rng);
                    }
                }
            b.Finish(root);
        }

        static void FaceDetails(LevelBuilder level, BuildingParts b, Vector2Int c, Vector2Int d, Vector2Int n, float h, System.Random rng)
        {
            float cs = level.cellSize;
            var wd = new Vector3(d.x, 0, -d.y);
            var along = new Vector3(Mathf.Abs(wd.z), 0, Mathf.Abs(wd.x));
            var face = level.CellToWorld(c) + wd * (cs * 0.5f);
            bool track = level.TrackCells.Contains(n);
            bool platform = level.PlatformCells.Contains(n);
            int hash = (c.x * 7 + c.y * 13) & 0x7fffffff;

            // Edge on top of the wall along the corridor (outlines the maze from above): rusty steel angle, yellow next
            // to the tracks, and a bundle of black cables lying behind it
            // v5 neon edge: along a track it glows in that metro line's colour, along platforms white, along
            // walkways a dim blue - from above the maze is drawn in light
            var edgeCol = track ? TrackLineColor(level, n) : platform ? Hex("#EAF6FF") : Hex("#2A5A80");
            b.Get(darkMetalMat).Box(face - wd * 0.05f + Vector3.up * (h + 0.008f), along * cs + Abs(wd) * 0.1f + Vector3.up * 0.016f, 1f);
            b.Get(SignMat(edgeCol)).Box(face - wd * 0.03f + Vector3.up * (h + 0.02f), along * cs + Abs(wd) * (track ? 0.05f : 0.035f) + Vector3.up * 0.018f, 1f);

            if (h > 0.8f)
            {
                // Pipes and a cable tray high on the wall
                if (rng.NextDouble() < 0.55)
                    b.Get(pipeMat).Box(face + wd * 0.035f + Vector3.up * (h - 0.2f), along * cs + Abs(wd) * 0.05f + Vector3.up * 0.05f, 1f);
                if (rng.NextDouble() < 0.35)
                    b.Get(darkMetalMat).Box(face + wd * 0.03f + Vector3.up * (h - 0.32f), along * cs + Abs(wd) * 0.06f + Vector3.up * 0.015f, 1f);

                // Fluorescent lamp every third cell (+ a real light where none is near)
                if (hash % 3 == 0)
                {
                    b.Get(tunnelLampMat).Box(face + wd * 0.03f + Vector3.up * (h - 0.09f), along * 0.36f + Abs(wd) * 0.05f + Vector3.up * 0.03f, 1f);
                    var lp = face + wd * 0.32f + Vector3.up * (h - 0.18f);
                    if (tunnelLights < MaxTunnelLights && FarFrom(tunnelLightSpots, lp, 3.0f))
                    {
                        tunnelLightSpots.Add(lp);
                        tunnelLights++;
                        AddLight(lp, Color.Lerp(Hex("#CFE6FF"), Hex("#9EE8FF"), (float)rng.NextDouble()), 3.8f, 3.0f, true);
                    }
                }
            }

            // Red warning lamps along the train lines
            if (track && hash % 3 == 1)
            {
                b.Get(redLightMat).Box(face + wd * 0.02f + Vector3.up * 0.3f, along * 0.07f + Abs(wd) * 0.03f + Vector3.up * 0.07f, 1f);
                var rp = face + wd * 0.2f + Vector3.up * 0.3f;
                if (FarFrom(redLightSpots, rp, 6f))
                {
                    redLightSpots.Add(rp);
                    AddLight(rp, Hex("#FF2A2A"), 1.5f, 1.4f, false);
                }
            }

            // Station name boards along the platforms (line colour by position on the map)
            if (platform && hash % 4 == 0 && h > 0.8f)
            {
                var lineCol = level.TrackCells.Contains(n + d) ? TrackLineColor(level, n + d) : c.y < level.Height / 2 ? LineOrange : LineTeal;
                b.Get(signPanelMat).Box(face + wd * 0.02f + Vector3.up * 0.72f, along * 0.55f + Abs(wd) * 0.03f + Vector3.up * 0.18f, 1f);
                b.Get(SignMat(lineCol)).Box(face + wd * 0.036f + Vector3.up * 0.77f, along * 0.48f + Abs(wd) * 0.01f + Vector3.up * 0.03f, 1f);
                b.Get(SignMat(Hex("#E8EEF5"))).Box(face + wd * 0.036f + Vector3.up * 0.7f, along * 0.3f + Abs(wd) * 0.01f + Vector3.up * 0.02f, 1f);
            }
            else if (!track && !platform && h > 0.8f && rng.NextDouble() < 0.1)
            {
                // Neon accents (ads / exit markers) on the walkway walls
                var col = rng.NextDouble() < 0.5 ? Hex("#FF2BD6") : Hex("#19E3FF");
                b.Get(SignMat(col)).Box(face + wd * 0.03f + Vector3.up * 0.55f, along * 0.05f + Abs(wd) * 0.02f + Vector3.up * 0.32f, 1f);
            }
        }

        static bool FarFrom(List<Vector3> spots, Vector3 p, float dist)
        {
            foreach (var q in spots) if ((q - p).sqrMagnitude < dist * dist) return false;
            return true;
        }

        /// <summary>Each straight run of 'T' cells becomes one abandoned train (1-2 carriages).</summary>
        static void BuildParkedTrains(LevelBuilder level, Transform parent)
        {
            float cs = level.cellSize;
            var done = new HashSet<Vector2Int>();
            foreach (var start in level.ParkedTrainCells)
            {
                if (done.Contains(start)) continue;
                bool horiz = level.ParkedTrainCells.Contains(start + E) || level.ParkedTrainCells.Contains(start + W)
                             || !(level.ParkedTrainCells.Contains(start + N) || level.ParkedTrainCells.Contains(start + S));
                var step = horiz ? E : S;
                var back = horiz ? W : N;
                var first = start;
                while (level.ParkedTrainCells.Contains(first + back)) first += back;
                var cells = new List<Vector2Int>();
                for (var c = first; level.ParkedTrainCells.Contains(c); c += step) { cells.Add(c); done.Add(c); }

                var a = level.CellToWorld(cells[0]);
                var z = level.CellToWorld(cells[cells.Count - 1]);
                var dir = (z - a).sqrMagnitude > 0.001f ? (z - a).normalized : (horiz ? Vector3.right : Vector3.back);
                var side = new Vector3(Mathf.Abs(dir.z), 0, Mathf.Abs(dir.x));
                var root = new GameObject($"Train_{cells[0].x}_{cells[0].y}").transform;
                root.SetParent(parent, false);
                root.position = (a + z) / 2f;
                var b = new BuildingParts(root.position);

                float total = cells.Count * cs - 0.08f;
                int cars = cells.Count >= 4 ? 2 : 1;
                float gap = 0.08f, carLen = (total - gap * (cars - 1)) / cars;
                var p0 = a - dir * (cs * 0.5f - 0.04f);
                for (int k = 0; k < cars; k++)
                {
                    var center = p0 + dir * (k * (carLen + gap) + carLen / 2f);
                    var len = Abs(dir) * carLen;
                    const float y0 = 0.1f, bh = 0.6f, bw = 0.72f;
                    var bodyC = center + Vector3.up * (y0 + bh / 2f);
                    var bodyS = len + side * bw + Vector3.up * bh;
                    b.Get(trainMat).Sides(bodyC, bodyS, 2f, 0.8f, k * 0.37f);
                    b.Get(trainRoofMat).Top(bodyC, bodyS, 1f);
                    // roof: rounded edge strips + an AC unit
                    b.Get(trainRoofMat).Box(center + Vector3.up * (y0 + bh + 0.02f), len * 0.96f + side * (bw * 0.7f) + Vector3.up * 0.04f, 1f);
                    b.Get(metalMat).Box(center + Vector3.up * (y0 + bh + 0.07f), Abs(dir) * Mathf.Min(0.6f, carLen * 0.3f) + side * 0.4f + Vector3.up * 0.06f, 0.5f);
                    // bogies
                    foreach (float f in new[] { -0.32f, 0.32f })
                        b.Get(darkMetalMat).Box(center + dir * (carLen * f) + Vector3.up * 0.07f, Abs(dir) * 0.42f + side * 0.6f + Vector3.up * 0.1f, 0.5f);
                    if (k < cars - 1)
                        b.Get(darkMetalMat).Box(center + dir * (carLen / 2f + gap / 2f) + Vector3.up * 0.3f, Abs(dir) * gap + side * 0.3f + Vector3.up * 0.3f, 0.5f);
                }
                // cab windows and dim red tail lamps at both ends
                foreach (var endSign in new[] { -1f, 1f })
                {
                    var endP = root.position + dir * (endSign * (total / 2f + 0.005f));
                    b.Get(glassDarkMat).Box(endP + Vector3.up * 0.5f, Abs(dir) * 0.02f + side * 0.56f + Vector3.up * 0.16f, 1f);
                    foreach (float s in new[] { -0.26f, 0.26f })
                        b.Get(redLightMat).Box(endP + side * s + Vector3.up * 0.25f, Abs(dir) * 0.02f + side * 0.06f + Vector3.up * 0.04f, 1f);
                }
                b.Finish(root);
            }
        }

        // ------------------------------------------------------------------ floor, tracks, platforms, beams

        static void BuildUndergroundFloor(LevelBuilder level, Transform city, int band)
        {
            EnsureUndergroundMaterials();
            float cs = level.cellSize;

            // Concrete floor under everything (wet patches in the texture)
            var ground = new RB(Vector3.zero);
            float pad = band + 14;
            var gMin = level.CellToWorld(new Vector2Int(0, level.Height - 1)) - new Vector3(pad + 0.5f, 0, pad + 0.5f) * cs;
            float gw = (level.Width + pad * 2) * cs, gd = (level.Height + pad * 2) * cs;
            ground.Quad(new Vector3(gMin.x, -0.01f, gMin.z), Vector3.right * gw, Vector3.forward * gd, new Vector2(gMin.x, gMin.z), 4f, 4f);
            Part("Ground", city, ground, tunnelFloorMat, false, true);

            // Tracks: inside the maze, under the parked trains, and on into the tunnel mouths at the edge
            var ballast = new RB(Vector3.zero);
            var sleepers = new RB(Vector3.zero);
            var rails = new RB(Vector3.zero);
            var leds = new RB(Vector3.zero);
            var ribs = new RB(Vector3.zero);
            var third = new RB(Vector3.zero);
            bool IsTrack(Vector2Int p) => level.TrackCells.Contains(p) || level.ParkedTrainCells.Contains(p);
            foreach (var c in AllTrackCells(level, band))
            {
                bool h = IsTrack(c + E) || IsTrack(c + W) || (level.TrackVertical.TryGetValue(c, out var v0) && !v0);
                bool v = IsTrack(c + N) || IsTrack(c + S) || (level.TrackVertical.TryGetValue(c, out var v1) && v1);
                if (!level.InBounds(c)) { bool horizontalEdge = c.x < 0 || c.x >= level.Width; h = horizontalEdge; v = !horizontalEdge; }
                if (!h && !v) h = true;
                var p = level.CellToWorld(c);
                if (h) TrackPiece(ballast, sleepers, rails, p, Vector3.right, !v, cs);
                if (v) TrackPiece(ballast, sleepers, rails, p, Vector3.forward, !h, cs);
                if (h != v && !level.ParkedTrainCells.Contains(c))
                {
                    // Railway at a glance: a yellow-covered third rail on one side, small blue-white track lights on both
                    var dir = h ? Vector3.right : Vector3.forward;
                    var across = new Vector3(dir.z, 0, dir.x);
                    third.Box(p + across * 0.33f + Vector3.up * 0.05f, dir * cs + across * 0.05f + Vector3.up * 0.04f, 1f);
                    // Concrete tunnel ribs over the line every 3 cells: a lintel across + a leg on each side
                    if (level.InBounds(c) && (h ? c.x : c.y) % 3 == 0)
                    {
                        ribs.Box(p + Vector3.up * 1.17f, across * 1.04f + dir * 0.16f + Vector3.up * 0.1f, 1f);
                        foreach (float s in new[] { -0.49f, 0.49f })
                            ribs.Box(p + across * s + Vector3.up * 0.585f, across * 0.07f + dir * 0.14f + Vector3.up * 1.17f, 1f);
                    }
                    if (((c.x + c.y) & 1) == 0)
                        foreach (float s in new[] { -0.45f, 0.45f })
                            leds.Box(p + across * s + Vector3.up * 0.03f, dir * 0.07f + across * 0.04f + Vector3.up * 0.025f, 1f);
                }
            }
            Part("Ballast", city, ballast, ballastMat, false, true);
            Part("Sleepers", city, sleepers, sleeperMat, false, true);
            Part("Rails", city, rails, railSteelMat, false, true);
            Part("ThirdRail", city, third, paintYellowMat, false, true);
            Part("TunnelRibs", city, ribs, ribMat, true, true);
            Part("TrackLights", city, leds, trackLedMat, false, false);

            // Platforms: raised tiled slabs with a yellow safety line on the track side
            var pTop = new RB(Vector3.zero);
            var pSide = new RB(Vector3.zero);
            var pEdge = new RB(Vector3.zero);
            const float PH = 0.11f;
            foreach (var c in level.PlatformCells)
            {
                var p = level.CellToWorld(c);
                var bc = p + Vector3.up * (PH / 2f);
                var bs = new Vector3(cs, PH, cs);
                pTop.Top(bc, bs, 1f);
                pSide.Sides(bc, bs, 1f, 1f, 0f);
                foreach (var d in Dirs)
                {
                    if (!level.TrackCells.Contains(c + d)) continue;
                    var wd = new Vector3(d.x, 0, -d.y);
                    var al = new Vector3(Mathf.Abs(wd.z), 0, Mathf.Abs(wd.x));
                    pEdge.Box(p + wd * (cs * 0.42f) + Vector3.up * (PH + 0.003f), al * cs + Abs(wd) * 0.08f + Vector3.up * 0.006f, 1f);
                }
            }
            Part("PlatformTops", city, pTop, platformMat, false, true);
            Part("PlatformSides", city, pSide, concreteMat, false, true);
            Part("PlatformEdges", city, pEdge, paintYellowMat, false, false);

            // Steel beams across straight corridors (the open ceiling structure), every few cells
            var beams = new RB(Vector3.zero);
            for (int y = 1; y < level.Height - 1; y++)
                for (int x = 1; x < level.Width - 1; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!level.IsWalkable(c) || (x * 5 + y * 3) % 7 != 0) continue;
                    bool ew = !level.IsWalkable(c + N) && !level.IsWalkable(c + S) && level.IsWalkable(c + E) && level.IsWalkable(c + W);
                    bool ns = !level.IsWalkable(c + E) && !level.IsWalkable(c + W) && level.IsWalkable(c + N) && level.IsWalkable(c + S);
                    if (!ew && !ns) continue;
                    var p = level.CellToWorld(c) + Vector3.up * 1.06f;
                    beams.Box(p, ew ? new Vector3(0.07f, 0.08f, cs) : new Vector3(cs, 0.08f, 0.07f), 1f);
                }
            Part("CeilingBeams", city, beams, rustMat, true, false);
        }

        /// <summary>Track cells in the maze + parked train cells + 'band+2' cells beyond every track that reaches the edge.</summary>
        static IEnumerable<Vector2Int> AllTrackCells(LevelBuilder level, int band)
        {
            foreach (var c in level.TrackCells) yield return c;
            foreach (var c in level.ParkedTrainCells) yield return c;
            foreach (var c in TunnelMouthCells(level, band)) yield return c;
        }

        /// <summary>Cells outside the maze that continue a track (or a wrap tunnel) straight out of the border.</summary>
        static List<Vector2Int> TunnelMouthCells(LevelBuilder level, int band, bool includeWraps = false)
        {
            var list = new List<Vector2Int>();
            var sources = new List<Vector2Int>(level.TrackCells);
            if (includeWraps) sources.AddRange(level.WrapCells);
            foreach (var c in sources)
            {
                Vector2Int outDir;
                if (c.x == 0) outDir = W; else if (c.x == level.Width - 1) outDir = E;
                else if (c.y == 0) outDir = N; else if (c.y == level.Height - 1) outDir = S;
                else continue;
                for (int k = 1; k <= band + 2; k++) list.Add(c + outDir * k);
            }
            return list;
        }

        static void TrackPiece(RB ballast, RB sleepers, RB rails, Vector3 p, Vector3 dir, bool withSleepers, float cs)
        {
            var across = new Vector3(dir.z, 0, dir.x);
            ballast.Box(p + Vector3.up * 0.012f, dir * cs + across * 0.96f + Vector3.up * 0.024f, 1f);
            if (withSleepers)
                for (int k = 0; k < 4; k++)
                {
                    float o = (-0.375f + k * 0.25f) * cs;
                    sleepers.Box(p + dir * o + Vector3.up * 0.034f, dir * 0.1f + across * 0.7f + Vector3.up * 0.024f, 1f);
                }
            foreach (float s in new[] { -0.18f, 0.18f })
                rails.Box(p + across * s + Vector3.up * 0.07f, dir * cs + across * 0.045f + Vector3.up * 0.05f, 1f);
        }

        // ------------------------------------------------------------------ surrounding rock / concrete

        static void BuildUndergroundBand(LevelBuilder level, Transform city, int band)
        {
            EnsureUndergroundMaterials();
            int B = band + 2;
            var open = new HashSet<Vector2Int>(TunnelMouthCells(level, band, true));
            // the Ring Line tunnel around the maze stays open
            for (int y = -B; y < level.Height + B; y++)
                for (int x = -B; x < level.Width + B; x++)
                    if (RingLine.OnRing(level, new Vector2Int(x, y))) open.Add(new Vector2Int(x, y));
            var used = new HashSet<Vector2Int>();
            for (int y = -B; y < level.Height + B; y++)
                for (int x = -B; x < level.Width + B; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (level.InBounds(c) || used.Contains(c) || open.Contains(c)) continue;
                    var r = GrowRect(c, used, p => !level.InBounds(p) && !open.Contains(p) && p.x >= -B && p.y >= -B
                                                   && p.x < level.Width + B && p.y < level.Height + B, 5, 5);
                    float cs = level.cellSize;
                    var nw = level.CellToWorld(new Vector2Int(r.x, r.y));
                    float xMin = nw.x - cs * 0.5f, xMax = xMin + r.w * cs;
                    float zMax = nw.z + cs * 0.5f, zMin = zMax - r.d * cs;
                    bool south = r.y >= level.Height, north = r.y + r.d - 1 < 0;
                    float h = south ? 0.45f : north ? 1.7f : 1.35f;
                    var root = new GameObject($"Building_band_{x}_{y}").transform;
                    root.SetParent(city, false);
                    root.position = new Vector3((xMin + xMax) / 2f, 0f, (zMin + zMax) / 2f);
                    var b = new BuildingParts(root.position);
                    var bc = new Vector3(root.position.x, h / 2f, root.position.z);
                    var bs = new Vector3(xMax - xMin, h, zMax - zMin);
                    b.Get(tunnelWallMats[0]).Sides(bc, bs, 2f, 1.2f, bc.x);
                    b.Get(tunnelTopMat).Top(bc, bs, 2f);
                    b.Finish(root);
                }
        }

        // ------------------------------------------------------------------ atmosphere

        static void ApplyUndergroundAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex("#05070C");
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#7A8AA8");
            RenderSettings.ambientEquatorColor = Hex("#3C4458");
            RenderSettings.ambientGroundColor = Hex("#14171E");

            // Cold "work light" from above. No shadows: there is no sun underground, the lamps do the mood,
            // and on the user's laptop GPU the sun shadows cost ~17 ms per frame
            Light key = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { key = l; break; }
            if (key == null) key = new GameObject("WorkLight").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = Hex("#D6E6FF");
            key.intensity = 1.35f;
            key.shadows = LightShadows.None;
            key.transform.rotation = Quaternion.Euler(64f, -30f, 0f);
            RenderSettings.sun = key;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#05060A"); }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.95f;
            bloom.threshold.value = 1.0f;
            bloom.scatter.value = 0.62f;
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = 1.05f;
            color.contrast.value = 20f;
            color.saturation.value = 10f;
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.value = -8f;
            wb.tint.value = 4f;
            var split = profile.Add<SplitToning>(true);
            split.shadows.value = Hex("#0E1E3A");     // deep blue shadows
            split.highlights.value = Hex("#E6F4FF");  // clean white highlights
            split.balance.value = -18f;
            var vignette = profile.Add<Vignette>(true);
            vignette.color.value = Color.black;
            vignette.intensity.value = 0.38f;
            vignette.smoothness.value = 0.5f;
            var grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Thin1;
            grain.intensity.value = 0.08f;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;

            var volume = new GameObject("RealisticPostFX").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 11f;
            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ rock tops

        /// <summary>
        /// Rough rock surface over a wall block (seen from the top-down camera instead of a flat roof): a height field
        /// with world-space Perlin noise (continuous across blocks), flat at the edges so it meets the steel edge strips.
        /// </summary>
        static void RockTop(Transform root, float xMin, float xMax, float zMin, float zMax, float h)
        {
            int nx = Mathf.Max(2, Mathf.RoundToInt((xMax - xMin) * 5f)), nz = Mathf.Max(2, Mathf.RoundToInt((zMax - zMin) * 5f));
            var verts = new Vector3[(nx + 1) * (nz + 1)];
            var uvs = new Vector2[verts.Length];
            var o = root.position;
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(xMin, xMax, (float)i / nx), z = Mathf.Lerp(zMin, zMax, (float)j / nz);
                    float edge = Mathf.Min(Mathf.Min(x - xMin, xMax - x), Mathf.Min(z - zMin, zMax - z));
                    float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((edge - 0.12f) / 0.5f));
                    float n = Mathf.PerlinNoise(x * 1.1f + 17.3f, z * 1.1f + 5.1f) * 0.26f
                            + Mathf.PerlinNoise(x * 3.7f + 3.1f, z * 3.7f + 9.7f) * 0.09f
                            + Mathf.PerlinNoise(x * 9f + 1.7f, z * 9f + 4.2f) * 0.03f;
                    verts[j * (nx + 1) + i] = new Vector3(x, h + 0.01f + fall * n, z) - o;
                    uvs[j * (nx + 1) + i] = new Vector2(x, z) * 0.5f;
                }
            var tris = new int[nx * nz * 6];
            int t = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var mesh = new Mesh { name = "RockTop" };
            mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var go = new GameObject("Roof");
            go.transform.SetParent(root, false);
            go.transform.position = o;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rockMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Rock, 2 x 2 units: layered brown-grey stone, dark cracks, mineral/rust stains, a few damp spots.</summary>
        static TexSet MakeRock(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            for (int py = 0; py < T; py++)
                for (int px = 0; px < T; px++)
                {
                    float u = (float)px / T, v = (float)py / T;
                    float big = Fbm(u, v, 3, 4, seed);
                    float mid = Fbm(u, v, 8, 3, seed + 5);
                    float crack = Mathf.Abs(Fbm(u, v, 5, 3, seed + 9) - 0.5f);
                    float strata = Mathf.Sin((v * 9f + big * 2.5f) * Mathf.PI) * 0.5f + 0.5f;
                    var col = Color.Lerp(Hex("#38342F"), Hex("#655D54"), big * 0.55f + mid * 0.3f + strata * 0.15f);
                    float stain = Fbm(u, v, 4, 2, seed + 21);
                    if (stain > 0.66f) col = Color.Lerp(col, Hex("#6A4A30"), Mathf.InverseLerp(0.66f, 0.85f, stain) * 0.4f);
                    float damp = Mathf.InverseLerp(0.6f, 0.72f, Fbm(u, v, 2, 2, seed + 33));
                    col *= Mathf.Lerp(1f, 0.7f, damp);
                    float hgt = big * 0.6f + mid * 0.4f;
                    if (crack < 0.01f) { col *= Mathf.Lerp(0.55f, 0.85f, crack / 0.01f); hgt *= 0.6f; }   // thin, subtle cracks
                    c.Set(px, py, col, hgt, 0f, Mathf.Lerp(0.12f, 0.55f, damp));
                }
            return c.Build(5f);
        }

        // ------------------------------------------------------------------ procedural textures

        /// <summary>
        /// Tunnel wall, 2 units wide x 1.2 units high (v = height above the floor): grimy white metro tiles up to 0.5,
        /// a band of coloured tiles, then raw concrete panels with water stains. 'station' = cleaner, brighter tiles.
        /// </summary>
        static TexSet MakeTunnelWall(int seed, Color stripe, bool station = false)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            const float TileW = 2f / 14f, TileH = 0.075f, Grout = 0.007f;
            for (int py = 0; py < T; py++)
                for (int px = 0; px < T; px++)
                {
                    float u = (float)px / T, v = (float)py / T;
                    float X = u * 2f, Y = v * 1.2f;
                    float n = Fbm(u, v, 6, 3, seed);
                    float stain = Fbm(u * 1f, v * 0.25f, 16, 2, seed + 7);   // vertical streaks
                    if (Y < 0.04f)
                    {
                        var col = Color.Lerp(Hex("#1C1D20"), Hex("#2A2B2E"), n);
                        c.Set(px, py, col, 0.5f, 0f, 0.55f);
                    }
                    else if (Y < 0.5f)
                    {
                        int row = Mathf.FloorToInt(Y / TileH);
                        float xo = X + (row % 2 == 0 ? 0f : TileW * 0.5f);
                        float fx = Mathf.Repeat(xo, TileW), fy = Mathf.Repeat(Y, TileH);
                        bool grout = fx < Grout || fy < Grout;
                        int tid = Mathf.FloorToInt(xo / TileW) + row * 31;
                        float tv = Hash(tid, row, seed);
                        var tile = station ? Color.Lerp(Hex("#DCE3EA"), Hex("#EEF2F6"), tv) : Color.Lerp(Hex("#22262E"), Hex("#2E333C"), tv);
                        float grime = Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(Y / 0.5f)) * Mathf.Lerp(0.9f, 1f, n);
                        var col = (grout ? Hex("#121418") : tile) * grime;
                        // bevel: tile edges slightly lower
                        float edge = Mathf.Min(Mathf.Min(fx, TileW - fx), Mathf.Min(fy, TileH - fy));
                        float hgt = grout ? 0.2f : Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(edge / 0.012f));
                        c.Set(px, py, col, hgt, 0f, grout ? 0.2f : 0.88f);
                    }
                    else if (Y < 0.56f)
                    {
                        float fx = Mathf.Repeat(X, TileW);
                        bool grout = fx < Grout || Y < 0.5f + Grout;
                        var col = grout ? Hex("#121418") : stripe * Mathf.Lerp(0.85f, 1.1f, Hash(Mathf.FloorToInt(X / TileW), 3, seed));
                        c.Set(px, py, col, grout ? 0.2f : 1f, 0f, grout ? 0.2f : 0.75f);
                        if (!grout) { c.emi[py * T + px] = stripe * 0.9f; c.hasEmission = true; }   // the line stripe glows
                    }
                    else
                    {
                        bool seam = Mathf.Repeat(X, 1f) < 0.008f || Mathf.Abs(Y - 0.92f) < 0.005f;
                        var col = Color.Lerp(Hex("#1A1D23"), Hex("#262A31"), n * 0.7f + Hash(px, py, seed) * 0.3f);
                        float wet = Mathf.InverseLerp(0.52f, 0.7f, stain);
                        col *= Mathf.Lerp(1f, 0.62f, wet);
                        if (seam) col *= 0.5f;
                        c.Set(px, py, col, seam ? 0.2f : 0.6f + n * 0.4f, 0f, Mathf.Lerp(0.22f, 0.6f, wet));
                    }
                }
            return c.Build(3f);
        }

        /// <summary>Top of the tunnel walls seen from above: dark concrete slabs, seams, rust and oil stains, a few grates.</summary>
        static TexSet MakeTunnelTop(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            for (int py = 0; py < T; py++)
                for (int px = 0; px < T; px++)
                {
                    float u = (float)px / T, v = (float)py / T;
                    float X = u * 2f, Y = v * 2f;
                    float n = Fbm(u, v, 4, 4, seed);
                    bool seam = Mathf.Repeat(X, 1f) < 0.01f || Mathf.Repeat(Y, 1f) < 0.01f;
                    int panel = Mathf.FloorToInt(X) + Mathf.FloorToInt(Y) * 7;
                    bool grate = Hash(panel, 1, seed) > 0.72f && Mathf.Repeat(X, 1f) > 0.2f && Mathf.Repeat(X, 1f) < 0.8f
                                 && Mathf.Repeat(Y, 1f) > 0.3f && Mathf.Repeat(Y, 1f) < 0.7f;
                    var col = Color.Lerp(Hex("#0F1115"), Hex("#191C22"), n * 0.7f + Hash(px, py, seed) * 0.3f);
                    if (seam) col *= 0.45f;
                    if (grate)
                    {
                        bool slot = Mathf.Repeat(Y * 20f, 1f) < 0.45f;
                        c.Set(px, py, slot ? Hex("#0A0B0C") : Hex("#4A4D52"), slot ? 0f : 0.8f, 0.7f, 0.45f);
                    }
                    else c.Set(px, py, col, seam ? 0.2f : 0.6f + n * 0.4f, 0f, 0.18f);
                }
            return c.Build(3f);
        }

        /// <summary>Tunnel floor: 4 x 4 units, 1 unit concrete slabs, wet puddles (dark and mirror-like), oil stains.</summary>
        static TexSet MakeTunnelFloor(int seed)
        {
            const int T = 512;
            var c = new PixelCanvas(T, T);
            for (int py = 0; py < T; py++)
                for (int px = 0; px < T; px++)
                {
                    float u = (float)px / T, v = (float)py / T;
                    float X = u * 4f, Y = v * 4f;
                    float big = Fbm(u, v, 4, 4, seed);
                    float wet = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.62f, Fbm(u, v, 3, 3, seed + 50)));
                    float speck = Hash(px, py, seed);
                    bool seam = Mathf.Repeat(X, 1f) < 0.01f || Mathf.Repeat(Y, 1f) < 0.01f;
                    float slab = Hash(Mathf.FloorToInt(X), Mathf.FloorToInt(Y), seed);
                    var col = Color.Lerp(Hex("#1C1F26"), Hex("#2A2E36"), big * 0.5f + speck * 0.3f + slab * 0.2f);
                    if (Fbm(u, v, 6, 2, seed + 9) > 0.7f) col *= 0.7f;   // oil
                    col *= Mathf.Lerp(1f, 0.62f, wet);
                    if (seam) col *= 0.55f;
                    // v5: evenly glossy and flat (wet patches with bumpy normals made noisy white speckles under the lamps)
                    float hgt = seam ? 0.2f : 0.55f + big * 0.05f;
                    c.Set(px, py, col, hgt, 0f, seam ? 0.35f : 0.78f + wet * 0.08f);
                }
            return c.Build(2.5f);
        }

        /// <summary>Platform floor: 1 x 1 unit, 4 x 4 terrazzo tiles.</summary>
        static TexSet MakePlatformTiles(int seed)
        {
            const int T = 256, SL = 64;
            var c = new PixelCanvas(T, T);
            for (int py = 0; py < T; py++)
                for (int px = 0; px < T; px++)
                {
                    float u = (float)px / T, v = (float)py / T;
                    bool seam = px % SL < 2 || py % SL < 2;
                    float t = Hash(px / SL, py / SL, seed);
                    float chip = Hash(px, py, seed);
                    var col = Color.Lerp(Hex("#C9D0D8"), Hex("#E2E7EC"), t * 0.5f + Fbm(u, v, 8, 2, seed) * 0.5f);
                    if (chip > 0.9f) col *= 0.7f; else if (chip < 0.06f) col *= 1.25f;
                    float wet = Fbm(u, v, 2, 2, seed + 4) > 0.6f ? 1f : 0f;
                    col *= Mathf.Lerp(1f, 0.8f, wet);
                    if (seam) c.Set(px, py, col * 0.5f, 0.3f, 0f, 0.3f);
                    else c.Set(px, py, col, 1f, 0f, Mathf.Lerp(0.5f, 0.85f, wet));
                }
            return c.Build(3f);
        }

        /// <summary>
        /// Metro carriage side: 2 units long x 0.8 high (v = height above the floor). Brushed steel, a band of dark windows
        /// (a few still dimly lit), a red line stripe, door seams every unit, grime toward the bottom.
        /// </summary>
        static TexSet MakeTrainBody(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            for (int py = 0; py < T; py++)
                for (int px = 0; px < T; px++)
                {
                    float u = (float)px / T, v = (float)py / T;
                    float X = u * 2f, Y = v * 0.8f;
                    float brushed = Hash(py, 3, seed) * 0.6f + Hash(px / 8, py, seed) * 0.4f;
                    float dirt = Fbm(u, v, 4, 3, seed);
                    var steel = Color.Lerp(Hex("#7E848C"), Hex("#A2A8B0"), brushed);
                    steel *= Mathf.Lerp(0.55f, 1f, Mathf.Clamp01((Y - 0.1f) / 0.4f)) * Mathf.Lerp(0.8f, 1f, dirt);
                    float doorX = Mathf.Repeat(X, 1f);
                    bool doorSeam = Mathf.Abs(doorX - 0.44f) < 0.006f || Mathf.Abs(doorX - 0.56f) < 0.006f;
                    if (Y < 0.16f)
                    {
                        c.Set(px, py, Color.Lerp(Hex("#1A1C20"), Hex("#2A2C30"), dirt), 0.3f, 0.5f, 0.3f);
                    }
                    else if (Y > 0.38f && Y < 0.56f)
                    {
                        float wx = Mathf.Repeat(X, 0.4f);
                        bool frame = wx < 0.05f || Y < 0.395f || Y > 0.545f;
                        if (frame) c.Set(px, py, Hex("#2A2D32"), 0.5f, 0.6f, 0.5f);
                        else
                        {
                            int win = Mathf.FloorToInt(X / 0.4f);
                            bool lit = Hash(win, 5, seed) > 0.45f;
                            c.Set(px, py, Color.Lerp(Hex("#0B1014"), Hex("#1A2630"), (Y - 0.4f) * 4f), 0.2f, 0f, 0.95f);
                            if (lit) { c.emi[py * T + px] = Hex("#BFEFFF") * 0.45f; c.hasEmission = true; }
                        }
                    }
                    else if (Y > 0.29f && Y < 0.335f)
                    {
                        c.Set(px, py, Color.Lerp(Hex("#12B8D8"), Hex("#3FE6FF"), dirt), 1f, 0.3f, 0.6f);
                        c.emi[py * T + px] = Hex("#19E3FF") * 0.5f; c.hasEmission = true;   // glowing line stripe
                    }
                    else
                    {
                        var col = doorSeam ? steel * 0.4f : steel;
                        c.Set(px, py, col, doorSeam ? 0.2f : 0.8f, 0.85f, doorSeam ? 0.3f : 0.55f);
                    }
                }
            return c.Build(2f, 1f);
        }
    }
}
