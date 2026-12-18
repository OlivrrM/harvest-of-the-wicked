using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>
/// Bounded A* over the tile grid for NPCs (8-connected, no corner cutting). Pests may plan through
/// player-placed doors: when the next step is a door they stop and break it down.
/// </summary>
public sealed class Pathfinder
{
    static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] Dz = { 0, 0, 1, -1, 1, -1, 1, -1 };
    static readonly float[] Cost = { 1f, 1f, 1f, 1f, 1.4142f, 1.4142f, 1.4142f, 1.4142f };

    readonly TileMap _map;
    readonly int[] _stamp;
    readonly int[] _parent;
    readonly float[] _g;
    readonly bool[] _closed;
    readonly PriorityQueue<int, float> _open = new();
    readonly List<int> _touched = new();
    int _gen;

    public Pathfinder(TileMap map)
    {
        _map = map;
        int n = map.Width * map.Height;
        _stamp = new int[n];
        _parent = new int[n];
        _g = new float[n];
        _closed = new bool[n];
    }

    bool Passable(int x, int z, int faction, bool doors)
    {
        if (!_map.BlocksMovement(x, z, faction)) return true;
        return doors && _map.BlockAt(x, z) == BlockType.Door && TileMap.IsPlayerPlaced(_map.DataAt(x, z));
    }

    /// <summary>Fills 'path' with tile indices from the first step to the goal. Returns false when no path was found.</summary>
    public bool Find(int sx, int sz, int tx, int tz, int faction, bool throughDoors, int maxNodes, List<int> path)
    {
        path.Clear();
        if (!_map.InBounds(sx, sz) || !_map.InBounds(tx, tz)) return false;
        if (sx == tx && sz == tz) return true;
        if (!Passable(tx, tz, faction, throughDoors)) return false;
        _gen++;
        if (_gen == int.MaxValue)
        {
            Array.Clear(_stamp);
            _gen = 1;
        }
        _open.Clear();
        foreach (int t in _touched) _closed[t] = false;
        _touched.Clear();

        int w = _map.Width;
        int start = sz * w + sx, goal = tz * w + tx;
        _stamp[start] = _gen;
        _g[start] = 0f;
        _parent[start] = -1;
        _open.Enqueue(start, Heuristic(sx, sz, tx, tz));
        int expanded = 0;
        while (_open.Count > 0)
        {
            int cur = _open.Dequeue();
            if (_closed[cur]) continue;
            _closed[cur] = true;
            _touched.Add(cur);
            if (cur == goal) break;
            if (++expanded > maxNodes) return false;
            int cx = cur % w, cz = cur / w;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + Dx[k], nz = cz + Dz[k];
                if (!Passable(nx, nz, faction, throughDoors)) continue;
                if (k >= 4 && (!Passable(cx + Dx[k], cz, faction, throughDoors) || !Passable(cx, cz + Dz[k], faction, throughDoors))) continue;
                int ni = nz * w + nx;
                if (_stamp[ni] == _gen && _closed[ni]) continue;
                float step = Cost[k];
                if (throughDoors && _map.BlockAt(nx, nz) == BlockType.Door) step += 6f;
                float ng = _g[cur] + step;
                if (_stamp[ni] == _gen && ng >= _g[ni]) continue;
                _stamp[ni] = _gen;
                _g[ni] = ng;
                _parent[ni] = cur;
                _open.Enqueue(ni, ng + Heuristic(nx, nz, tx, tz));
            }
        }
        if (_stamp[goal] != _gen || !_closed[goal]) return false;
        for (int i = goal; i != start && i >= 0; i = _parent[i]) path.Add(i);
        path.Reverse();
        return true;
    }

    static float Heuristic(int x, int z, int tx, int tz)
    {
        int dx = Math.Abs(x - tx), dz = Math.Abs(z - tz);
        return Math.Max(dx, dz) + 0.4142f * Math.Min(dx, dz);
    }
}
