using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nexus
{
    /// <summary>
    /// Level 4 "DATA CORE" look, the final level (9 Dec, user reference image: steel catwalks over a glowing heat pit,
    /// server racks, red laser gates, blue ring portals, the city's reactor in the middle):
    ///  - '~' = the open pit: catwalks of steel grating with orange edge lights and yellow railings run over it,
    ///    the pit far below glows orange (cracks in hot metal), pipes and girders cross it, steam rises;
    ///  - the 4 server rooms: dark steel bulkheads (stripe red while locked, cyan when open) dropping into the pit,
    ///    diamond-plate floors, rows of server racks with blinking LEDs (red emergency light while locked);
    ///  - 'a'-'d' = laser gates: a steel ring portal with red laser bars, the bars switch off and the ring turns blue
    ///    when the room opens (DataCorePower), a "SECTOR 0X // SYSTEM LOCKDOWN" hologram above it;
    ///  - 'R' = the reactor: round platform, a glass sphere with a glowing core and three cage rings, an energy beam
    ///    to the sky once it is started (DataCorePower / DataCoreOutro);
    ///  - around: a ledge with machinery (tanks, transformers, fans, racks) and the tall walls of the reactor hall.
    /// Everything is made in code, like the other levels. Gameplay (grid, Bugs, cores) is not touched.
    /// Also builds the night city for the ending (BuildOutroCity).
    /// </summary>
    public static partial class RealisticCity
    {
        static bool Dc => CityVisuals.CurrentTheme == LevelTheme.DataCore;

        const float DcPitDepth = 5.5f, DcBulkH = 1.3f;

        static Material dcGrate, dcPlate, dcBulk, dcRackTop, dcHazard, dcPit, dcEdge, dcRail, dcSteel, dcSteelLight,
            dcPipe, dcCopper, dcTank, dcScreen, dcWarn, dcHallRack, dcCable;
        static TexSet dcRackTex;

        static void EnsureDataCoreMaterials()
        {
            EnsureMaterials();
            EnsureBioMaterials();
            if (dcGrate != null) return;
            dcGrate = Pbr("DcGrate", MakeDcGrate(401), Color.white);
            dcPlate = Pbr("DcPlate", MakeDcPlate(402), Color.white);
            dcBulk = Pbr("DcBulkhead", MakeDcBulkhead(403), Color.white);
            dcHazard = Pbr("DcHazard", MakeDcHazard(), Color.white);
            dcPit = Pbr("DcToxicPit", MakeBioOoze(404), Color.white);   // 15 Dec Bio-Lab: the leak, no more lava
            dcRackTex = MakeDcRack(405);
            dcHallRack = Pbr("DcHallRack", dcRackTex, Color.white);
            dcRackTop = Plain("DcRackTop", Hex("#17191E"), 0.5f, 0.35f);
            dcEdge = Plain("DcEdgeGlow", Hex("#A6E070"), 0f, 0.5f, Hex("#6ACC3A") * 1.6f);
            dcRail = Plain("DcRail", Hex("#B8952A"), 0.55f, 0.5f);
            dcSteel = Plain("DcSteel", Hex("#2A2E36"), 0.75f, 0.45f);
            dcSteelLight = Plain("DcSteelLight", Hex("#565C66"), 0.7f, 0.5f);
            dcPipe = Plain("DcPipe", Hex("#3C3732"), 0.6f, 0.35f);
            dcCopper = Plain("DcCopper", Hex("#7A4A2A"), 0.8f, 0.45f);
            dcTank = Plain("DcTank", Hex("#4A4F57"), 0.65f, 0.4f);
            dcScreen = Plain("DcScreen", Hex("#0A2A30"), 0f, 0.9f, Hex("#2AD8FF") * 1.4f);
            dcWarn = Plain("DcWarnLight", Hex("#FF3030"), 0f, 0.5f, Hex("#FF2020") * 3f);
            dcCable = Plain("DcCable", Hex("#121316"), 0.1f, 0.3f);
        }

        // ------------------------------------------------------------------ textures

        /// <summary>Steel floor grating: a grid of bars, dark holes that glow faintly orange from the pit below.</summary>
        static TexSet MakeDcGrate(int seed)
        {
            const int T = 128, P = 16, B = 4;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    bool bar = x % P < B || y % P < B;
                    float n = Fbm(u, v, 4, 3, seed) * 0.5f + Hash(x, y, seed) * 0.2f;
                    if (bar) c.Set(x, y, Color.Lerp(Hex("#323832"), Hex("#4A524A"), n), 1f, 0.6f, 0.3f + n * 0.15f);
                    else c.Set(x, y, Color.Lerp(Hex("#060A07"), Hex("#10200E"), Fbm(u, v, 2, 2, seed + 5)), 0f, 0f, 0.1f);
                }
            return c.Build(5f);
        }

        /// <summary>Diamond-plate steel (room floors), worn and grimy.</summary>
        static TexSet MakeDcPlate(int seed)
        {
            const int T = 128, P = 16;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    int cx = x % P - P / 2, cy = y % P - P / 2;
                    bool odd = (x / P + y / P) % 2 == 0;
                    float a = odd ? Mathf.Abs(cx + cy) : Mathf.Abs(cx - cy);
                    float ridge = Mathf.Abs(cx) < 6 && Mathf.Abs(cy) < 6 && a < 2f ? 1f : 0f;
                    float grime = Fbm(u, v, 3, 3, seed);
                    var col = Color.Lerp(Hex("#3A3E46"), Hex("#22252B"), grime * 0.8f);
                    col = Color.Lerp(col, Hex("#5A5E66"), ridge * 0.6f);
                    c.Set(x, y, col, ridge, 0.7f, 0.35f + ridge * 0.25f - grime * 0.15f);
                }
            return c.Build(4f);
        }

        /// <summary>Bulkhead wall: steel panels with seams and rivets, darker grime at the bottom.</summary>
        static TexSet MakeDcBulkhead(int seed)
        {
            const int T = 256, P = 128;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    int px = x % P, py = y % P;
                    bool seam = px < 3 || py < 3;
                    int rx = px % 32 - 16;
                    bool rivet = (py > 6 && py < 14 && Mathf.Abs(rx) < 3) || (px > 6 && px < 14 && Mathf.Abs(py % 32 - 16) < 3);
                    float n = Fbm(u, v, 4, 3, seed);
                    float panel = Hash(x / P, y / P, seed);
                    var col = Color.Lerp(Hex("#23272E"), Hex("#363B44"), panel * 0.6f + n * 0.4f);
                    col = Color.Lerp(col, Hex("#141210"), Mathf.SmoothStep(0.5f, 0.85f, Fbm(u, v, 3, 2, seed + 9)) * 0.5f);
                    if (seam) c.Set(x, y, col * 0.4f, 0f, 0.6f, 0.2f);
                    else if (rivet) c.Set(x, y, col * 1.5f, 1f, 0.8f, 0.6f);
                    else c.Set(x, y, col, 0.6f, 0.7f, 0.35f + n * 0.15f);
                }
            return c.Build(3f);
        }

        static TexSet MakeDcHazard()
        {
            const int T = 64;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    bool yellow = ((x + y) / 16) % 2 == 0;
                    float n = Hash(x, y, 7) * 0.15f;
                    c.Set(x, y, yellow ? Hex("#C89A1E") * (0.85f + n) : Hex("#16161A"), 0.5f, 0.3f, 0.35f);
                }
            return c.Build(1f);
        }

        /// <summary>The bottom of the pit: dark crusted metal with glowing orange-yellow cracks (emission).</summary>
        static TexSet MakeDcPit(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            c.hasEmission = true;
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    float f = Fbm(u, v, 4, 4, seed);
                    float crack = 1f - Mathf.Abs(f - 0.5f) * 14f;          // thin lines where the noise crosses 0.5
                    float pool = Mathf.SmoothStep(0.62f, 0.8f, Fbm(u, v, 2, 3, seed + 3));
                    float heat = Mathf.Clamp01(Mathf.Max(crack, pool));
                    var crust = Color.Lerp(Hex("#120A07"), Hex("#2A160E"), Hash(x, y, seed) * 0.5f + f * 0.5f);
                    c.Set(x, y, Color.Lerp(crust, Hex("#FF7A20"), heat * 0.45f), 1f - heat, 0.3f, 0.3f + heat * 0.4f);
                    c.emi[y * T + x] = Color.Lerp(Color.black, Color.Lerp(Hex("#FF4A0A"), Hex("#FFC040"), heat * heat), heat);
                }
            return c.Build(2f, 0.9f);   // 11 Dec: was 2.2, the whole screen glowed
        }

        /// <summary>Server rack front (1 x 1 unit): 8 units with vent slots, handles and small LEDs (emission).</summary>
        static TexSet MakeDcRack(int seed)
        {
            const int T = 256, U = 32;
            var c = new PixelCanvas(T, T);
            c.hasEmission = true;
            var leds = new[] { Hex("#3DFF9A"), Hex("#3AD8FF"), Hex("#3AD8FF"), Hex("#FFB43A"), Hex("#3DFF9A"), Hex("#FF3A3A") };
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    int unit = y / U, uy = y % U;
                    bool frame = x < 10 || x > T - 11 || uy < 2;
                    float tone = Hash(unit, 0, seed);
                    var col = frame ? Hex("#0E0F12") : Color.Lerp(Hex("#1C1F25"), Hex("#2A2E36"), tone);
                    float h = frame ? 0.2f : 0.7f;
                    if (!frame && uy > 8 && uy < 24 && x > 70 && x < 230 && (x / 6) % 2 == 0) { col *= 0.35f; h = 0.1f; }   // vent slots
                    if (!frame && uy > 10 && uy < 22 && (x > 18 && x < 24)) { col = Hex("#5A5E66"); h = 1f; }                 // handle
                    c.Set(x, y, col, h, 0.6f, 0.45f);
                    c.emi[y * T + x] = Color.black;
                }
            for (int unit = 0; unit < T / U; unit++)
            {
                int n = 2 + (int)(Hash(unit, 3, seed) * 4f);
                for (int i = 0; i < n; i++)
                {
                    var led = leds[(int)(Hash(unit, i, seed + 11) * leds.Length) % leds.Length];
                    int lx = 32 + i * 8, ly = unit * U + 14;
                    for (int dy = 0; dy < 4; dy++)
                        for (int dx = 0; dx < 4; dx++)
                        {
                            int idx = (ly + dy) * T + lx + dx;
                            c.alb[idx] = led; c.emi[idx] = led * 1.6f; c.smooth[idx] = 0.9f;
                        }
                }
                if (Hash(unit, 9, seed) > 0.4f)   // a small status screen on some units
                    for (int sy = unit * U + 8; sy < unit * U + 24; sy++)
                        for (int sx = 200; sx < 236; sx++)
                        {
                            int idx = sy * T + sx;
                            bool line = (sy % 4) == 0 && Hash(sx / 6, sy, seed) > 0.3f;
                            c.alb[idx] = Hex("#0A2028"); c.emi[idx] = line ? Hex("#2AD8FF") * 0.9f : Hex("#0A3A48") * 0.4f;
                        }
            }
            return c.Build(3f, 1.2f);
        }

        // ------------------------------------------------------------------ helpers

        static GameObject DcObject(string name, Transform parent, PB pb, Material m, bool shadows = false)
        {
            if (pb.Empty) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = pb.ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = shadows;
            return go;
        }

        /// <summary>A ring of short beams (a torus made of straight pieces) around 'normal'.</summary>
        static void DcRing(PB pb, Vector3 c, Vector3 normal, float r, float thick, int seg)
        {
            normal.Normalize();
            var u = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var v = Vector3.Cross(normal, u);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = c + (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * r;
                var p1 = c + (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * r;
                pb.Beam(p0, p1 + (p1 - p0).normalized * thick * 0.5f, thick);
            }
        }

        struct DcRoomBox { public int x0, y0, x1, y1; }

        static List<DcRoomBox> DcRoomBoxes(LevelBuilder level)
        {
            var boxes = new List<DcRoomBox>();
            for (int r = 0; r < level.RoomCount; r++)
                boxes.Add(new DcRoomBox { x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue });
            foreach (var pair in level.RoomOf)
            {
                if (level.RoomGates[pair.Value].Contains(pair.Key)) continue;   // the gate sits in the wall line
                var b = boxes[pair.Value];
                b.x0 = Mathf.Min(b.x0, pair.Key.x - 1); b.y0 = Mathf.Min(b.y0, pair.Key.y - 1);
                b.x1 = Mathf.Max(b.x1, pair.Key.x + 1); b.y1 = Mathf.Max(b.y1, pair.Key.y + 1);
                boxes[pair.Value] = b;
            }
            return boxes;
        }

        static int DcRoomAt(List<DcRoomBox> boxes, Vector2Int c, out bool perimeter)
        {
            perimeter = false;
            for (int r = 0; r < boxes.Count; r++)
            {
                var b = boxes[r];
                if (c.x < b.x0 || c.x > b.x1 || c.y < b.y0 || c.y > b.y1) continue;
                perimeter = c.x == b.x0 || c.x == b.x1 || c.y == b.y0 || c.y == b.y1;
                return r;
            }
            return -1;
        }

        static string Sector(int r) => $"SECTOR {r + 1:00}";

        // ------------------------------------------------------------------ v2 (11 Dec): the hall + 4 sector maps

        /// <summary>Look of each sector room: corridor light colour, floor, lights, fog.</summary>
        struct DcTheme
        {
            public Color accent, floor, light, fog, sky, eq, ground;
            public float exposure;
        }

        static readonly DcTheme[] DcThemes =
        {
            // 15 Dec: all four sectors are one BIO-LAB (user: same concept everywhere): grey metal floor, overgrown
            // moss walls, toxic-green guide lines, bio-vats. Only small differences in light from room to room.
            // 1 GREENHOUSE
            new DcTheme { accent = Hex("#8CD860"), floor = Hex("#4C544A"), light = Hex("#F6F4DC"), fog = Hex("#0C160F"),
                          sky = Hex("#94AC8C"), eq = Hex("#58704E"), ground = Hex("#2C4024"), exposure = 0.3f },
            // 2 BIO-VAT LAB
            new DcTheme { accent = Hex("#8CD860"), floor = Hex("#4A5249"), light = Hex("#F4F2DA"), fog = Hex("#0C160F"),
                          sky = Hex("#92AA8A"), eq = Hex("#566E4C"), ground = Hex("#2A3E22"), exposure = 0.28f },
            // 3 FILTER STATION (pools of leaked sludge)
            new DcTheme { accent = Hex("#9AD860"), floor = Hex("#4E5448"), light = Hex("#F6F0D4"), fog = Hex("#0D150E"),
                          sky = Hex("#98AA88"), eq = Hex("#5A6C4A"), ground = Hex("#2E3C20"), exposure = 0.28f },
            // 4 CONTAINMENT (the source of the leak)
            new DcTheme { accent = Hex("#A8D860"), floor = Hex("#484E44"), light = Hex("#F2EED2"), fog = Hex("#0B130C"),
                          sky = Hex("#8CA284"), eq = Hex("#526848"), ground = Hex("#283A1E"), exposure = 0.24f },
        };

        static int dcRoomNow = -1;
        static TexSet dcEpoxyTex;

        /// <summary>Epoxy floor panels (1 x 1 unit) with thin seams: light, so the dark walls stand out from the corridors.</summary>
        static TexSet MakeDcEpoxy(int seed)
        {
            const int T = 128;
            var c = new PixelCanvas(T, T);
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    bool seam = x < 2 || y < 2;
                    float n = Fbm(u, v, 4, 3, seed) * 0.12f + Hash(x, y, seed) * 0.05f;
                    var col = Color.Lerp(Hex("#D4D8DE"), Hex("#AEB3BA"), n * 3f);
                    if (seam) c.Set(x, y, col * 0.8f, 0f, 0.2f, 0.25f);          // 16 Dec: faint seams, matte (less eye-catching)
                    else c.Set(x, y, col, 0.6f, 0.15f, 0.32f - n * 0.5f);
                }
            return c.Build(2f);
        }

        static Texture2D dcSpiral;

        /// <summary>A soft spiral (alpha) for the portal's swirling centre.</summary>
        static Texture2D DcSpiralTexture()
        {
            if (dcSpiral != null) return dcSpiral;
            const int S = 128;
            dcSpiral = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - S / 2f + 0.5f) / (S / 2f), dy = (y - S / 2f + 0.5f) / (S / 2f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dy, dx);
                    float arms = 0.5f + 0.5f * Mathf.Sin(a * 3f + r * 9f);
                    float fall = Mathf.Clamp01(1f - r);
                    float alpha = fall * (0.35f + 0.65f * arms) + Mathf.Clamp01(0.25f - r) * 2f;
                    dcSpiral.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
                }
            dcSpiral.Apply();
            return dcSpiral;
        }

        static void BuildDataCoreWalls(LevelBuilder level, Transform wallsRoot)
        {
            EnsureDataCoreMaterials();
            DataCorePower.Clear();
            dcRoomNow = level.DcRoom;
            var root = new GameObject("DataCore").transform;
            root.SetParent(level.transform, false);
            if (dcRoomNow >= 0) { BuildDcRoomWalls(level, root, dcRoomNow); return; }

            // ---- the reactor hall: machine platforms with racks between the catwalks ('#'), the portals, the reactor
            var pp = new PP();
            pp[dcBulk].tile = 1f;
            pp[dcHallRack].tile = 1f;
            const float PH = 0.22f;
            bool Plat(Vector2Int c) => level.InBounds(c) && !level.IsWalkable(c) && !level.PitCells.Contains(c) && !level.FeatureCells.ContainsKey(c) && !level.IsClosedGate(c);
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!Plat(c)) continue;
                    var p = level.CellToWorld(c);
                    var rng = Rng(c, 631);
                    pp[dcBulk].Box(p + Vector3.up * (PH - DcPitDepth) * 0.5f, new Vector3(1f, PH + DcPitDepth, 1f));
                    pp[dcPlate].Box(p + Vector3.up * (PH + 0.005f), new Vector3(1f, 0.01f, 1f));
                    int inner = 0;
                    foreach (var d in Dirs)
                    {
                        if (Plat(c + d)) { inner++; continue; }
                        var w = new Vector3(d.x, 0, -d.y);
                        var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                        pp[dcEdge].Box(p + w * 0.49f + Vector3.up * (PH - 0.02f), along + Abs(w) * 0.03f + Vector3.up * 0.03f);
                        pp[dcHazard].Box(p + w * 0.501f + Vector3.up * (PH - 0.12f), along + Abs(w) * 0.005f + Vector3.up * 0.14f);
                        if (level.PitCells.Contains(c + d) && rng.NextDouble() < 0.3)
                            BioVine(pp, p + w * 0.52f + along * Range(rng, -0.35f, 0.35f) + Vector3.up * PH, Range(rng, 0.8f, 3f), rng);
                    }
                    if (inner == 4 && rng.NextDouble() < 0.45)
                        BioVat(pp, p + Vector3.up * PH, 0.36f, 0.95f, rng);
                    else if (inner == 4 || (inner == 3 && rng.NextDouble() < 0.6))
                    {
                        float h = Range(rng, 1.0f, 1.25f);
                        pp[dcHallRack].Box(p + Vector3.up * (PH + h * 0.5f), new Vector3(0.88f, h, 0.88f));
                        pp[dcRackTop].Box(p + Vector3.up * (PH + h + 0.012f), new Vector3(0.9f, 0.025f, 0.9f));
                        if (rng.NextDouble() < 0.3) pp[dcWarn].Box(p + new Vector3(0.3f, PH + h + 0.05f, 0.3f), Vector3.one * 0.06f);
                    }
                    else if (rng.NextDouble() < 0.35)
                    {
                        pp[dcTank].Box(p + Vector3.up * (PH + 0.2f), new Vector3(0.6f, 0.4f, 0.5f));   // crates and boxes
                        pp[dcEdge].Box(p + Vector3.up * (PH + 0.41f), new Vector3(0.4f, 0.02f, 0.06f));
                    }
                    else if (rng.NextDouble() < 0.5) BioWeed(pp, p + new Vector3(Range(rng, -0.3f, 0.3f), PH, Range(rng, -0.3f, 0.3f)), rng, 1.3f);
                }
            pp.Finish(root, "HallPlatforms", true);

            for (int r = 0; r < level.RoomGates.Count; r++)
                if (level.RoomGates[r].Count > 0) BuildDcPortal(level, root, r, level.RoomGates[r][0], level.DcRoomName(r));
            BuildDcReactor(level, root);
        }

        // ---- one sector room
        static void BuildDcRoomWalls(LevelBuilder level, Transform root, int room)
        {
            var th = DcThemes[Mathf.Clamp(room, 0, DcThemes.Length - 1)];
            var pp = new PP();
            pp[dcBulk].tile = 1f;
            var accent = Plain("DcAccent" + room, th.accent, 0f, 0.5f, th.accent * 2.6f);
            var rack = Pbr("DcRackLit", dcRackTex, Color.white);
            rack.SetColor("_EmissionColor", Color.white * 2.4f);
            var tank = Plain("DcTankSteel", Hex("#7E8C98"), 0.7f, 0.55f);
            var frost = Plain("DcFrost", Hex("#B8D4E4"), 0f, 0.4f);
            var lava = Pbr("BioPoolRoom", MakeBioOoze(408), Color.white);   // pools of leaked sludge (was lava)
            lava.SetColor("_EmissionColor", Color.white * 1.3f);
            pp[lava].tile = 4f;   // big cracks, readable from the game camera
            var trafo = Plain("DcTrafo", Hex("#4A5248"), 0.5f, 0.4f);
            var insul = Plain("DcInsulator", Hex("#6A4A36"), 0f, 0.7f);
            var crystal = Plain("DcCrystal", Hex("#6A44B4"), 0.2f, 0.95f, th.accent * 0.45f);
            var vaultBase = Plain("DcVaultBase", Hex("#1C1A24"), 0.6f, 0.8f);
            int W = level.Width, H = level.Height;
            bool Wall(Vector2Int c) => !level.InBounds(c) || !level.IsWalkable(c);
            bool Border(Vector2Int c) => c.x == 0 || c.y == 0 || c.x == W - 1 || c.y == H - 1;
            bool Interior(Vector2Int c)
            {
                if (Border(c)) return false;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var q = c + new Vector2Int(dx, dy);
                        if (!Wall(q) || level.PitCells.Contains(q)) return false;
                    }
                return true;
            }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!Wall(c) || c == level.GeneratorCell) continue;
                    var p = level.CellToWorld(c);
                    var rng = Rng(c, 641 + room);
                    if (level.PitCells.Contains(c))
                    {
                        // lava pit (Power Grid): sunk, glowing, with a low railing where it meets a corridor
                        pp[lava].Quad(p + new Vector3(-0.5f, -0.9f, -0.5f), p + new Vector3(0.5f, -0.9f, -0.5f), p + new Vector3(0.5f, -0.9f, 0.5f), p + new Vector3(-0.5f, -0.9f, 0.5f), Vector3.up);
                        foreach (var d in Dirs)
                        {
                            if (level.PitCells.Contains(c + d)) continue;
                            var w = new Vector3(d.x, 0, -d.y);
                            var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                            pp[dcBulk].Box(p + w * 0.49f + Vector3.up * -0.45f, along + Abs(w) * 0.02f + Vector3.up * 0.9f);
                            if (!Wall(c + d))
                            {
                                pp[dcRail].Box(p + w * 0.46f + Vector3.up * 0.3f, along + Abs(w) * 0.03f + Vector3.up * 0.03f);
                                pp[dcRail].Box(p + w * 0.46f + Vector3.up * 0.15f, new Vector3(0.03f, 0.3f, 0.03f));
                                pp[accent].Box(p + w * 0.5f + Vector3.up * 0.01f, along + Abs(w) * 0.04f + Vector3.up * 0.02f);
                            }
                        }
                        continue;
                    }
                    if (Border(c))
                    {
                        BioWallCell(pp, level, c, rng, y == H - 1 ? 0.45f : 1.15f);    // the camera-side wall stays low
                        continue;
                    }
                    // 15 Dec BIO-LAB: every sector = overgrown moss walls; the middle of a block holds a bio-vat,
                    // a big plant or rusty tanks (the mix changes per sector, the look stays the same)
                    {
                        bool centre = Interior(c);
                        double roll = rng.NextDouble();
                        if (centre)
                        {
                            float vatP = room == 0 ? 0.35f : room == 1 ? 0.85f : room == 2 ? 0.3f : 0.65f;
                            float tankP = room == 2 ? 0.45f : 0.1f;
                            if (roll < vatP)
                            {
                                pp[dcSteel].Box(p + Vector3.up * 0.06f, new Vector3(1f, 0.12f, 1f));
                                BioVat(pp, p + Vector3.up * 0.12f, 0.38f, Range(rng, 0.95f, 1.2f), rng, room == 3 && rng.NextDouble() < 0.35);
                                continue;
                            }
                            if (roll < vatP + tankP)
                            {
                                pp[dcSteel].Box(p + Vector3.up * 0.06f, new Vector3(1f, 0.12f, 1f));
                                BioTanks(pp, p + Vector3.up * 0.12f, rng);
                                continue;
                            }
                            BioWallCell(pp, level, c, rng, 0.85f);
                            for (int i = 0; i < 4; i++)   // a big bushy plant growing out of the planter
                                pp[i % 2 == 0 ? bioLeaf : bioLeafLight].Sphere(p + new Vector3(Range(rng, -0.25f, 0.25f), 0.95f + i * 0.12f, Range(rng, -0.25f, 0.25f)), Range(rng, 0.22f, 0.34f), 0, false, 0.7f);
                            continue;
                        }
                        BioWallCell(pp, level, c, rng, 0.85f);
                        continue;
                    }
