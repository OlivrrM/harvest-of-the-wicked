namespace HotW.Server.Game;

/// <summary>Uniform grid over the plane for fast "who is near here" queries.</summary>
public sealed class SpatialGrid
{
    const float CellSize = 8f;
    readonly Dictionary<long, List<ServerEntity>> _cells = new();

    static long Key(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
    static int Cell(float v) => (int)MathF.Floor(v / CellSize);

    public void Insert(ServerEntity e)
    {
        e.CellKey = Key(Cell(e.X), Cell(e.Z));
        if (!_cells.TryGetValue(e.CellKey, out List<ServerEntity> list))
        {
            list = new List<ServerEntity>();
            _cells[e.CellKey] = list;
        }
        list.Add(e);
    }

    public void Remove(ServerEntity e)
    {
        if (e.CellKey == long.MinValue) return;
        if (_cells.TryGetValue(e.CellKey, out List<ServerEntity> list))
        {
            list.Remove(e);
            if (list.Count == 0) _cells.Remove(e.CellKey);
        }
        e.CellKey = long.MinValue;
    }

    public void Update(ServerEntity e)
    {
        long k = Key(Cell(e.X), Cell(e.Z));
        if (k == e.CellKey) return;
        Remove(e);
        Insert(e);
    }

    /// <summary>Adds every entity whose centre is within r of (x, z) to results (results is not cleared).</summary>
    public void Query(float x, float z, float r, List<ServerEntity> results)
    {
        int cx0 = Cell(x - r), cx1 = Cell(x + r), cz0 = Cell(z - r), cz1 = Cell(z + r);
        float r2 = r * r;
        for (int cz = cz0; cz <= cz1; cz++)
        {
            for (int cx = cx0; cx <= cx1; cx++)
            {
                if (!_cells.TryGetValue(Key(cx, cz), out List<ServerEntity> list)) continue;
                for (int i = 0; i < list.Count; i++)
                {
                    ServerEntity e = list[i];
                    float dx = e.X - x, dz = e.Z - z;
                    if (dx * dx + dz * dz <= r2) results.Add(e);
                }
            }
        }
    }
}
