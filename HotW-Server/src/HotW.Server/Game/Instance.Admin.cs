using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>Hooks used by admin commands and tests.</summary>
public sealed partial class Instance
{
    public void AdminTeleport(PlayerEntity p, float x, float z)
    {
        x = Math.Clamp(x, 0.5f, Map.Width - 0.5f);
        z = Math.Clamp(z, 0.5f, Map.Height - 0.5f);
        Teleport(p, x, z);
    }

    /// <summary>Puts a placeable item's block on a world tile, owned by the admin's faction, skipping the build rules.</summary>
    public bool AdminPlace(PlayerEntity p, ItemDef d, int x, int z)
    {
        if (d == null || d.PlacesBlock == BlockType.None || !Map.InBounds(x, z) || x >= Layout.MainWidth || p.Space >= 0) return false;
        SetTile(x, z, Map.GroundAt(x, z), d.PlacesBlock, (byte)(TileDefs.PlayerPlacedBit | (p.Faction & 7)));
        return true;
    }

    /// <summary>Admin: fells the nearest tree within 8 tiles as an axe would, leaving a stump that regrows.</summary>
    public bool AdminChop(PlayerEntity p)
    {
        if (p.Space >= 0) return false;
        int px = (int)MathF.Floor(p.X), pz = (int)MathF.Floor(p.Z);
        int bestX = 0, bestZ = 0, best = int.MaxValue;
        for (int dz = -8; dz <= 8; dz++)
        {
            for (int dx = -8; dx <= 8; dx++)
            {
                int x = px + dx, z = pz + dz;
                if (!Map.InBounds(x, z) || x >= Layout.MainWidth || Map.BlockAt(x, z) != BlockType.Tree) continue;
                int d = dx * dx + dz * dz;
                if (d >= best) continue;
                best = d;
                bestX = x;
                bestZ = z;
            }
        }
        if (best == int.MaxValue) return false;
        DamageTile(bestX, bestZ, p, 1000000, true);
        return true;
    }

    /// <summary>The building you are in, or the one whose door is nearest (within 40 tiles).</summary>
    public BuildingInfo AdminNearestBuilding(PlayerEntity p)
    {
        if (p.Space >= 0) return Layout.BuildingById(p.Space);
        BuildingInfo best = null;
        float bestD = 40f;
        foreach (BuildingInfo b in Layout.Buildings)
        {
            float d = Dist(p.X, p.Z, b.DoorX + 0.5f, b.DoorZ + 0.5f);
            if (d >= bestD) continue;
            bestD = d;
            best = b;
        }
        return best;
    }

    /// <summary>Sets a building's health (it burns below half); repairs wait as if it had just been hit.</summary>
    public void AdminSetBuildingHp(BuildingInfo b, float fraction)
    {
        if (b.Destroyed || b.MaxHp <= 0) return;
        b.Hp = Math.Clamp((int)MathF.Round(b.MaxHp * fraction), 1, b.MaxHp);
        _buildingLastHit[b.Id] = Time;
        _buildingDirty.Add(b.Id);
    }

    public void AdminKill(ServerEntity e, ServerEntity by)
    {
        if (!e.Alive || e.Removed) return;
        bool god = e.GodMode;
        e.GodMode = false;
        Damage(e, by, e.Hp + 100000, 0, WeaponType.None);
        e.GodMode = god;
    }

    public ServerEntity Nearest(ServerEntity from, float range, Func<ServerEntity, bool> filter)
    {
        QueryNear(from.X, from.Z, range, _query);
        ServerEntity best = null;
        float bestD = float.MaxValue;
        foreach (ServerEntity e in _query)
        {
            if (e.Space != from.Space || !filter(e)) continue;
            float d = Dist(from, e);
            if (d < bestD)
            {
                bestD = d;
                best = e;
            }
        }
        return best;
    }

    public void SetTime(double t)
    {
        Time = Math.Max(0, t);
        TimeSyncMsg m = new() { ServerTime = Time };
        foreach (PlayerEntity p in Players) p.Session.Send(m);
    }

    public void MarkRepDirty() => _repDirty = true;

    public int NpcCount => _npcs.Count;
    public int ProjectileCount => _projectiles.Count;
    public int FactionPopulation(int f) => (int)_factions[f].Population;
}