#pragma warning disable CS0162
                    switch (room)
                    {
                        case 0:   // server racks with bright LED fronts, a glowing line along the top on the aisle side
                        {
                            float h = Range(rng, 1.05f, 1.2f);
                            pp[rack].Box(p + Vector3.up * h * 0.5f, new Vector3(0.94f, h, 0.94f));
                            pp[dcRackTop].Box(p + Vector3.up * (h + 0.012f), new Vector3(0.96f, 0.025f, 0.96f));
                            foreach (var d in Dirs)
                                if (!Wall(c + d))
                                {
                                    var w = new Vector3(d.x, 0, -d.y);
                                    var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                                    pp[accent].Box(p + w * 0.47f + Vector3.up * (h + 0.03f), along * 0.94f + Abs(w) * 0.04f + Vector3.up * 0.02f);
                                }
                            if (rng.NextDouble() < 0.25) { var f = p + Vector3.up * (h + 0.025f); pp[dcSteel].Cyl(f, 0.18f, 0.04f, 12); }
                            break;
                        }
                        case 1:   // cooling plant: big white tanks in the middle of each block, chillers and pipes around
                        {
                            bool centre = Interior(c) && (x - 1) % 4 == 2 && (y - 1) % 4 == 2;   // the middle of a 3x3 block
                            if (centre)
                            {
                                pp[tank].Cyl(p, 1.15f, 1.2f, 32);
                                pp[tank].Sphere(p + Vector3.up * 1.2f, 1.15f, 2, true, 0.3f);
                                pp[accent].Cyl(p + Vector3.up * 0.85f, 1.16f, 0.05f, 32, false);
                                pp[frost].Cyl(p + Vector3.up * 0.02f, 1.17f, 0.2f, 32, false);
                                pp[dcSteelLight].Cyl(p + Vector3.up * 1.5f, 0.22f, 0.22f, 12);
                                break;
                            }
                            bool nextToTank = false;
                            for (int dy = -1; dy <= 1 && !nextToTank; dy++)
                                for (int dx = -1; dx <= 1; dx++)
                                {
                                    var q = c + new Vector2Int(dx, dy);
                                    if (Interior(q) && (q.x - 1) % 4 == 2 && (q.y - 1) % 4 == 2) { nextToTank = true; break; }
                                }
                            if (nextToTank)
                            {
                                pp[dcSteel].Box(p + Vector3.up * 0.12f, new Vector3(1f, 0.24f, 1f));      // the tank's plinth
                                if (rng.NextDouble() < 0.4) pp[dcPipe].Cyl(p + new Vector3(Range(rng, -0.3f, 0.3f), 0.24f, Range(rng, -0.3f, 0.3f)), 0.08f, 0.5f, 8);
                            }
                            else
                            {
                                pp[tank].Box(p + Vector3.up * 0.45f, new Vector3(0.88f, 0.9f, 0.88f));    // chiller unit
                                pp[dcSteel].Cyl(p + Vector3.up * 0.9f, 0.3f, 0.04f, 16);
                                pp[dcCable].Cyl(p + Vector3.up * 0.94f, 0.25f, 0.01f, 16);
                                pp[accent].Box(p + Vector3.up * 0.7f + new Vector3(0, 0, -0.445f), new Vector3(0.6f, 0.05f, 0.01f));
                            }
                            break;
                        }
                        case 2:   // power grid: transformers with cooling fins and insulators
                        {
                            pp[trafo].Box(p + Vector3.up * 0.42f, new Vector3(0.8f, 0.84f, 0.8f));
                            pp[dcHazard].Box(p + Vector3.up * 0.06f, new Vector3(0.9f, 0.12f, 0.9f));
                            for (int i = -1; i <= 1; i++)
                            {
                                pp[trafo].Box(p + new Vector3(i * 0.22f, 0.42f, 0.44f), new Vector3(0.05f, 0.7f, 0.1f));
                                pp[trafo].Box(p + new Vector3(i * 0.22f, 0.42f, -0.44f), new Vector3(0.05f, 0.7f, 0.1f));
                                pp[insul].Cyl(p + new Vector3(i * 0.22f, 0.84f, 0.15f), 0.035f, 0.22f, 8);
                                pp[dcCopper].Cyl(p + new Vector3(i * 0.22f, 1.06f, 0.15f), 0.02f, 0.1f, 6);
                            }
                            if (rng.NextDouble() < 0.2) pp[dcWarn].Box(p + new Vector3(0.3f, 0.88f, 0.3f), Vector3.one * 0.07f);
                            break;
                        }
                        default:  // core vault: glowing crystal pillars on black bases
                        {
                            pp[vaultBase].Box(p + Vector3.up * 0.15f, new Vector3(0.9f, 0.3f, 0.9f));
                            foreach (var d in Dirs)   // thin glowing edge on the corridor sides only
                                if (!Wall(c + d))
                                {
                                    var w = new Vector3(d.x, 0, -d.y);
                                    var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                                    pp[accent].Box(p + w * 0.44f + Vector3.up * 0.31f, along * 0.9f + Abs(w) * 0.04f + Vector3.up * 0.02f);
                                }
                            float h = Range(rng, 0.7f, 1.1f);
                            pp[crystal].Cyl(p + Vector3.up * 0.3f, 0.3f, h, 6);
                            pp[crystal].Cone(p + Vector3.up * (0.3f + h), 0.3f, 0.25f, 6);
                            break;
                        }
                    }
                }
