using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Level 4 "BIO-LAB" look (15 Dec, user: "all rooms the same concept - a bio-lab whose leak is poisoning the
    /// generators; no lava under the reactor, cables and supports like the reference image; green instead of red,
    /// weeds growing out of everything"). Shared parts for the reactor hall and the 4 sector rooms:
    ///  - overgrown planter walls (moss with glowing spore spots, leaf clumps on top), on a steel plinth;
    ///  - bio-vats: glass cylinders with glowing green liquid and a plant inside;
    ///  - weeds, hanging vines, rusty tanks, lab consoles;
    ///  - toxic ooze (the leak) instead of lava, for the pit under the hall and the pools in the rooms.
    /// Gameplay (grid, Bugs, cores) is not touched.
    /// </summary>
    public static partial class RealisticCity
    {
        static Material bioMoss, bioOoze, bioVatGlass, bioLiquid, bioLeaf, bioLeafDark, bioLeafLight, bioStem,
            bioSpore, bioRust, bioPane, bioFrame, bioScreen, bioFloor, bioPuddle;

        static readonly Color BioGreen = Hex("#7DFF4A");

        /// <summary>GLSL-style smoothstep: 0 below a, 1 above b. (Mathf.SmoothStep(a, b, t) is NOT this: it returns a value between a and b.)</summary>
        static float Smooth01(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        static void EnsureBioMaterials()
        {
            if (bioMoss != null) return;
            bioMoss = Pbr("BioMoss", MakeBioMoss(701), Color.white);
            bioOoze = Pbr("BioOoze", MakeBioOoze(702), Color.white);
            bioVatGlass = Visuals.Glass(Hex("#B8FFD0"), 0.22f, Hex("#0A2A14"));
            bioLiquid = Plain("BioLiquid", Hex("#5AE83A"), 0f, 0.9f, Hex("#3ACC22") * 0.9f);
            bioLeaf = Plain("BioLeaf", Hex("#58A03A"), 0f, 0.35f);
            bioLeafDark = Plain("BioLeafDark", Hex("#356E2A"), 0f, 0.3f);
            bioLeafLight = Plain("BioLeafLight", Hex("#8CCC4A"), 0f, 0.4f);
            bioStem = Plain("BioStem", Hex("#4A5A2A"), 0f, 0.25f);
            bioSpore = Plain("BioSpore", Hex("#B8FF7A"), 0f, 0.6f, Hex("#7DFF3A") * 2.4f);
            bioRust = Plain("BioRust", Hex("#5A4030"), 0.6f, 0.35f);
            bioPane = Visuals.Glass(Hex("#7ACC6A"), 0.3f, Hex("#0A2A0E"));
            bioFrame = Plain("BioFrame", Hex("#2C3430"), 0.7f, 0.45f);
            bioScreen = Plain("BioScreen", Hex("#0A2A12"), 0f, 0.9f, Hex("#5AFF6A") * 1.4f);
            bioPuddle = Plain("BioPuddle", Hex("#2E5A1E"), 0f, 0.95f, Hex("#3A9A22") * 0.55f);   // small leak puddles on the floor
        }

        /// <summary>Overgrown moss/hedge: dark and light greens, a few glowing spore dots (emission).</summary>
        static TexSet MakeBioMoss(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            c.hasEmission = true;
            var dark = Hex("#0F2A12");
            var light = Hex("#5E9A3E");
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    float big = Fbm(u, v, 8, 3, seed);
                    float leaf = Hash(x / 3, y / 3, seed + 1);
                    float n = big * 0.6f + leaf * 0.4f;
                    var col = Color.Lerp(dark, light, n);
                    if (Hash(x / 2, y / 2, seed + 2) > 0.95f) col = Color.Lerp(col, Hex("#141A0E"), 0.6f);   // gaps
                    c.Set(x, y, col, n, 0f, 0.22f + leaf * 0.1f);
                    // bioluminescent spots: small soft dots in clumps
                    float clump = Smooth01(0.6f, 0.75f, Fbm(u, v, 4, 2, seed + 7));
                    float dot = Hash(x / 5, y / 5, seed + 9) > 0.86f ? 1f : 0f;
                    float e = clump * dot * (0.5f + leaf * 0.5f);
                    c.emi[y * T + x] = Hex("#6AFF3A") * e;
                }
            return c.Build(6f, 1.3f);
        }

        /// <summary>The leak: dark grime with puddles and veins of glowing toxic green (low emission, it must not flood the screen).</summary>
        static TexSet MakeBioOoze(int seed)
        {
            const int T = 256;
            var c = new PixelCanvas(T, T);
            c.hasEmission = true;
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (float)x / T, v = (float)y / T;
                    float f = Fbm(u, v, 4, 4, seed);
                    float vein = Mathf.Clamp01(1f - Mathf.Abs(f - 0.5f) * 60f);   // thin lines only
                    float pool = Smooth01(0.72f, 0.8f, Fbm(u, v, 6, 3, seed + 3)) * 0.7f;   // small, separate puddles (big ones looked like triangles)
                    float glow = Mathf.Clamp01(Mathf.Max(vein * 0.35f, pool));
                    var grime = Color.Lerp(Hex("#1A2219"), Hex("#36422F"), Hash(x, y, seed) * 0.4f + f * 0.6f);   // 16 Dec: mossy grime, not black
                    c.Set(x, y, Color.Lerp(grime, Hex("#2A7A1A"), glow * 0.45f), 1f - glow, 0.2f, 0.35f + glow * 0.55f);
                    c.emi[y * T + x] = Color.Lerp(Color.black, Color.Lerp(Hex("#2AA81A"), Hex("#9AFF5A"), glow * glow), glow);
                }
            return c.Build(2f, 0.7f);   // dim: the deck must stay readable above it
        }

        // ------------------------------------------------------------------ floor details (16 Dec, user: "weeds or leaks on the floors")

        /// <summary>
        /// Moss creeping out from the walls onto the floor (a few weeds in it) and small glowing leak puddles.
        /// blocked(q) = there is a wall/edge on that side; half = half the walkable width of the cell.
        /// </summary>
        static void BioFloorDecor(PP pp, Vector3 p, Vector2Int c, System.Func<Vector2Int, bool> blocked, float half,
                                  System.Random rng, float mossP, float puddleP)
        {
            foreach (var d in Dirs)
            {
                if (!blocked(c + d) || rng.NextDouble() > mossP) continue;
                var w = new Vector3(d.x, 0, -d.y);
                var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                float len = Range(rng, 0.3f, 2f * half);
                float off = Range(rng, -half + len * 0.5f, half - len * 0.5f);
                float depth = Range(rng, 0.07f, 0.17f);
                pp[bioMoss].Box(p + w * (half - depth * 0.5f) + along * off + Vector3.up * 0.006f, along * len + Abs(w) * depth + Vector3.up * 0.012f);
                if (rng.NextDouble() < 0.5)
                    BioWeed(pp, p + w * (half - 0.06f) + along * (off + Range(rng, -len * 0.4f, len * 0.4f)), rng, Range(rng, 0.45f, 0.85f));
            }
            if (rng.NextDouble() < puddleP)
            {
                var q = p + new Vector3(Range(rng, -half * 0.4f, half * 0.4f), 0.004f, Range(rng, -half * 0.4f, half * 0.4f));
                int n = 2 + rng.Next(2);
                for (int i = 0; i < n; i++)
                    pp[bioPuddle].Cyl(q + new Vector3(Range(rng, -0.14f, 0.14f), i * 0.0015f, Range(rng, -0.14f, 0.14f)), Range(rng, 0.08f, 0.22f), 0.004f, 14);
            }
        }

        // ------------------------------------------------------------------ props

        /// <summary>A small clump of weeds: a few leaning blades and leaves. s = size (1 = ~0.3 high).</summary>
        static void BioWeed(PP pp, Vector3 p, System.Random rng, float s)
        {
            int blades = 3 + rng.Next(3);
            for (int i = 0; i < blades; i++)
            {
                float a = Range(rng, 0f, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var top = p + dir * Range(rng, 0.05f, 0.14f) * s + Vector3.up * Range(rng, 0.16f, 0.32f) * s;
                var m = rng.NextDouble() < 0.5 ? bioLeaf : bioLeafLight;
                pp[m].Beam(p + dir * 0.02f, top, 0.025f * s, 0.008f * s, Vector3.up);
            }
            int leaves = 1 + rng.Next(3);
            for (int i = 0; i < leaves; i++)
            {
                var o = new Vector3(Range(rng, -0.08f, 0.08f), Range(rng, 0.03f, 0.1f), Range(rng, -0.08f, 0.08f)) * s;
                pp[rng.NextDouble() < 0.5 ? bioLeaf : bioLeafDark].Sphere(p + o, Range(rng, 0.05f, 0.09f) * s, 0, false, 0.45f);
            }
        }

        /// <summary>A vine hanging down from 'top': a wavy stem with leaves along it.</summary>
        static void BioVine(PP pp, Vector3 top, float len, System.Random rng)
        {
            int seg = Mathf.Max(2, Mathf.RoundToInt(len / 0.3f));
            var prev = top;
            float phase = Range(rng, 0f, 6f);
            for (int i = 1; i <= seg; i++)
            {
                float t = (float)i / seg;
                var next = top + Vector3.down * len * t + new Vector3(Mathf.Sin(phase + t * 5f), 0, Mathf.Cos(phase + t * 4f)) * 0.05f;
                pp[bioStem].Beam(prev, next, 0.025f);
                if (rng.NextDouble() < 0.75)
                    pp[rng.NextDouble() < 0.6 ? bioLeaf : bioLeafLight].Sphere(next + new Vector3(Range(rng, -0.04f, 0.04f), 0, Range(rng, -0.04f, 0.04f)), Range(rng, 0.05f, 0.08f), 0, false, 0.5f);
                prev = next;
            }
        }

        /// <summary>A bio-vat: steel base, glass cylinder, glowing green liquid with a plant inside, steel cap with pipes.
        /// broken = cracked open, liquid low, ooze puddle on the floor around it (the leak).</summary>
        static void BioVat(PP pp, Vector3 p, float r, float h, System.Random rng, bool broken = false)
        {
            pp[dcSteel].Cyl(p, r + 0.06f, 0.14f, 20);
            pp[dcSteelLight].Cyl(p + Vector3.up * 0.14f, r + 0.03f, 0.03f, 20, false);
            float liquid = broken ? h * 0.25f : h * 0.85f;
            pp[bioLiquid].Cyl(p + Vector3.up * 0.15f, r * 0.9f, liquid, 16);
            // the plant growing inside
            var stem = p + Vector3.up * 0.15f;
            pp[bioStem].Beam(stem, stem + Vector3.up * h * 0.7f, 0.04f);
            for (int i = 0; i < 4; i++)
                pp[i % 2 == 0 ? bioLeaf : bioLeafLight].Sphere(stem + Vector3.up * h * (0.3f + i * 0.13f) + new Vector3(Range(rng, -0.08f, 0.08f), 0, Range(rng, -0.08f, 0.08f)), r * 0.42f, 0, false, 0.6f);
            if (!broken)
            {
                pp[bioVatGlass].Cyl(p + Vector3.up * 0.15f, r, h, 20);
                pp[dcSteel].Cyl(p + Vector3.up * (0.15f + h), r + 0.04f, 0.12f, 20);
                pp[dcSteelLight].Cyl(p + Vector3.up * (0.27f + h), r * 0.35f, 0.12f, 10);
                pp[bioSpore].Cyl(p + Vector3.up * (0.15f + h - 0.03f), r + 0.045f, 0.025f, 20, false);
            }
            else
            {
                // jagged lower half of the glass, a fallen cap, ooze spilling out
                pp[bioVatGlass].Cyl(p + Vector3.up * 0.15f, r, h * 0.4f, 20);
                pp[dcSteel].Cyl(p + new Vector3(r * 1.4f, 0.02f, -r * 0.6f), r + 0.04f, 0.1f, 20);
                pp[bioOoze].Cyl(p + Vector3.up * 0.005f, r * 2.1f, 0.01f, 24);
            }
        }

        /// <summary>Rusty chemical tanks (a row of 2-3), like the old tanks in the reference image.</summary>
        static void BioTanks(PP pp, Vector3 p, System.Random rng)
        {
            int n = 2 + rng.Next(2);
            for (int i = 0; i < n; i++)
            {
                var q = p + new Vector3((i - (n - 1) * 0.5f) * 0.32f, 0, Range(rng, -0.08f, 0.08f));
                float h = Range(rng, 0.55f, 0.8f);
                pp[bioRust].Cyl(q, 0.15f, h, 14);
                pp[bioRust].Sphere(q + Vector3.up * h, 0.15f, 1, true, 0.5f);
                pp[dcSteel].Cyl(q + Vector3.up * h * 0.3f, 0.155f, 0.03f, 14, false);
                pp[dcCopper].Beam(q + Vector3.up * (h + 0.08f), q + Vector3.up * (h + 0.08f) + Vector3.right * 0.16f, 0.035f);
            }
        }

        /// <summary>A small lab console with a green screen.</summary>
        static void BioConsole(PP pp, Vector3 p, Vector3 facing)
        {
            var rot = Quaternion.LookRotation(facing, Vector3.up);
            pp[dcSteel].Box(p + Vector3.up * 0.25f, new Vector3(0.42f, 0.5f, 0.3f), rot);
            pp[bioScreen].Box(p + Vector3.up * 0.5f + facing * 0.12f, new Vector3(0.36f, 0.22f, 0.02f), rot * Quaternion.Euler(-25f, 0, 0));
        }

        /// <summary>
        /// One wall cell of a sector room: a steel plinth with an overgrown moss wall on it (hedge-like, like the reference),
        /// leaf clumps on top, spore pods, and the hazard stripe at the foot on the corridor side.
        /// </summary>
        static void BioWallCell(PP pp, LevelBuilder level, Vector2Int c, System.Random rng, float h)
        {
            var p = level.CellToWorld(c);
            bool Wall(Vector2Int q) => !level.InBounds(q) || !level.IsWalkable(q);
            pp[dcSteel].Box(p + Vector3.up * 0.06f, new Vector3(1f, 0.12f, 1f));
            // the moss block: inset on the corridor sides so the plinth shows as a ledge
            float xn = Wall(c + new Vector2Int(-1, 0)) ? 0.5f : 0.44f, xp = Wall(c + new Vector2Int(1, 0)) ? 0.5f : 0.44f;
            float zn = Wall(c + new Vector2Int(0, 1)) ? 0.5f : 0.44f, zp = Wall(c + new Vector2Int(0, -1)) ? 0.5f : 0.44f;
            var ctr = p + new Vector3((xp - xn) * 0.5f, 0.12f + (h - 0.12f) * 0.5f, (zp - zn) * 0.5f);
            pp[bioMoss].Box(ctr, new Vector3(xn + xp, h - 0.12f, zn + zp));
            // lumpy top: leaf clumps break the box silhouette
            int lumps = 2 + rng.Next(2);
            for (int i = 0; i < lumps; i++)
            {
                var o = new Vector3(Range(rng, -0.3f, 0.3f), h, Range(rng, -0.3f, 0.3f));
                pp[rng.NextDouble() < 0.6 ? bioLeafDark : bioLeaf].Sphere(p + o, Range(rng, 0.16f, 0.26f), 0, false, 0.45f);
            }
            if (rng.NextDouble() < 0.14) pp[bioSpore].Sphere(p + new Vector3(Range(rng, -0.25f, 0.25f), h + 0.06f, Range(rng, -0.25f, 0.25f)), 0.055f, 0, true);
            foreach (var d in Dirs)
            {
                if (Wall(c + d)) continue;
                var w = new Vector3(d.x, 0, -d.y);
                var along = new Vector3(Mathf.Abs(w.z), 0, Mathf.Abs(w.x));
                pp[dcHazard].Box(p + w * 0.5f + Vector3.up * 0.06f, along + Abs(w) * 0.01f + Vector3.up * 0.1f);
                if (rng.NextDouble() < 0.18) pp[bioSpore].Sphere(p + w * 0.45f + along * Range(rng, -0.3f, 0.3f) + Vector3.up * Range(rng, 0.3f, h - 0.1f), 0.045f, 0, true);
                if (rng.NextDouble() < 0.12) BioWeed(pp, p + w * 0.56f + along * Range(rng, -0.35f, 0.35f), rng, 0.7f);
            }
        }
    }
}
