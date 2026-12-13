// PBT 10 - Fantazmat inteligjente
// Reads the level layout text (# = wall) into a walkability grid.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nexus.Chase
{
    public class GridMap
    {
        readonly string[] rows;
        public int Width { get; }
        public int Height { get; }

        public GridMap(string layoutText)
        {
            var lines = new List<string>();
            foreach (var raw in layoutText.Replace("\r", "").Split('\n'))
            {
                if (raw.Length > 0) lines.Add(raw);
            }
            rows = lines.ToArray();
            Height = rows.Length;
            int w = 0;
            foreach (var r in rows) w = Math.Max(w, r.Length);
            Width = w;
        }

        public char CharAt(Vector2Int c)
        {
            if (c.y < 0 || c.y >= Height || c.x < 0 || c.x >= rows[c.y].Length) return '#';
            return rows[c.y][c.x];
        }

        /// <summary>
        /// Same rule as LevelBuilder: '#' and 'V' (Level 3 city view) are walls.
        /// Outside the map counts as wall, so a Bug can never leave it.
        /// </summary>
        public bool IsWalkable(Vector2Int c)
        {
            char ch = CharAt(c);
            return ch != '#' && ch != 'V';
        }

        public List<Vector2Int> FindAll(char symbol)
        {
            var result = new List<Vector2Int>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == symbol) result.Add(new Vector2Int(x, y));
            return result;
        }

        public bool TryFind(char symbol, out Vector2Int cell)
        {
            var all = FindAll(symbol);
            cell = all.Count > 0 ? all[0] : Vector2Int.zero;
            return all.Count > 0;
        }
    }
}