#pragma warning restore CS0162
            pp.Finish(root, "RoomWalls", true);

            // the portal back to the hall, on 'G'
            BuildDcPortal(level, root, -1, level.GeneratorCell, level.DcRoomName(room), room);

            // ceiling lights over the corridors, every ~5 cells
            int n = 0;
            for (int gy = 2; gy < H; gy += 5)
                for (int gx = 2; gx < W; gx += 5)
                {
                    Vector2Int best = new Vector2Int(-1, -1);
                    for (int dy = -2; dy <= 2 && best.x < 0; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            var q = new Vector2Int(gx + dx, gy + dy);
                            if (level.InBounds(q) && level.IsWalkable(q)) { best = q; break; }
                        }
                    if (best.x < 0 || n >= 60) continue;
                    AddLight(level.CellToWorld(best) + Vector3.up * 2.6f, th.light, 7.5f, 2.4f, true);
                    n++;
                }
        }

        /// <summary>
        /// A ring portal (like the blue rings of the reference image) on 'cell', facing along its corridor. Red with laser
        /// bars while locked, a blue swirl when open, green when the sector is done (DataCorePower sets the state).
        /// room = 0-3 in the hall, -1 = the way back in a sector room (roomForLabel = that room).
        /// </summary>
        static void BuildDcPortal(LevelBuilder level, Transform parent, int room, Vector2Int cell, string name, int roomForLabel = -1)
        {
            var p = level.CellToWorld(cell);
            Vector2Int axis = Vector2Int.right;
            foreach (var d in Dirs) if (level.IsWalkable(cell + d)) { axis = new Vector2Int(Mathf.Abs(d.x), Mathf.Abs(d.y)); break; }
            var n = new Vector3(axis.x, 0, axis.y);
            var side = new Vector3(n.z, 0, n.x);
            var root = new GameObject(room >= 0 ? "Portal_" + (room + 1) : "Portal_Back").transform;
            root.SetParent(parent, false);
            root.position = p;
            const float R = 0.62f, CY = 0.78f;
            var frame = new PB();
            DcRing(frame, Vector3.up * CY, n, R + 0.08f, 0.14f, 32);
            frame.Box(side * 0.62f + Vector3.up * 0.35f, Abs(side) * 0.16f + Abs(n) * 0.36f + Vector3.up * 0.7f);
            frame.Box(-side * 0.62f + Vector3.up * 0.35f, Abs(side) * 0.16f + Abs(n) * 0.36f + Vector3.up * 0.7f);
            frame.Box(Vector3.up * 0.03f, Abs(side) * 1.4f + Abs(n) * 1.0f + Vector3.up * 0.06f);
            DcObject("PortalFrame", root, frame, dcSteelLight, true);
            var ringPb = new PB();
            DcRing(ringPb, Vector3.up * CY + n * 0.05f, n, R, 0.06f, 32);
            DcRing(ringPb, Vector3.up * CY - n * 0.05f, n, R, 0.06f, 32);
            var ringMat = Visuals.Glow(Hex("#FF2A3A"), 2.6f, 0f, null, true);
            DcObject("PortalRing", root, ringPb, ringMat);

            var lasers = new GameObject("Lasers").transform;
            lasers.SetParent(root, false);
            var bars = new PB();
            for (int i = 0; i < 6; i++)
            {
                float yy = CY - R + 0.12f + i * (2f * R - 0.24f) / 5f;
                float half = Mathf.Sqrt(Mathf.Max(0.01f, R * R - (yy - CY) * (yy - CY))) - 0.02f;
                bars.Box(Vector3.up * yy, Abs(side) * half * 2f + Abs(n) * 0.025f + Vector3.up * 0.025f);
            }
            DcObject("Bars", lasers, bars, Visuals.Glow(Hex("#FF2030"), 3.2f, 0f, null, true));

            // the swirl (visible while open)
            var swirl = new GameObject("Swirl");
            swirl.transform.SetParent(root, false);
            swirl.transform.localPosition = Vector3.up * CY;
            swirl.transform.rotation = Quaternion.LookRotation(n, Vector3.up);
            var sq = new PB();
            sq.Quad(new Vector3(-R, -R, 0), new Vector3(R, -R, 0), new Vector3(R, R, 0), new Vector3(-R, R, 0), Vector3.forward);
            var swirlMat = Visuals.Glow(Hex("#5FC8FF"), 1.6f, 0f, DcSpiralTexture(), true);
            var sgo = DcObject("SwirlQuad", swirl.transform, sq, swirlMat);
            if (sgo != null)
            {
                // PB uses world-projected UVs; the swirl needs 0..1 across the quad
                var mesh = sgo.GetComponent<MeshFilter>().sharedMesh;
                var vs = mesh.vertices; var uv = new Vector2[vs.Length];
                for (int i = 0; i < vs.Length; i++) uv[i] = new Vector2(vs[i].x / (2f * R) + 0.5f, vs[i].y / (2f * R) + 0.5f);
                mesh.uv = uv;
            }
            swirl.SetActive(false);

            var light = new GameObject("PortalLight").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = Vector3.up * CY;
            light.type = LightType.Point; light.range = 4f; light.intensity = 2.2f; light.color = Hex("#FF2A3A"); light.shadows = LightShadows.None;

            int labelRoom = room >= 0 ? room : roomForLabel;
            var rot = Quaternion.Euler(62f, 0f, 0f);
            var toInside = room >= 0 ? -n * Mathf.Sign(p.x - level.Width * 0.5f) * 1.2f : Vector3.back * 1.25f;
            float ly = room >= 0 ? 1.95f : 0.35f;
            ParkLabel(root, Sector(labelRoom) + "  //  " + name, p + toInside + Vector3.up * (ly + 0.3f) + Vector3.forward * 0.15f, rot, Hex("#FF4050"), 0.03f);
            ParkLabel(root, "SYSTEM LOCKDOWN", p + toInside + Vector3.up * ly, rot, Hex("#FF4050"), 0.026f);
            var labels = root.GetComponentsInChildren<TextMesh>();
            DataCorePower.AddPortal(room, cell, p + Vector3.up * 0.55f, lasers.gameObject, swirl, ringMat, swirlMat, light,
                labels.Length > 0 ? labels[0] : null, labels.Length > 1 ? labels[1] : null);
        }

        static void BuildDcReactor(LevelBuilder level, Transform parent)
        {
            var cells = new List<Vector2Int>();
            foreach (var pair in level.FeatureCells) if (pair.Value == 'R') cells.Add(pair.Key);
            if (cells.Count == 0) return;
            var center = Vector3.zero;
            foreach (var c in cells) center += level.CellToWorld(c);
            center /= cells.Count;
            float R = Mathf.Sqrt(cells.Count) * level.cellSize * 0.5f - 0.05f;   // 2.45 for 5x5

            var root = new GameObject("Reactor").transform;
            root.SetParent(parent, false);
            root.position = center;

            var st = new PP();
            st[dcSteel].Cyl(Vector3.up * -DcPitDepth, R * 0.75f, DcPitDepth, 24);                 // shaft into the pit
            st[dcSteel].Cyl(Vector3.zero, R, 0.22f, 40);                                          // platform
            st[dcPlate].Cyl(Vector3.up * 0.22f, R * 0.8f, 0.16f, 40);
            st[dcSteelLight].Cyl(Vector3.up * 0.38f, 1.05f, 0.5f, 24);                           // pedestal
            st[dcHazard].Cyl(Vector3.up * 0.2f, R + 0.01f, 0.03f, 40, false);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                st[dcSteelLight].Beam(d * 0.95f + Vector3.up * 0.85f, d * 1.38f + Vector3.up * 2.1f, 0.08f);    // claws holding the sphere
                st[dcPipe].Cyl(d * 1.7f + Vector3.up * -DcPitDepth, 0.16f, DcPitDepth + 0.22f, 10);              // coolant pipes from below
                st[dcCopper].Cyl(d * 1.7f + Vector3.up * 0.22f, 0.13f, 0.18f, 10);
            }
            var vr = new System.Random(633);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f + Range(vr, -0.1f, 0.1f);
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                if (i % 2 == 0) BioVine(st, d * (R - 0.02f) + Vector3.up * 0.2f, Range(vr, 1f, 3.5f), vr);
                else BioWeed(st, d * (R - 0.25f) + Vector3.up * 0.38f, vr, 1.1f);
            }
            for (int i = 0; i < 3; i++)   // big leaking coolant pipes from the reactor down into the pit (reference image)
            {
                float a = 0.6f + i * 2.1f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                st[dcPipe].Beam(d * (R * 0.6f) + Vector3.up * -0.3f, d * (R + 2.2f) + Vector3.up * (-DcPitDepth + 0.3f), 0.32f);
                st[bioLiquid].Beam(d * (R * 0.6f + 0.6f) + Vector3.up * -0.95f, d * (R * 0.6f + 0.62f) + Vector3.up * (-DcPitDepth + 0.1f), 0.05f);
            }
            st[dcSteel].Cyl(Vector3.up * 3.5f, 0.75f, 0.35f, 24);                                 // top cap
            st[dcSteelLight].Cyl(Vector3.up * 3.85f, 0.38f, 1.0f, 16);                            // conduit stub (short: the camera passes above)
            st.Finish(root, "ReactorBody", true);

            var strip = new PB();
            strip.Cyl(Vector3.up * 0.23f, R * 0.81f, 0.03f, 48, false);
            strip.Cyl(Vector3.up * 0.86f, 1.06f, 0.03f, 32, false);
            var stripMat = Plain("DcReactorStrip", Hex("#8CFF4A"), 0f, 0.5f, Hex("#5AFF2A") * 2.2f);
            DcObject("ReactorStrip", root, strip, stripMat);

            // glass sphere with the glowing core
            var glassMat = Visuals.Glass(Hex("#9FD8FF"), 0.16f, Hex("#103040"));
            var glass = Visuals.Shape(PrimitiveType.Sphere, "Glass", root, Vector3.up * 2.2f, Vector3.one * 2.6f, glassMat);
            glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var coreMat = Visuals.Glow(Hex("#7DFF3A"), 1.6f, 0f);
            var core = Visuals.Shape(PrimitiveType.Sphere, "Core", root, Vector3.up * 2.2f, Vector3.one * 1.0f, coreMat);
            var haloMat = Visuals.Glow(Hex("#7DFF3A"), 1.2f, 2f);
            Visuals.Shape(PrimitiveType.Sphere, "Halo", core.transform, Vector3.zero, Vector3.one * 2.1f, haloMat);
            foreach (var rr in core.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;

            // three cage rings that turn (fast once the reactor is started)
            var rings = new Transform[3];
            var ringGlow = Visuals.Glow(Hex("#7DFF3A"), 2f, 0f, null, true);
            for (int i = 0; i < 3; i++)
            {
                var t = new GameObject("CageRing" + i).transform;
                t.SetParent(root, false);
                t.localPosition = Vector3.up * 2.2f;
                t.localRotation = Quaternion.Euler(i == 0 ? 90f : 60f, i * 60f, i == 2 ? 70f : 0f);
                var pb = new PB();
                DcRing(pb, Vector3.zero, Vector3.up, 1.48f + i * 0.09f, 0.06f, 40);
                DcObject("Ring", t, pb, dcSteelLight, true);
                var gl = new PB();
                DcRing(gl, Vector3.zero, Vector3.up, 1.48f + i * 0.09f, 0.025f, 40);
                var go = DcObject("Glow", t, gl, ringGlow);
                if (go != null) go.transform.localPosition = Vector3.up * 0.04f;
                rings[i] = t;
            }

            // energy beam to the sky (off until the reactor starts)
            var beamMat = Visuals.Glow(Hex("#7FE8FF"), 0f, 0f, Visuals.GradientTexture(false), true);
            var beam = Visuals.Shape(PrimitiveType.Cylinder, "Beam", root, Vector3.up * 24f, new Vector3(0.6f, 20f, 0.6f), beamMat);
            beam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var light = new GameObject("ReactorLight").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = Vector3.up * 2.4f;
            light.type = LightType.Point; light.range = 7f; light.intensity = 1.6f; light.color = Hex("#7DFF3A"); light.shadows = LightShadows.None;

            DataCorePower.SetReactor(center, coreMat, haloMat, ringGlow, stripMat, beamMat, beam.transform, rings, light);
        }

        // ------------------------------------------------------------------ catwalks, room floors, the pit

        static void BuildDataCoreFloor(LevelBuilder level, Transform city, int band)
        {
            EnsureDataCoreMaterials();
            if (dcRoomNow >= 0) { BuildDcRoomFloor(level, city, band, dcRoomNow); return; }
            float cs = level.cellSize;
            var pp = new PP();
            pp[dcGrate].tile = 1f;
            pp[dcPlate].tile = 1.2f;
            pp[dcPit].tile = 5f;

            // pit bottom
            float pad = band + 14;
            var g0 = PW(level, -pad, level.Height - 1 + pad, -DcPitDepth) - new Vector3(0.5f, 0, 0.5f) * cs;
            var g1 = PW(level, level.Width - 1 + pad, -pad, -DcPitDepth) + new Vector3(0.5f, 0, 0.5f) * cs;
            pp[dcPit].Quad(g0, new Vector3(g1.x, g0.y, g0.z), g1, new Vector3(g0.x, g0.y, g1.z), Vector3.up);

            // catwalks over the pit: every walkable cell outside the rooms
            const float CW = 0.8f, DT = 0.08f;
            bool Deck(Vector2Int c) => level.InBounds(c) && (level.IsWalkable(c) || level.IsClosedGate(c)) && (!level.RoomOf.ContainsKey(c) || level.IsClosedGate(c) || level.RoomGates.Exists(g => g.Contains(c)));
            bool Hub(Vector2Int c) => level.InBounds(c) && level.IsWalkable(c) && !level.RoomOf.ContainsKey(c);
            var hubLights = new List<Vector2Int>();
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!Hub(c)) continue;
                    var p = level.CellToWorld(c);
                    var rng = Rng(c, 611);
                    pp[dcGrate].Box(p - Vector3.up * DT * 0.5f, new Vector3(CW, DT, CW));
                    pp[dcSteel].Box(p - Vector3.up * (DT + 0.08f), new Vector3(CW * 0.9f, 0.16f, CW * 0.9f));   // girder under the deck
                    foreach (var d in Dirs)
                    {
                        var nb = c + d;
                        var w = new Vector3(d.x, 0, -d.y);
                        var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                        if (Deck(nb))
                        {
                            // bridge piece to the neighbour
                            pp[dcGrate].Box(p + w * (CW * 0.5f + (cs - CW) * 0.25f) - Vector3.up * DT * 0.5f, along * CW + Abs(w) * ((cs - CW) * 0.5f + 0.002f) + Vector3.up * DT);
                            pp[dcSteel].Box(p + w * (CW * 0.5f + (cs - CW) * 0.25f) - Vector3.up * (DT + 0.08f), along * CW * 0.9f + Abs(w) * ((cs - CW) * 0.5f + 0.002f) + Vector3.up * 0.16f);
                            continue;
                        }
                        if (level.RoomOf.ContainsKey(nb) || (level.InBounds(nb) && !level.PitCells.Contains(nb) && !level.FeatureCells.ContainsKey(nb))) continue;
                        // open side over the pit: orange edge light, yellow railing
                        var edgeP = p + w * (CW * 0.5f);
                        pp[dcEdge].Box(edgeP - Vector3.up * 0.03f + w * 0.012f, along * CW + Abs(w) * 0.025f + Vector3.up * 0.03f);
                        var railP = p + w * (CW * 0.5f - 0.03f);
                        pp[dcRail].Box(railP + Vector3.up * 0.34f, along * (CW + 0.02f) + Abs(w) * 0.03f + Vector3.up * 0.03f);
                        pp[dcRail].Box(railP + Vector3.up * 0.18f, along * (CW + 0.02f) + Abs(w) * 0.02f + Vector3.up * 0.02f);
                        foreach (float s in new[] { -0.5f, 0.5f })
                            pp[dcRail].Box(railP + along * (CW * s) + Vector3.up * 0.17f, new Vector3(0.03f, 0.34f, 0.03f));
                        if (rng.NextDouble() < 0.28) BioVine(pp, edgeP + w * 0.03f + along * Range(rng, -0.3f, 0.3f) - Vector3.up * 0.05f, Range(rng, 0.6f, 2.6f), rng);
                        if (rng.NextDouble() < 0.16) BioWeed(pp, railP - w * 0.06f + along * Range(rng, -0.3f, 0.3f), rng, 0.8f);
                    }
                    // support pylons down into the pit, with diagonal braces under the deck (reference image)
                    if (x % 3 == 0 && y % 3 == 0)
                    {
                        pp[dcSteel].Box(p - Vector3.up * (DcPitDepth * 0.5f + 0.1f), new Vector3(0.16f, DcPitDepth, 0.16f));
                        foreach (var d in Dirs)
                        {
                            if (!Deck(c + d)) continue;
                            var w = new Vector3(d.x, 0, -d.y);
                            pp[dcSteel].Beam(p - Vector3.up * 1.1f, p + w * 0.48f - Vector3.up * (DT + 0.16f), 0.06f);
                        }
                        pp[dcHazard].Box(p - Vector3.up * (DcPitDepth - 0.4f), new Vector3(0.18f, 0.5f, 0.18f));
                    }
                    BioFloorDecor(pp, p, c, q => !Deck(q), CW * 0.5f, rng, 0.22f, 0.12f);
                    // a lamp at some crossings
                    int open = 0; foreach (var d in Dirs) if (Deck(c + d)) open++;
                    if (open >= 3 || rng.NextDouble() < 0.08) hubLights.Add(c);
                }

            // gate cells and the stubs inside the rooms get a plate floor already (room boxes); gate threshold built with the gate

            // pipes and girders crossing the pit, below the catwalks
            var prng = new System.Random(612);
            for (int i = 0; i < 16; i++)
            {
                bool alongX = i % 2 == 0;
                float yy = Range(prng, -3.6f, -1.2f);
                float r = Range(prng, 0.08f, 0.22f);
                var mat = prng.NextDouble() < 0.3 ? dcCopper : dcPipe;
                if (alongX)
                {
                    float gy = Range(prng, 13f, 27f);
                    var a = PW(level, -band - 4, gy, yy); var b = PW(level, level.Width + band + 4, gy, yy);
                    pp[mat].Cyl(a, r, b.x - a.x, 10, false, Quaternion.Euler(0, 0, -90f));
                }
                else
                {
                    float gx = Range(prng, 15f, 29f);
                    var a = PW(level, gx, level.Height + band + 4, yy); var b = PW(level, gx, -band - 4, yy);
                    pp[mat].Cyl(a, r, b.z - a.z, 10, false, Quaternion.Euler(90f, 0, 0));
                }
            }
            // leak puddles on the bottom of the pit (round, irregular: a few overlapping discs each)
            for (int i = 0; i < 34; i++)
            {
                var q = PW(level, Range(prng, -2f, level.Width + 1f), Range(prng, -2f, level.Height + 1f), -DcPitDepth + 0.01f);
                int n = 2 + prng.Next(3);
                for (int k = 0; k < n; k++)
                    pp[bioPuddle].Cyl(q + new Vector3(Range(prng, -0.5f, 0.5f), k * 0.002f, Range(prng, -0.5f, 0.5f)), Range(prng, 0.25f, 0.8f), 0.005f, 18);
            }
            // machinery blocks in the pit
            for (int i = 0; i < 14; i++)
            {
                var p = PW(level, Range(prng, 2f, level.Width - 3f), Range(prng, 13f, 27f), -DcPitDepth);
                if (prng.NextDouble() < 0.5) p = PW(level, Range(prng, 16f, 28f), Range(prng, 2f, level.Height - 3f), -DcPitDepth);
                var s = new Vector3(Range(prng, 0.8f, 2f), Range(prng, 0.8f, 2.6f), Range(prng, 0.8f, 2f));
                pp[dcTank].Box(p + Vector3.up * s.y * 0.5f, s);
                pp[dcEdge].Box(p + Vector3.up * (s.y + 0.02f), new Vector3(s.x * 0.8f, 0.03f, 0.06f));
            }
            // thick power cables hanging between the catwalks (sagging, like the reference image)
            var hubCells = new List<Vector2Int>();
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                    if (Hub(new Vector2Int(x, y))) hubCells.Add(new Vector2Int(x, y));
            var crng = new System.Random(613);
            for (int i = 0, made = 0; i < 300 && made < 26 && hubCells.Count > 1; i++)
            {
                var a = hubCells[crng.Next(hubCells.Count)];
                var b = hubCells[crng.Next(hubCells.Count)];
                float dist = Vector2Int.Distance(a, b);
                if (dist < 3f || dist > 8f) continue;
                var pa = level.CellToWorld(a) - Vector3.up * 0.3f;
                var pb = level.CellToWorld(b) - Vector3.up * 0.3f;
                float sag = dist * Range(crng, 0.15f, 0.3f);
                var prev = pa;
                for (int k = 1; k <= 10; k++)
                {
                    float t = k / 10f;
                    var q = Vector3.Lerp(pa, pb, t) - Vector3.up * sag * 4f * t * (1f - t);
                    pp[dcCable].Beam(prev, q, 0.05f);
                    prev = q;
                }
                made++;
            }
            pp.Finish(city, "DataCoreFloor", false);

            // light: toxic glow from the leak in the pit, a few work lamps over the catwalks
            for (int i = 0; i < 15; i++)
            {
                var p = i < 5 ? PW(level, 4f + i * 9f, 20f, -2.6f) : i < 9 ? PW(level, 22f, 3f + (i - 5) * 11f, -2.6f) : PW(level, 6f + (i - 9) * 6f, 6f + (i % 2) * 18f, -2.6f);
                AddLight(p, Hex("#8ACC5A"), 10f, 2.2f, true);
            }
            int lamps = 0;
            foreach (var c in hubLights)
            {
                if (lamps >= 18) break;
                AddLight(level.CellToWorld(c) + Vector3.up * 2.2f, Hex("#FFD9A0"), 5f, 2.2f, true);   // warm work lamps against the green
                lamps++;
            }
            // DcSteam(level, city);   // 16 Dec: the particles showed as green triangles - off
        }

        /// <summary>Steam rising out of the pit in a few places (cheap particle systems).</summary>
        static void DcSteam(LevelBuilder level, Transform parent)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            mat.SetTexture("_BaseMap", Visuals.GradientTexture(true));
            mat.mainTexture = Visuals.GradientTexture(true);
            mat.SetFloat("_Surface", 1f);
            mat.SetColor("_BaseColor", new Color(0.6f, 1f, 0.55f, 0.14f));
            Visuals.MakeTransparent(mat);
            var spots = new[] { new Vector2(6f, 18f), new Vector2(38f, 22f), new Vector2(20f, 5f), new Vector2(25f, 35f), new Vector2(12f, 26f), new Vector2(33f, 14f) };
            foreach (var s in spots)
            {
                var go = new GameObject("Steam");
                go.transform.SetParent(parent, false);
                go.transform.position = PW(level, s.x, s.y, -2.5f);
                go.transform.rotation = Quaternion.Euler(-90f, 0, 0);
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = 3.2f; main.startSpeed = 1.1f; main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                main.maxParticles = 40; main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = new Color(0.6f, 1f, 0.5f, 0.16f);
                var em = ps.emission; em.rateOverTime = 9f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.3f;
                var col = ps.colorOverLifetime; col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                             new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
                col.color = grad;
                var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2f));
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------------ the reactor hall around the level

        static void BuildDataCoreBand(LevelBuilder level, Transform city, int band)
        {
            EnsureDataCoreMaterials();
            if (dcRoomNow >= 0) { BuildDcRoomBand(level, city, band, dcRoomNow); return; }
            var pp = new PP();
            pp[dcPlate].tile = 1.2f;
            pp[dcBulk].tile = 1.5f;
            pp[dcHallRack].tile = 1f;
            var rng = new System.Random(621);
            const int L0 = 3, L1 = 9, WALL = 10;   // ledge from 3 to 9 cells outside the grid, hall wall after it
            for (int y = -WALL - 1; y < level.Height + WALL + 1; y++)
                for (int x = -WALL - 1; x < level.Width + WALL + 1; x++)
                {
                    int dist = Mathf.Max(Mathf.Max(-x, x - level.Width + 1), Mathf.Max(-y, y - level.Height + 1));
                    if (dist < L0) continue;
                    var c = new Vector2Int(x, y);
                    var p = level.CellToWorld(c);
                    if (dist >= WALL)
                    {
                        float h = 9f + Hash(x / 4, y / 4, 5) * 3f;
                        pp[dcBulk].Box(p + Vector3.up * (h - DcPitDepth) * 0.5f, new Vector3(1f, h + DcPitDepth, 1f));
                        if ((x + y) % 7 == 0) pp[dcWarn].Box(p + Vector3.up * 4.5f, new Vector3(0.9f, 0.08f, 0.9f));
                        if (dist == WALL && y < level.Height && rng.NextDouble() < 0.3)
                            BioVine(pp, p + Vector3.up * h * 0.7f + (level.CellToWorld(new Vector2Int(level.Width / 2, level.Height / 2)) - p).normalized * 0.52f, Range(rng, 2f, 5f), rng);
                        continue;
                    }
                    if (dist >= L1) continue;
                    // ledge
                    pp[dcPlate].Box(p + Vector3.up * -DcPitDepth * 0.5f, new Vector3(1f, DcPitDepth, 1f));
                    if (dist == L0) pp[dcEdge].Box(p + Vector3.up * 0.015f, x < 0 || x >= level.Width ? new Vector3(0.05f, 0.03f, 1f) : new Vector3(1f, 0.03f, 0.05f));
                    // machinery on the ledge (not on the camera side, so the bottom of the level stays clear)
                    if (y > level.Height + 1) continue;
                    float n = Hash(x / 2, y / 2, 17);
                    if (dist >= L0 + 2 && n < 0.35f)
                    {
                        float h = Range(rng, 0.9f, 1.4f);
                        pp[dcHallRack].Box(p + Vector3.up * h * 0.5f, new Vector3(0.9f, h, 0.9f));
                        pp[dcRackTop].Box(p + Vector3.up * (h + 0.01f), new Vector3(0.92f, 0.02f, 0.92f));
                    }
                    else if (dist >= L0 + 2 && n > 0.86f && (x + y) % 3 == 0)
                    {
                        float h = Range(rng, 1.8f, 3.4f);
                        pp[dcTank].Cyl(p, 0.75f, h, 20);
                        pp[dcSteelLight].Cyl(p + Vector3.up * h, 0.6f, 0.15f, 20);
                        pp[dcEdge].Cyl(p + Vector3.up * (h * 0.7f), 0.76f, 0.04f, 20, false);
                    }
                    else if (dist >= L0 + 1 && n > 0.55f && n < 0.7f) BioVat(pp, p, 0.4f, Range(rng, 1.1f, 1.5f), rng);
                    else if (rng.NextDouble() < 0.18) BioWeed(pp, p + new Vector3(Range(rng, -0.3f, 0.3f), 0, Range(rng, -0.3f, 0.3f)), rng, 1.4f);
                }
            // big cooling fans on the hall walls (north side, seen behind the level)
            for (int i = 0; i < 4; i++)
            {
                var fp = PW(level, 6f + i * 11f, -WALL + 0.3f, 3.2f);
                pp[dcSteel].Cyl(fp, 1.6f, 0.3f, 28, true, Quaternion.Euler(-90f, 0, 0));
                pp[dcCable].Cyl(fp + Vector3.forward * -0.3f, 1.4f, 0.05f, 28, true, Quaternion.Euler(-90f, 0, 0));
                for (int b = 0; b < 6; b++)
                {
                    float a = b * Mathf.PI / 3f + i;
                    pp[dcSteelLight].Beam(fp + Vector3.forward * -0.4f, fp + Vector3.forward * -0.4f + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 1.35f, 0.12f, 0.03f, Vector3.forward);
                }
            }
            pp.Finish(city, "DataCoreHall", false);

            // SECTOR signs on the hall wall, like the reference image
            var rot = Quaternion.Euler(20f, 0, 0);
            var signs = new GameObject("HallSigns").transform;
            signs.SetParent(city, false);
            ParkLabel(signs, "BIO-LAB // DATA CORE", PW(level, 12f, -WALL + 0.45f, 6.5f), rot, Hex("#C8FF3A"), 0.12f);
            ParkLabel(signs, "CONTAINMENT BREACH", PW(level, 12f, -WALL + 0.45f, 5.6f), rot, Hex("#C8FF3A"), 0.09f);
            ParkLabel(signs, "BIO-LAB // DATA CORE", PW(level, 33f, -WALL + 0.45f, 6.5f), rot, Hex("#C8FF3A"), 0.12f);
            ParkLabel(signs, "CONTAINMENT BREACH", PW(level, 33f, -WALL + 0.45f, 5.6f), rot, Hex("#C8FF3A"), 0.09f);
            foreach (var tm in signs.GetComponentsInChildren<TextMesh>()) DataCorePower.AddHallSign(tm);

            for (int i = 0; i < 6; i++)
                AddLight(PW(level, 2f + i * 8f, -6f, 3f), Hex("#C8FFC0"), 8f, 1.2f, true);
        }

        // ------------------------------------------------------------------ atmosphere

        static void ApplyDataCoreAtmosphere()
        {
            if (dcRoomNow >= 0) { ApplyDcRoomAtmosphere(DcThemes[Mathf.Clamp(dcRoomNow, 0, DcThemes.Length - 1)]); return; }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex("#0E1A11");
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#A2B696");
            RenderSettings.ambientEquatorColor = Hex("#5A7652");
            RenderSettings.ambientGroundColor = Hex("#34522A");   // the glow of the leak from below

            Light key = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { key = l; break; }
            if (key == null) key = new GameObject("Moon").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = Hex("#F2F4DC");
            key.intensity = 1.55f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.7f;
            key.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
            RenderSettings.sun = key;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#0E1A11"); }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.8f;
            bloom.threshold.value = 1.0f;
            bloom.scatter.value = 0.7f;
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = 1.05f;
            color.contrast.value = 10f;
            color.saturation.value = -4f;   // mossy, not neon
            var split = profile.Add<SplitToning>(true);
            split.shadows.value = Hex("#1A3A2C");
            split.highlights.value = Hex("#D6EBA0");
            split.balance.value = -8f;
            var vignette = profile.Add<Vignette>(true);
            vignette.color.value = Color.black;
            vignette.intensity.value = 0.36f;
            vignette.smoothness.value = 0.45f;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var volume = new GameObject("RealisticPostFX").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 11f;
            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ sector rooms: floor, surroundings, light

        static void BuildDcRoomFloor(LevelBuilder level, Transform city, int band, int room)
        {
            var th = DcThemes[Mathf.Clamp(room, 0, DcThemes.Length - 1)];
            if (dcEpoxyTex == null) dcEpoxyTex = MakeDcEpoxy(651);
            var floor = Pbr("DcEpoxy" + room, dcEpoxyTex, th.floor);
            var outer = Pbr("DcEpoxyOuter" + room, dcEpoxyTex, th.floor * 0.35f);
            floor.SetColor("_BaseColor", th.floor * Hex("#FFF4E0"));   // warmer metal
            var accent = Plain("DcLine" + room, th.accent, 0f, 0.5f, th.accent * 0.7f);   // 16 Dec: quieter guide lines
            var pp = new PP();
            pp[floor].tile = 1f;
            pp[outer].tile = 1f;
            float h = level.cellSize * 0.5f;
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (level.PitCells.Contains(c)) continue;
                    var p = level.CellToWorld(c);
                    pp[floor].Quad(p + new Vector3(-h, 0, -h), p + new Vector3(h, 0, -h), p + new Vector3(h, 0, h), p + new Vector3(-h, 0, h), Vector3.up);
                    if (!level.IsWalkable(c)) continue;
                    // glowing guide lines along every corridor edge: you always see where the corridors go
                    foreach (var d in Dirs)
                    {
                        var nb = c + d;
                        if (level.InBounds(nb) && level.IsWalkable(nb)) continue;
                        var w = new Vector3(d.x, 0, -d.y);
                        var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                        pp[accent].Box(p + w * 0.4f + Vector3.up * 0.006f, along + Abs(w) * 0.02f + Vector3.up * 0.004f);
                    }
                    BioFloorDecor(pp, p, c, q => !level.InBounds(q) || !level.IsWalkable(q), 0.5f, Rng(c, 671 + room), 0.3f, 0.1f);
                }
            // floor around the room (outside the walls)
            float pad = band + 12;
            var a0 = PW(level, -pad, level.Height - 1 + pad, -0.01f) - new Vector3(0.5f, 0, 0.5f);
            var a1 = PW(level, level.Width - 1 + pad, -pad, -0.01f) + new Vector3(0.5f, 0, 0.5f);
            // four strips around the room only (a full quad would cover the lava pits inside)
            float gx0 = -0.5f, gx1 = level.Width - 0.5f, gz0 = -0.5f, gz1 = level.Height - 0.5f, yy = -0.01f;
            void Rect(float x0, float x1, float z0, float z1) =>
                pp[outer].Quad(new Vector3(x0, yy, z0), new Vector3(x1, yy, z0), new Vector3(x1, yy, z1), new Vector3(x0, yy, z1), Vector3.up);
            Rect(a0.x, gx0, a0.z, a1.z);
            Rect(gx1, a1.x, a0.z, a1.z);
            Rect(gx0, gx1, a0.z, gz0);
            Rect(gx0, gx1, gz1, a1.z);
            pp.Finish(city, "RoomFloor", false);
        }

        /// <summary>Around the room: a ring of tall machine cabinets behind the walls (the camera-side row stays low).</summary>
        static void BuildDcRoomBand(LevelBuilder level, Transform city, int band, int room)
        {
            var pp = new PP();
            pp[dcBulk].tile = 1.5f;
            pp[dcHallRack].tile = 1f;
            for (int y = -4; y < level.Height + 4; y++)
                for (int x = -4; x < level.Width + 4; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (level.InBounds(c)) continue;
                    int dist = Mathf.Max(Mathf.Max(-x, x - level.Width + 1), Mathf.Max(-y, y - level.Height + 1));
                    var p = level.CellToWorld(c);
                    if (y >= level.Height) { if (dist == 1) pp[dcBulk].Box(p + Vector3.up * 0.2f, new Vector3(1f, 0.4f, 1f)); continue; }
                    var rng = Rng(c, 661 + room);
                    if (dist == 1)
                    {
                        double roll = rng.NextDouble();
                        var toRoom = level.CellToWorld(new Vector2Int(level.Width / 2, level.Height / 2)) - p; toRoom.y = 0;
                        var face = Mathf.Abs(toRoom.x) > Mathf.Abs(toRoom.z) ? new Vector3(Mathf.Sign(toRoom.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(toRoom.z));
                        if (roll < 0.4) BioVat(pp, p, 0.38f, Range(rng, 1.2f, 1.6f), rng);
                        else if (roll < 0.6) BioTanks(pp, p, rng);
                        else if (roll < 0.72) BioConsole(pp, p, face);
                        else { pp[bioMoss].Box(p + Vector3.up * 0.5f, new Vector3(0.95f, 1f, 0.95f)); BioWeed(pp, p + Vector3.up, rng, 1.6f); }
                    }
                    else if (dist == 3)
                    {
                        // greenhouse wall: low steel base, glass panes in a steel frame, vines hanging down
                        bool ns = y < 0 || y >= level.Height;
                        pp[bioMoss].Box(p + Vector3.up * 0.3f, new Vector3(1f, 0.6f, 1f));
                        pp[bioPane].Box(p + Vector3.up * 2.3f, ns ? new Vector3(1f, 3.4f, 0.05f) : new Vector3(0.05f, 3.4f, 1f));
                        pp[bioFrame].Box(p + Vector3.up * 4.05f, ns ? new Vector3(1f, 0.1f, 0.12f) : new Vector3(0.12f, 0.1f, 1f));
                        if ((x + y) % 2 == 0) pp[bioFrame].Box(p + Vector3.up * 2.3f, new Vector3(0.1f, 3.5f, 0.1f));
                        if (rng.NextDouble() < 0.35) BioVine(pp, p + Vector3.up * 4f, Range(rng, 1f, 3.2f), rng);
                    }
                }
            pp.Finish(city, "RoomSurroundings", false);
        }

        static void ApplyDcRoomAtmosphere(DcTheme th)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = th.fog;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = th.sky;
            RenderSettings.ambientEquatorColor = th.eq;
            RenderSettings.ambientGroundColor = th.ground;
            RenderSettings.reflectionIntensity = 0f;   // 15 Dec: the default sky reflected blue in the glossy floor
            Light key = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { key = l; break; }
            if (key == null) key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = th.light;
            key.intensity = 1.25f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.6f;
            key.transform.rotation = Quaternion.Euler(62f, -25f, 0f);
            RenderSettings.sun = key;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = th.fog; }
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.7f;
            bloom.threshold.value = 1.05f;
            bloom.scatter.value = 0.65f;
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = th.exposure;
            color.contrast.value = 10f;
            color.saturation.value = -4f;
            var split = profile.Add<SplitToning>(true);   // the moss-green look of the reference
            split.shadows.value = Hex("#1A3A2C");
            split.highlights.value = Hex("#D6EBA0");
            split.balance.value = -10f;
            var vignette = profile.Add<Vignette>(true);
            vignette.color.value = Color.black;
            vignette.intensity.value = 0.28f;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var volume = new GameObject("RealisticPostFX").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 11f;
            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ the ending: Nexus City coming back to life

        /// <summary>
        /// The whole city at night for the outro, built far away from the level (only the outro camera sees it).
        /// Windows, street lights and district neon are in 'rings' by distance from the Nexus spire: ringMats[k] are
        /// switched on by DataCoreOutro one ring after another, so the light spreads out from the centre.
        /// West = Neon Outskirts (magenta neon), north = Skyline (tall glass towers), south = the amusement park
        /// (a ferris wheel of bulbs), east = Data Core halls (green strips), the Nexus spire in the middle.
        /// </summary>
        public static Transform BuildOutroCity(Vector3 origin, int ringCount, float radius, out List<Material>[] ringMats, out Material spireBeam)
        {
            EnsureMaterials();
            EnsureDataCoreMaterials();
            var root = new GameObject("OutroCity").transform;
            root.position = origin;
            var rings = new List<Material>[ringCount];   // (an out parameter cannot be used inside the local functions)
            var parts = new Dictionary<Material, RB>();
            var clones = new Dictionary<(Material, int), Material>();
            Material Ring(Material src, int k)
            {
                if (!clones.TryGetValue((src, k), out var m))
                {
                    m = new Material(src) { name = src.name + "_ring" + k };
                    clones[(src, k)] = m;
                    if (rings[k] == null) rings[k] = new List<Material>();
                    rings[k].Add(m);   // DataCoreOutro keeps its emission and starts it dark
                }
                return m;
            }
            RB Get(Material m) { if (!parts.TryGetValue(m, out var rb)) parts[m] = rb = new RB(Vector3.zero); return rb; }
            int RingOf(float d) => Mathf.Clamp((int)(d / radius * ringCount), 0, ringCount - 1);

            var warmDot = Plain("OutroStreetDot", Hex("#FFD9A0"), 0f, 0.5f, Hex("#FFC27A") * 2.4f);
            var pinkNeon = Plain("OutroNeonPink", Hex("#FF8FE0"), 0f, 0.5f, Hex("#FF2BD6") * 3f);
            var greenStrip = Plain("OutroGreen", Hex("#9AFFC8"), 0f, 0.5f, Hex("#3DFF9A") * 2.6f);
            var bulb = Plain("OutroBulb", Hex("#FFE7B8"), 0f, 0.5f, Hex("#FFC26A") * 3f);
            var ground = Plain("OutroGround", Hex("#0B0D12"), 0.2f, 0.4f);

            var g = new RB(Vector3.zero);
            g.Quad(origin + new Vector3(-radius * 1.6f, 0, -radius * 1.6f), Vector3.right * radius * 3.2f, Vector3.forward * radius * 3.2f, Vector2.zero, 4f, 4f);
            Part("OutroGround", root, g, ground, false, true);

            var rng = new System.Random(901);
            const float Step = 3.2f;
            for (float gz = -radius; gz <= radius; gz += Step)
                for (float gx = -radius; gx <= radius; gx += Step)
                {
                    var off = new Vector3(gx, 0, gz);
                    float d = off.magnitude;
                    if (d > radius || d < 7f) continue;
                    // streets: a dot of light on each grid crossing
                    Get(Ring(warmDot, RingOf(d))).Box(origin + off + new Vector3(-Step * 0.5f, 0.05f, -Step * 0.5f), new Vector3(0.18f, 0.1f, 0.18f), 1f);
                    if (rng.NextDouble() < 0.12) continue;
                    float ang = Mathf.Atan2(off.z, off.x) * Mathf.Rad2Deg;   // 0 = east, 90 = north
                    int district = ang > 45f && ang <= 135f ? 1 : (ang > 135f || ang <= -135f) ? 0 : ang <= -45f ? 2 : 3;
                    float sx = Range(rng, 1.3f, 2.4f), sz = Range(rng, 1.3f, 2.4f);
                    float h;
                    Material m;
                    switch (district)
                    {
                        case 1: h = Range(rng, 6f, 16f) * Mathf.Lerp(1.3f, 0.7f, d / radius); m = glassMats[rng.Next(glassMats.Length)]; break;
                        case 0: h = Range(rng, 2f, 6f); m = rng.NextDouble() < 0.5 ? brickMats[rng.Next(brickMats.Length)] : officeMats[rng.Next(officeMats.Length)]; break;
                        case 2: if (d < radius * 0.6f && rng.NextDouble() < 0.6) continue; h = Range(rng, 1.5f, 4f); m = officeMats[rng.Next(officeMats.Length)]; break;
                        default: h = Range(rng, 1.6f, 3.4f); sx *= 1.3f; sz *= 1.3f; m = officeMats[rng.Next(officeMats.Length)]; break;
                    }
                    int k = RingOf(d);
                    var c = origin + off + new Vector3(Range(rng, -0.3f, 0.3f), h * 0.5f, Range(rng, -0.3f, 0.3f));
                    var size = new Vector3(sx, h, sz);
                    Get(Ring(m, k)).Sides(c, size, 2f, 2f, rng.Next(8) * 0.25f);
                    Get(roofMat).Top(c, size, 2f);
                    if (district == 0 && rng.NextDouble() < 0.4)
                        Get(Ring(pinkNeon, k)).Box(c + new Vector3(0, h * 0.5f + 0.05f, 0), new Vector3(sx * 0.9f, 0.08f, 0.08f), 1f);
                    if (district == 3)
                        Get(Ring(greenStrip, k)).Box(c + new Vector3(0, h * 0.5f + 0.05f, 0), new Vector3(sx * 0.95f, 0.06f, 0.1f), 1f);
                }
            // the amusement park in the south: a ferris wheel of bulbs
            {
                var wc = origin + new Vector3(radius * 0.25f, 5f, -radius * 0.45f);
                float d = new Vector2(radius * 0.25f, radius * 0.45f).magnitude;
                var rb = Get(Ring(bulb, RingOf(d)));
                for (int i = 0; i < 48; i++)
                {
                    float a = i * Mathf.PI * 2f / 48f;
                    rb.Box(wc + new Vector3(Mathf.Cos(a) * 4f, Mathf.Sin(a) * 4f, 0), Vector3.one * 0.22f, 1f);
                    if (i % 6 == 0) for (int s = 1; s < 8; s++) rb.Box(wc + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (s * 0.5f), Vector3.one * 0.1f, 1f);
                }
                Get(darkMetalMat).Box(wc + new Vector3(-1.2f, -2.6f, 0), new Vector3(0.2f, 5.2f, 0.2f), 1f);
                Get(darkMetalMat).Box(wc + new Vector3(1.2f, -2.6f, 0), new Vector3(0.2f, 5.2f, 0.2f), 1f);
            }
            // the Nexus spire in the middle
            {
                var sc = origin;
                Get(dcSteel).Prism(sc, 4.5f, 4f, 8);
                Get(dcSteel).Prism(sc + Vector3.up * 4f, 2.6f, 14f, 8);
                Get(dcSteelLight).Prism(sc + Vector3.up * 18f, 1.4f, 10f, 8);
                Get(Ring(greenStrip, 0)).Box(sc + Vector3.up * 18.1f, new Vector3(5.4f, 0.15f, 5.4f), 1f);
            }
            foreach (var pair in parts) Part("Outro_" + pair.Key.name, root, pair.Value, pair.Key, false, false);

            spireBeam = Visuals.Glow(Hex("#7FE8FF"), 0f, 0f, Visuals.GradientTexture(false), true);
            var beam = Visuals.Shape(PrimitiveType.Cylinder, "SpireBeam", root, Vector3.up * 88f, new Vector3(1.4f, 60f, 1.4f), spireBeam);
            beam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int k = 0; k < ringCount; k++) if (rings[k] == null) rings[k] = new List<Material>();
            ringMats = rings;
            return root;
        }
    }
}
