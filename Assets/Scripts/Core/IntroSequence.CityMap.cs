using System.Collections;
using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// City Map (one-city redesign, step 1): one aerial hologram map of Nexus City replaces the row of district cards.
    /// Four districts around the central Nexus: Outskirts (west), Skyline (north), Underground Transit (south),
    /// Data Core (east), The Nexus (centre). Glass transit tubes join every district to the Nexus and a city-wide
    /// railway runs everywhere: surface tracks in the outskirts, tunnels (dashed) under the rest, a ring line
    /// around the Nexus and the metro hub under the Underground district.
    /// Districts are dark (no signal) until they are available or restored. Arrow keys move between districts on
    /// the map; ENTER zooms the map into the selected district and the existing swoop takes the camera into play.
    /// The map is generated in code once (3 textures) - no assets needed.
    /// </summary>
    public partial class IntroSequence
    {
        // ---------------------------------------------------------------- map layout (map pixels, y down)

        const int MW = 1600, MH = 1000;

        // index = level number - 1
        // Level 1 sits AROUND the Nexus core: sections A (south-west), B (north-west), C (north-east),
        // linked by the glass tube ring that circles the core. The west edge of the city is a dark bay.
        static readonly Rect[] MapBox =
        {
            new Rect(325f, 75f, 945f, 780f),    // 0 Neon Outskirts: bounding box of the 3 sections (shape = ellipses)
            new Rect(570f, 20f, 460f, 280f),    // 1 Skyline (north)
            new Rect(570f, 700f, 460f, 280f),   // 2 Underground Transit (south)
            new Rect(1090f, 280f, 470f, 500f),  // 3 Data Core (east)
            new Rect(660f, 360f, 280f, 280f),   // 4 The Nexus (centre)
        };

        // hub = where navigation, avenues and "you are here" point to (district 0 = section A, the start)
        static readonly Vector2[] MapHub =
        {
            new Vector2(430f, 760f), new Vector2(800f, 160f), new Vector2(800f, 840f), new Vector2(1325f, 530f), new Vector2(800f, 500f)
        };

        // the three Level 1 sections (ellipses): A = start (south-west), B (north-west), C = Generator (north-east)
        static readonly Vector2[] OutCenter = { new Vector2(430f, 760f), new Vector2(430f, 245f), new Vector2(1160f, 170f) };
        static readonly Vector2[] OutRadius = { new Vector2(105f, 92f), new Vector2(105f, 92f), new Vector2(100f, 82f) };
        static Rect OutBox(int s) => new Rect(OutCenter[s].x - OutRadius[s].x, OutCenter[s].y - OutRadius[s].y, OutRadius[s].x * 2f, OutRadius[s].y * 2f);

        static readonly Vector2 NexusC = new Vector2(800f, 500f);
        const float NexusR = 130f, RailRingR = 155f, TubeRingR = 188f;
        /// <summary>The Ring Line around the whole city (ellipse radii, map pixels).</summary>
        const float CityRingRX = 735f, CityRingRY = 468f;

        static readonly string[] MapNames = { "NEON OUTSKIRTS", "SKYLINE DISTRICT", "AMUSEMENT PARK", "DATA CORE", "THE NEXUS" };
        static readonly string[] MapDesc =
        {
            "Three rain-soaked neighbourhoods around the old lab where PC Man woke up, linked by the glass tube ring.",
            "Three sky decks at different heights above the streets, joined by a glass elevator.",
            "The city's old fun park, abandoned since the blackout. Its lights still flicker.",
            "Deep under the park: the city's old Bio-Lab - four overgrown sectors around the reactor, and something is leaking.",
            "The heart of the city. Restart the Nexus and bring the light back."
        };
        static readonly string[] MapThreats =
        {
            "HUNTER · PATROLLER · BLOCKER", "HUNTER · PATROLLER · SENTINEL", "HUNTER · SENTINEL · BLOCKER",
            "HUNTER · SENTINEL · LASER GATES", "ERASER"
        };
        static readonly string[] MapLinks =
        {
            "GLASS TUBE RING  ·  A → B → C  ·  TUBE TO THE PARK", "GLASS ELEVATOR  ·  SKY TUBE TO THE PARK", "CAROUSEL SHAFT  ·  DOWN TO THE DATA CORE",
            "REACTOR BEAM  ·  POWERS THE WHOLE CITY", "EVERY TUBE AND LINE MEETS HERE"
        };
        static readonly Color[] MapAccent =
        {
            Visuals.Hex("#FF4FD8"), Visuals.Hex("#FFB36B"), Visuals.Hex("#FF9038"), Visuals.Hex("#3DFF9A"), Visuals.Hex("#FFCA28")
        };

        static readonly Color RailCol = Visuals.Hex("#FF9A3C");

        Texture2D mapGround, mapBuildings, mapNetwork;

        /// <summary>Level 1 section PC Man is in (0 = A, 1 = B, 2 = C).</summary>
        static int CurSection => LevelBuilder.Instance != null ? Mathf.Clamp(LevelBuilder.Instance.SectionIndex, 0, 2) : 0;
        float mapZoom, mapFade;
        GUIStyle mName, mText, mLabel, mLabelSmall;

        // ---------------------------------------------------------------- navigation + zoom

        /// <summary>Nearest district in the pressed direction (map y points down).</summary>
        static int MapNeighbour(int from, Vector2 dir)
        {
            int best = from; float bestScore = float.MaxValue;
            for (int i = 0; i < MapHub.Length; i++)
            {
                if (i == from) continue;
                var d = MapHub[i] - MapHub[from];
                float len = d.magnitude, cos = Vector2.Dot(d / len, dir);
                if (cos < 0.35f) continue;
                float score = len * (2f - cos);
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        /// <summary>After ENTER: zoom the map into the selected district, then fade it out over the live city.</summary>
        IEnumerator MapZoomIn()
        {
            IntroAudio.Whoosh(0.5f);
            float t0 = Time.time;
            while (Time.time - t0 < 1.1f) { mapZoom = Smooth((Time.time - t0) / 1.1f); yield return null; }
            mapZoom = 1f;
            t0 = Time.time;
            while (Time.time - t0 < 0.4f) { mapFade = (Time.time - t0) / 0.4f; yield return null; }
            mapFade = 1f;
        }

        Rect MapView()
        {
            var full = new Rect(0f, 0f, MW, MH);
            if (mapZoom <= 0f) return full;
            var b = selected == 0 ? OutBox(CurSection) : MapBox[selected];   // Level 1 zooms into the section PC Man is in
            float w = Mathf.Max(b.width * 1.25f, b.height * 1.25f * MW / MH), h = w * MH / MW;
            var target = new Rect(b.center.x - w / 2f, b.center.y - h / 2f, w, h);
            float t = mapZoom;
            return new Rect(Mathf.Lerp(full.x, target.x, t), Mathf.Lerp(full.y, target.y, t),
                            Mathf.Lerp(full.width, target.width, t), Mathf.Lerp(full.height, target.height, t));
        }

        // ---------------------------------------------------------------- texture generation

        void BuildCityMap()
        {
            if (mapGround != null) return;
            var ground = new Color[MW * MH];
            var build = new Color[MW * MH];
            var net = new Color[MW * MH];
            var rnd = new System.Random(2026);

            // ground: dark hologram plate, faint grid, district plates, ring road + avenues
            var baseC = new Color(0.025f, 0.03f, 0.045f, 0.93f);
            for (int y = 0; y < MH; y++)
                for (int x = 0; x < MW; x++)
                {
                    var c = baseC;
                    bool district = InsideAnyDistrict(x, y) >= 0;
                    float shore = 250f + 45f * Mathf.Sin(y / 95f) + 25f * Mathf.Sin(y / 31f + 1.3f);
                    if (!district && x < shore)
                    {
                        // dark bay on the west edge, faint wave lines
                        c = new Color(0.015f, 0.035f, 0.065f, 0.93f);
                        if ((y + (int)(6f * Mathf.Sin(x / 23f))) % 14 == 0 && (x / 9) % 3 != 0) c += new Color(0.02f, 0.05f, 0.08f, 0f);
                        if (x > shore - 3f) c = new Color(0.08f, 0.16f, 0.24f, 0.93f);   // shore line
                    }
                    else
                    {
                        if (x % 50 == 0 || y % 50 == 0) c += new Color(0.025f, 0.035f, 0.05f, 0f);
                        if (district) c += new Color(0.022f, 0.026f, 0.034f, 0f);
                    }
                    ground[y * MW + x] = c;
                }
            var road = new Color(0.11f, 0.12f, 0.15f, 1f);
            Circle(ground, NexusC, (RailRingR + TubeRingR) / 2f, 8f, road);
            for (int i = 0; i < 4; i++) Line(ground, MapHub[i], NexusC, 7f, road);

            // buildings (grey, tinted per district when drawn)
            Blocks(build, rnd, 0, 18, 6, 0.55f);
            Blocks(build, rnd, 1, 22, 4, 0.93f);
            Blocks(build, rnd, 2, 20, 5, 0.85f);
            Blocks(build, rnd, 3, 34, 6, 0.8f);
            NexusRings(build);

            // network: railway (orange) and glass tubes (cyan)
            var U = MapHub[2];
            // metro: ring line around the Nexus + spokes to the districts
            CircleDashed(net, NexusC, RailRingR, 3f, RailCol);
            Rail(net, new[] { MapHub[1], new Vector2(800f, NexusC.y - RailRingR) }, false);
            Rail(net, new[] { MapHub[3], new Vector2(1090f, 505f), new Vector2(NexusC.x + RailRingR, 500f) }, false);
            Rail(net, new[] { U, new Vector2(800f, NexusC.y + RailRingR) }, false);
            Rail(net, new[] { new Vector2(560f, 500f), new Vector2(NexusC.x - RailRingR, 500f) }, false);
            // metro under the Level 1 sections: A -> Underground hub, C -> Data Core
            Rail(net, new[] { OutCenter[0], new Vector2(560f, 840f), U }, false);
            Rail(net, new[] { OutCenter[1], new Vector2(560f, 500f), new Vector2(560f, 700f), OutCenter[0] }, false);
            Rail(net, new[] { OutCenter[2], new Vector2(1325f, 240f), MapHub[3] }, false);
            // freight line Data Core -> metro hub, and the dense metro grid under the Underground district
            Rail(net, new[] { MapHub[3], new Vector2(1250f, 810f), new Vector2(1030f, 840f), U }, false);
            Rail(net, new[] { new Vector2(610f, 780f), new Vector2(990f, 780f) }, false);
            Rail(net, new[] { new Vector2(610f, 900f), new Vector2(990f, 900f) }, false);
            Rail(net, new[] { new Vector2(690f, 725f), new Vector2(690f, 955f) }, false);
            Rail(net, new[] { new Vector2(910f, 725f), new Vector2(910f, 955f) }, false);
            // the RING LINE (user idea, 6 Dec): one surface railway around the whole city, passing every district,
            // crossing the bay on a bridge; it is the same line that runs around every level in the game
            {
                var loop = new Vector2[97];
                for (int i = 0; i <= 96; i++)
                {
                    float an = i * 2f * Mathf.PI / 96;
                    loop[i] = NexusC + new Vector2(Mathf.Cos(an) * CityRingRX, Mathf.Sin(an) * CityRingRY);
                }
                Rail(net, loop, true);
            }
            // metro under the Skyline (it gets a station on its lowest floor)
            Rail(net, new[] { new Vector2(610f, 110f), new Vector2(990f, 110f) }, false);

            // glass tubes: the ring around the core, spokes into the core, and A, B, C + Data Core onto the ring
            {
                int n = 64;
                var ring = new Vector2[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float an = i * 2f * Mathf.PI / n;
                    ring[i] = NexusC + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * TubeRingR;
                }
                Tube(net, ring);
            }
            System.Func<Vector2, Vector2> OnRing = q => NexusC + (q - NexusC).normalized * TubeRingR;
            float k = NexusR * 0.7071f;
            foreach (var d in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) })
                Tube(net, new[] { NexusC + d * (TubeRingR * 0.7071f), NexusC + d * k });
            for (int s = 0; s < 3; s++) Tube(net, new[] { OutCenter[s], OnRing(OutCenter[s]) });
            Tube(net, new[] { new Vector2(1120f, 470f), OnRing(new Vector2(1120f, 470f)) });

            // stations
            var st = new Color(1f, 0.86f, 0.7f, 1f);
            foreach (var p in OutCenter) Square(net, p, 7f, st);
            Square(net, MapHub[1], 7f, st); Square(net, U, 9f, st); Square(net, MapHub[3], 7f, st);
            Square(net, new Vector2(800f, NexusC.y - RailRingR), 6f, st);
            Square(net, new Vector2(800f, NexusC.y + RailRingR), 6f, st);
            Square(net, new Vector2(NexusC.x - RailRingR, 500f), 6f, st);
            Square(net, new Vector2(NexusC.x + RailRingR, 500f), 6f, st);

            mapGround = ToTex(ground); mapBuildings = ToTex(build); mapNetwork = ToTex(net);
        }

        static Texture2D ToTex(Color[] src)
        {
            var flipped = new Color[src.Length];
            for (int y = 0; y < MH; y++) System.Array.Copy(src, y * MW, flipped, (MH - 1 - y) * MW, MW);
            var t = new Texture2D(MW, MH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels(flipped);
            t.Apply(false, true);
            return t;
        }

        static bool InsideDistrict(int i, float x, float y)
        {
            if (i == 0)
            {
                for (int s = 0; s < 3; s++)
                {
                    float dx = (x - OutCenter[s].x) / OutRadius[s].x, dy = (y - OutCenter[s].y) / OutRadius[s].y;
                    if (dx * dx + dy * dy <= 1f) return true;
                }
                return false;
            }
            if (i == 4) return (new Vector2(x, y) - NexusC).sqrMagnitude <= NexusR * NexusR;
            var b = MapBox[i];
            float rx = b.width / 2f - 6f, ry = b.height / 2f - 6f;
            float ux = (x - b.center.x) / rx, uy = (y - b.center.y) / ry;
            return ux * ux * ux * ux + uy * uy * uy * uy <= 1f;   // rounded rectangle
        }

        static int InsideAnyDistrict(int x, int y)
        {
            for (int i = 0; i < 5; i++)
            {
                var b = MapBox[i];
                if (x < b.xMin || x >= b.xMax || y < b.yMin || y >= b.yMax) continue;
                if (InsideDistrict(i, x, y)) return i;
            }
            return -1;
        }

        static void Blocks(Color[] px, System.Random rnd, int district, int size, int gap, float fill)
        {
            var b = MapBox[district];
            for (int by = (int)b.yMin; by < b.yMax; by += size)
                for (int bx = (int)b.xMin; bx < b.xMax; bx += size)
                {
                    float r = (float)rnd.NextDouble(), v = 0.42f + 0.58f * (float)rnd.NextDouble();
                    int w = size - gap, h = size - gap;
                    // the Data Core gets long factory halls, the Skyline some double towers
                    if (district == 3 && rnd.NextDouble() < 0.3) w = size * 2 - gap;
                    if (district == 1 && rnd.NextDouble() < 0.15) h = size * 2 - gap;
                    if (r > fill || !InsideDistrict(district, bx + w / 2f, by + h / 2f)) continue;
                    for (int y = by; y < by + h && y < MH; y++)
                        for (int x = bx; x < bx + w && x < MW; x++)
                        {
                            if (!InsideDistrict(district, x, y)) continue;
                            float s = v;
                            if (y == by || x == bx) s = Mathf.Min(1f, v + 0.3f);            // lit edge
                            else if (y == by + h - 1 || x == bx + w - 1) s = v * 0.6f;      // shadow edge
                            else if ((x - bx) % 4 == 2 && (y - by) % 4 == 2) s = Mathf.Min(1f, v + 0.18f);   // windows
                            px[y * MW + x] = new Color(s, s, s, 1f);
                        }
                }
        }

        static void NexusRings(Color[] px)
        {
            var b = MapBox[4];
            for (int y = (int)b.yMin; y < b.yMax; y++)
                for (int x = (int)b.xMin; x < b.xMax; x++)
                {
                    var d = new Vector2(x, y) - NexusC;
                    float r = d.magnitude, ang = (Mathf.Atan2(d.y, d.x) / (2f * Mathf.PI) + 1f) % 1f;
                    float v = 0f;
                    if (r < 34f) v = 1f;
                    else if (r < 38f) v = 0.5f;
                    else if (r > 52f && r < 78f && (ang * 6f + 0.04f) % 1f > 0.12f) v = 0.82f;
                    else if (r > 96f && r < 124f && (ang * 12f + 0.03f) % 1f > 0.16f) v = 0.62f;
                    if (v <= 0f) continue;
                    if ((x % 5 == 0 || y % 5 == 0) && r > 40f) v *= 0.8f;
                    px[y * MW + x] = new Color(v, v, v, 1f);
                }
        }

        // ---- small raster helpers (anti-aliased, alpha over)

        static void Blend(Color[] px, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= MW || y >= MH || a <= 0f) return;
            int i = y * MW + x;
            var d = px[i];
            float oa = a + d.a * (1f - a);
            if (oa <= 0f) return;
            var rgb = (new Color(c.r, c.g, c.b) * a + new Color(d.r, d.g, d.b) * d.a * (1f - a)) / oa;
            px[i] = new Color(rgb.r, rgb.g, rgb.b, oa);
        }

        /// <summary>Thick line; dash &gt; 0 draws dashes of that length (gap = 0.7 x dash).</summary>
        static void Line(Color[] px, Vector2 a, Vector2 b, float width, Color c, float dash = 0f)
        {
            float half = width / 2f;
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - half - 1), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + half + 1);
            int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - half - 1), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + half + 1);
            var ab = b - a; float len2 = Mathf.Max(0.0001f, ab.sqrMagnitude), len = Mathf.Sqrt(len2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    if (dash > 0f && (t * len) % (dash * 1.7f) > dash) continue;
                    float dist = (a + ab * t - p).magnitude;
                    Blend(px, x, y, c, Mathf.Clamp01(half + 0.5f - dist) * c.a);
                }
        }

        static void Circle(Color[] px, Vector2 c, float r, float width, Color col)
        {
            int n = Mathf.CeilToInt(2f * Mathf.PI * r / 6f);
            for (int i = 0; i < n; i++)
            {
                float a0 = i * 2f * Mathf.PI / n, a1 = (i + 1) * 2f * Mathf.PI / n;
                Line(px, c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r, c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r, width, col);
            }
        }

        static void CircleDashed(Color[] px, Vector2 c, float r, float width, Color col)
        {
            int n = Mathf.CeilToInt(2f * Mathf.PI * r / 10f);
            for (int i = 0; i < n; i += 2)
            {
                float a0 = i * 2f * Mathf.PI / n, a1 = (i + 1) * 2f * Mathf.PI / n;
                Line(px, c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r, c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r, width, new Color(col.r, col.g, col.b, 0.8f));
            }
        }

        static void Square(Color[] px, Vector2 p, float half, Color c)
        {
            for (int y = (int)(p.y - half); y <= (int)(p.y + half); y++)
                for (int x = (int)(p.x - half); x <= (int)(p.x + half); x++)
                {
                    bool edge = Mathf.Abs(x - p.x) > half - 2f || Mathf.Abs(y - p.y) > half - 2f;
                    Blend(px, x, y, edge ? c : new Color(0.08f, 0.06f, 0.05f, 1f), 1f);
                }
        }

        /// <summary>Railway polyline: surface = solid rails with sleepers, tunnel = dashed.</summary>
        static void Rail(Color[] px, Vector2[] pts, bool surface)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                if (!surface) { Line(px, a, b, 3f, new Color(RailCol.r, RailCol.g, RailCol.b, 0.75f), 12f); continue; }
                var dir = (b - a).normalized; var n = new Vector2(-dir.y, dir.x);
                float len = (b - a).magnitude;
                for (float s = 0f; s < len; s += 9f)
                {
                    var m = a + dir * s;
                    Line(px, m - n * 5f, m + n * 5f, 1.6f, new Color(0.55f, 0.42f, 0.3f, 0.7f));
                }
                Line(px, a + n * 2.5f, b + n * 2.5f, 1.8f, RailCol);
                Line(px, a - n * 2.5f, b - n * 2.5f, 1.8f, RailCol);
            }
        }

        /// <summary>Glass transit tube: soft glow, glass walls, bright core, light rings.</summary>
        static void Tube(Color[] px, Vector2[] pts)
        {
            var cy = Visuals.Cyan;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                Line(px, a, b, 16f, new Color(cy.r, cy.g, cy.b, 0.12f));
                Line(px, a, b, 9f, new Color(cy.r * 0.6f, cy.g * 0.8f, cy.b, 0.35f));
                Line(px, a, b, 2.4f, new Color(0.75f, 0.97f, 1f, 0.95f));
                var dir = (b - a).normalized; var n = new Vector2(-dir.y, dir.x);
                float len = (b - a).magnitude;
                for (float s = 11f; s < len - 4f; s += 22f)
                {
                    var m = a + dir * s;
                    Line(px, m - n * 6f, m + n * 6f, 2f, new Color(0.6f, 0.95f, 1f, 0.75f));
                }
            }
        }

        // ---------------------------------------------------------------- drawing

        void CreateMapStyles()
        {
            mName = new GUIStyle(bCardName) { fontSize = 36 };
            mText = new GUIStyle(bCardText) { fontSize = 16 };
            mLabel = new GUIStyle(bCardName) { fontSize = 15 };
            mLabelSmall = new GUIStyle(bSmall) { fontSize = 11 };
        }

        Color DistrictTint(int i, float a)
        {
            int st = DistrictState(i);
            var acc = MapAccent[i];
            switch (st)
            {
                case 3: return new Color(Mathf.Lerp(acc.r, 1f, 0.3f), Mathf.Lerp(acc.g, 1f, 0.3f), Mathf.Lerp(acc.b, 1f, 0.3f), a);   // powered
                case 0: { float p = 0.62f + 0.12f * Mathf.Sin(Time.time * 2.5f); return new Color(acc.r * p, acc.g * p, acc.b * p, a); }
                case 1: return new Color(0.28f, 0.3f, 0.36f, a);
                default:
                {
                    float f = Mathf.PerlinNoise(Time.time * 3f, i * 7.3f) > 0.78f ? 0.32f : 0.17f;   // dead district, flickers
                    return new Color(f, f, f * 1.15f, a);
                }
            }
        }

        void DrawCityMap(float VW, float VH)
        {
            if (mapGround == null) BuildCityMap();
            if (mName == null) CreateMapStyles();
            float a = menuAlpha * (1f - mapFade);
            float t = Time.time - menuStart;
            float ui = a * (1f - Mathf.Clamp01(mapZoom * 2.5f));     // labels and panel leave during the zoom

            Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0f, 0.5f * menuAlpha * (1f - mapFade)));

            // header
            float hx = 80f, hy = VH * 0.11f;
            GUI.color = new Color(1f, 1f, 1f, ui);
            GUI.Label(new Rect(hx, hy, 600f, 20f), Sp("PC MAN – NEXUS  ·  NEXUS CITY"), bSmall);
            GUI.Label(new Rect(hx - 2f, hy + 18f, 900f, 60f), "SELECT DISTRICT", bHeaderBig);
            int online = 0; for (int i = 0; i < 4; i++) if (DistrictState(i) == 3) online++;   // 4 playable regions (THE NEXUS has no Generator)
            GUI.Label(new Rect(VW - 480f, hy + 30f, 400f, 24f), $"<color=#{HexOf(Visuals.NeonYellow)}>{online}</color> / 4   GENERATORS ONLINE   ·   CITY POWER {online * 25}%", bSmallR);

            // map frame (grows in)
            float e = Ease(t / 0.5f);
            float mh = Mathf.Min((VW - 160f) * 0.64f * MH / MW, VH * 0.64f), mw = mh * MW / MH;
            var R = new Rect(hx, VH * 0.2f + (1f - e) * 30f, mw, mh);
            float zoomGrow = Smooth(mapZoom);
            R = new Rect(Mathf.Lerp(R.x, 0f, zoomGrow), Mathf.Lerp(R.y, 0f, zoomGrow), Mathf.Lerp(R.width, VW, zoomGrow), Mathf.Lerp(R.height, VH, zoomGrow));
            if (Map3DReady) DrawMap3DContents(R, a * e, ui * e); else DrawMapContents(R, a * e, ui * e);

            // frame + corner ticks
            var fc = new Color(Visuals.Cyan.r, Visuals.Cyan.g, Visuals.Cyan.b, 0.35f * ui);
            Box(new Rect(R.x, R.y, R.width, 1f), fc); Box(new Rect(R.x, R.yMax - 1f, R.width, 1f), fc);
            Box(new Rect(R.x, R.y, 1f, R.height), fc); Box(new Rect(R.xMax - 1f, R.y, 1f, R.height), fc);
            var tc = new Color(Visuals.Cyan.r, Visuals.Cyan.g, Visuals.Cyan.b, 0.9f * ui);
            foreach (var cx in new[] { R.x, R.xMax - 22f }) foreach (var cy in new[] { R.y, R.yMax - 2f }) Box(new Rect(cx, cy, 22f, 2f), tc);
            foreach (var cx in new[] { R.x, R.xMax - 2f }) foreach (var cy in new[] { R.y, R.yMax - 22f }) Box(new Rect(cx, cy, 2f, 22f), tc);
            GUI.color = new Color(1f, 1f, 1f, 0.7f * ui);
            GUI.Label(new Rect(R.x, R.yMax + 6f, R.width, 18f),
                Map3DReady ? $"GROUND  ·  NEON OUTSKIRTS AROUND THE LAB      ELEVATED  ·  SKYLINE DECKS      CENTRE  ·  THE PARK      <color=#{HexOf(MapAccent[3])}>UNDERGROUND</color>  ·  DATA CORE      CLICK A DISTRICT"
                : $"<color=#{HexOf(Visuals.Cyan)}>━━</color>  TRANSIT TUBE      <color=#{HexOf(RailCol)}>═══</color>  RING LINE / SURFACE RAIL      <color=#{HexOf(RailCol)}>- - -</color>  METRO TUNNEL      <color=#FFDCB3>■</color>  STATION",
                mLabelSmall);

            // info panel
            float px0 = R.xMax + 48f, pw = Mathf.Min(560f, VW - px0 - 70f);
            if (pw > 200f) DrawMapPanel(new Rect(px0 + (1f - e) * 40f, R.y, pw, R.height), ui * e);

            GUI.color = new Color(1f, 1f, 1f, ui);
            GUI.Label(new Rect(0, VH - VH * 0.11f * bars - 46f, VW, 24f),
                $"<color=#FFFFFF>←  ↑  ↓  →</color>   SELECT DISTRICT            <color=#{HexOf(Visuals.NeonYellow)}>ENTER</color>   START", bSmallC);
            GUI.color = Color.white;
        }

        void DrawMapContents(Rect R, float a, float ui)
        {
            var view = MapView();
            GUI.BeginGroup(R);
            System.Func<Rect, Rect> S = q => new Rect((q.x - view.x) / view.width * R.width, (q.y - view.y) / view.height * R.height,
                                                     q.width / view.width * R.width, q.height / view.height * R.height);
            System.Func<Vector2, Vector2> P = p => new Vector2((p.x - view.x) / view.width * R.width, (p.y - view.y) / view.height * R.height);
            System.Action<Texture2D, Rect, Color> Tex = (tex, q, c) =>
            {
                GUI.color = c;
                GUI.DrawTextureWithTexCoords(S(q), tex, new Rect(q.x / MW, 1f - (q.y + q.height) / MH, q.width / MW, q.height / MH));
            };

            var full = new Rect(0f, 0f, MW, MH);
            Tex(mapGround, full, new Color(1f, 1f, 1f, a));
            for (int s3 = 0; s3 < 3; s3++) Tex(mapBuildings, OutBox(s3), DistrictTint(0, a));
            for (int i = 1; i < 5; i++) Tex(mapBuildings, MapBox[i], DistrictTint(i, a));
            Tex(mapNetwork, full, new Color(1f, 1f, 1f, a * 0.95f));
            // trains running on the Ring Line around the city and on the metro ring around the core
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
                var head = new Color(1f, 0.93f, 0.78f, a * pulse);
                float sz = Mathf.Max(9f, 18f * R.width / view.width);
                for (int k = 0; k < 3; k++)
                {
                    float an = Time.time * 0.07f + k * 2.0944f;
                    var tp = P(NexusC + new Vector2(Mathf.Cos(an) * CityRingRX, Mathf.Sin(an) * CityRingRY));
                    for (int c = 1; c <= 3; c++)   // three trailing cars
                    {
                        var tb = P(NexusC + new Vector2(Mathf.Cos(an - 0.022f * c) * CityRingRX, Mathf.Sin(an - 0.022f * c) * CityRingRY));
                        Box(new Rect(tb.x - sz * 0.35f, tb.y - sz * 0.35f, sz * 0.7f, sz * 0.7f), new Color(RailCol.r, RailCol.g, RailCol.b, a * (1f - c * 0.2f)));
                    }
                    Box(new Rect(tp.x - sz / 2f, tp.y - sz / 2f, sz, sz), head);
                }
                for (int k = 0; k < 2; k++)
                {
                    float an = -Time.time * 0.22f + k * Mathf.PI;
                    var tp = P(NexusC + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * RailRingR);
                    Box(new Rect(tp.x - sz * 0.4f, tp.y - sz * 0.4f, sz * 0.8f, sz * 0.8f), head);
                }
            }
            // scan lines
            GUI.color = new Color(0.5f, 0.85f, 1f, 0.05f * a);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, R.width, R.height), noiseTex, new Rect(Time.time * 0.02f, 0f, R.width / 256f, R.height / 256f));

            // selection brackets (Level 1: around each of its three sections)
            {
                int st = DistrictState(selected);
                var c = st == 0 ? Visuals.NeonYellow : new Color(0.85f, 0.87f, 0.9f);
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 5f);
                float shake = Time.time - shakeAt < 0.35f ? Mathf.Sin((Time.time - shakeAt) * 60f) * 8f * (1f - (Time.time - shakeAt) / 0.35f) : 0f;
                var bc = new Color(c.r, c.g, c.b, pulse * ui);
                var rects = selected == 0 ? new[] { OutBox(0), OutBox(1), OutBox(2) } : new[] { MapBox[selected] };
                foreach (var q in rects)
                {
                    var b = S(q);
                    b.x += shake;
                    float L = Mathf.Min(26f, b.width * 0.3f), th = 3f;
                    Box(new Rect(b.x, b.y, L, th), bc); Box(new Rect(b.x, b.y, th, L), bc);
                    Box(new Rect(b.xMax - L, b.y, L, th), bc); Box(new Rect(b.xMax - th, b.y, th, L), bc);
                    Box(new Rect(b.x, b.yMax - th, L, th), bc); Box(new Rect(b.x, b.yMax - L, th, L), bc);
                    Box(new Rect(b.xMax - L, b.yMax - th, L, th), bc); Box(new Rect(b.xMax - th, b.yMax - L, th, L), bc);
                }
            }

            // district labels
            var anchors = new[] { new Vector2(330f, 862f), new Vector2(585f, 28f), new Vector2(585f, 708f), new Vector2(1105f, 788f), new Vector2(995f, 612f) };
            for (int i = 0; i < 5; i++)
            {
                int st = DistrictState(i);
                var p = P(anchors[i]);
                var acc = st == 0 || st == 3 ? MapAccent[i] : new Color(0.6f, 0.63f, 0.7f);
                GUI.color = new Color(1f, 1f, 1f, ui * (i == selected ? 1f : 0.8f));
                mLabel.normal.textColor = st == 2 ? new Color(0.55f, 0.58f, 0.64f) : Color.white;
                GUI.Label(new Rect(p.x, p.y, 320f, 20f), $"<color=#{HexOf(acc)}>{i + 1:00}</color>  {(st == 2 ? "SIGNAL LOST" : MapNames[i])}", mLabel);
                string chip = st == 0 ? "AVAILABLE" : st == 1 ? "LOCKED" : st == 3 ? "POWER RESTORED" : "NO SIGNAL";
                GUI.Label(new Rect(p.x + 28f, p.y + 18f, 300f, 16f), chip, mLabelSmall);
            }
            // Outskirts sections
            string[] sec = { "A  START", "B", "C  GENERATOR" };
            for (int s = 0; s < 3; s++)
            {
                var p = P(OutCenter[s] + new Vector2(14f, -26f));
                GUI.color = new Color(1f, 1f, 1f, 0.75f * ui);
                GUI.Label(new Rect(p.x, p.y, 140f, 16f), sec[s], mLabelSmall);
            }
            // you are here
            int cur = Mathf.Clamp(level != null ? level.levelNumber - 1 : 0, 0, 4);
            {
                var p = P(cur == 0 ? OutCenter[CurSection] : MapHub[cur]);
                float r = 7f + 5f * ((Time.time * 1.2f) % 1f);
                var y = Visuals.NeonYellow;
                Box(new Rect(p.x - r, p.y - r, r * 2f, r * 2f), new Color(y.r, y.g, y.b, 0.25f * (1f - (Time.time * 1.2f) % 1f) * a));
                Box(new Rect(p.x - 5f, p.y - 5f, 10f, 10f), new Color(y.r, y.g, y.b, a));
                GUI.color = new Color(1f, 1f, 1f, ui);
                GUI.Label(new Rect(p.x + 10f, p.y - 8f, 160f, 16f), $"<color=#{HexOf(y)}>PC MAN</color>", mLabelSmall);
            }
            GUI.EndGroup();
            GUI.color = Color.white;
        }

        void DrawMapPanel(Rect r, float a)
        {
            if (a <= 0.01f) return;
            int i = selected, st = DistrictState(i);
            var acc = MapAccent[i];
            Box(r, new Color(0.02f, 0.022f, 0.03f, 0.88f * a));
            Box(new Rect(r.x, r.y, r.width, 3f), new Color(acc.r, acc.g, acc.b, (st == 2 ? 0.3f : 0.9f) * a));
            float x = r.x + 24f, w = r.width - 48f, y = r.y + 22f;

            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(x, y, w, 18f), Sp($"DISTRICT {i + 1:00}"), bSmall); y += 24f;
            GUI.Label(new Rect(x, y, w, 44f), st == 2 ? "— — — — —" : MapNames[i], mName); y += 52f;

            // picture (only districts that have a card image), otherwise static
            float ih = Mathf.Min(w * 0.45f, r.height * 0.32f);
            var img = new Rect(x, y, w, ih);
            Texture2D tex = cardImages != null && i < cardImages.Length ? cardImages[i] : null;
            if (tex == null || st == 2)
            {
                GUI.color = new Color(0.3f, 0.31f, 0.34f, a);
                GUI.DrawTextureWithTexCoords(img, noiseTex, new Rect(Random.value, Random.value, 0.6f, 0.4f));
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(img, Sp(st == 2 ? "NO SIGNAL" : "NO IMAGE YET"), new GUIStyle(bSmallC) { fontSize = 15 });
            }
            else
            {
                float imgAspect = img.width / img.height, texAspect = tex.width / (float)tex.height;
                float uvH = 0.8f, uvW = Mathf.Min(1f, uvH * imgAspect / texAspect);
                float pan = 0.5f + 0.5f * Mathf.Sin(Time.time * 0.12f);
                GUI.color = st == 1 ? new Color(0.32f, 0.32f, 0.35f, a) : new Color(1f, 1f, 1f, a);
                GUI.DrawTextureWithTexCoords(img, tex, new Rect((1f - uvW) * pan, 0.1f, uvW, uvH));
            }
            y += ih + 18f;

            GUI.color = new Color(1f, 1f, 1f, a);
            if (st == 2)
            {
                GUI.Label(new Rect(x, y, w, 60f), "District data corrupted. Restore the districts before it to reach it.", mText);
                return;
            }
            GUI.Label(new Rect(x, y, w, 46f), MapDesc[i], mText); y += 54f;
            Box(new Rect(x, y, w, 1f), new Color(1f, 1f, 1f, 0.12f * a)); y += 12f;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(x, y, w, 16f), Sp("THREATS"), new GUIStyle(bSmall) { fontSize = 10 }); y += 17f;
            GUI.Label(new Rect(x, y, w, 20f), MapThreats[i], new GUIStyle(bCardText) { fontSize = 14, wordWrap = false }); y += 28f;
            GUI.Label(new Rect(x, y, w, 16f), Sp("CONNECTIONS"), new GUIStyle(bSmall) { fontSize = 10 }); y += 17f;
            GUI.Label(new Rect(x, y, w, 20f), MapLinks[i], new GUIStyle(bCardText) { fontSize = 14, wordWrap = false }); y += 32f;

            string status;
            if (st == 0)
            {
                int cores = GameManager.Instance != null ? GameManager.Instance.CoresTotal : 10;   // whole district (all sections / floors)
                status = $"<color=#FF3158>●</color>  GENERATOR OFFLINE   ·   {cores} NEXUS CORES";
            }
            else if (st == 3) status = "<color=#5CFF8A>●</color>  GENERATOR ONLINE   ·   POWER RESTORED";
            else status = $"<color=#9AA0AA>●</color>  LOCKED   ·   RESTORE {MapNames[Mathf.Max(0, i - 1)]} FIRST";
            GUI.Label(new Rect(x, y, w, 20f), status, new GUIStyle(bSmall) { fontSize = 13 });
            GUI.color = Color.white;
        }
    }
}
