using System;
using System.Collections.Generic;

namespace HotW.Shared
{
    /// <summary>
    /// Decides whether a tile is inside a fully enclosed space (a player built house, a building interior...).
    /// When it is, the client blanks out everything outside. Flood fills over non-enclosing tiles using
    /// 4-connectivity (entities can never squeeze through diagonal gaps either).
    /// </summary>
    public sealed class EnclosureSolver
    {
        static readonly int[] Dx = { 1, -1, 0, 0 };
        static readonly int[] Dz = { 0, 0, 1, -1 };

        int[] _stamp;
        int _generation;
        readonly List<int> _queue = new List<int>();

        /// <summary>Tiles inside the enclosed space (valid after Solve returned true).</summary>
        public readonly List<int> Inside = new List<int>();

        public bool Solve(TileMap map, int sx, int sz, int maxTiles)
        {
            Inside.Clear();
            if (!map.InBounds(sx, sz)) return false;
            if (map.Encloses(sx, sz)) return false;
            int size = map.Width * map.Height;
            if (_stamp == null || _stamp.Length != size)
            {
                _stamp = new int[size];
                _generation = 0;
            }
            _generation++;
            if (_generation == int.MaxValue)
            {
                Array.Clear(_stamp, 0, _stamp.Length);
                _generation = 1;
            }
            int gen = _generation;
            _queue.Clear();
            int start = map.Index(sx, sz);
            _stamp[start] = gen;
            _queue.Add(start);
            int head = 0;
            while (head < _queue.Count)
            {
                int i = _queue[head++];
                Inside.Add(i);
                if (Inside.Count > maxTiles) return false;
                int x = i % map.Width, z = i / map.Width;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + Dx[k], nz = z + Dz[k];
                    if (!map.InBounds(nx, nz)) return false;
                    if (!map.IsLoadedAt(nx, nz)) return false;
                    int ni = nz * map.Width + nx;
                    if (_stamp[ni] == gen) continue;
                    if (map.Encloses(nx, nz)) continue;
                    _stamp[ni] = gen;
                    _queue.Add(ni);
                }
            }
            return true;
        }
    }
}
