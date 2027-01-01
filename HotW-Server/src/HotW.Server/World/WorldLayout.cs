using HotW.Shared;

namespace HotW.Server.World;

public static class Noise
{
    static float Lattice(uint seed, int x, int z) => MathUtil.Hash01(seed, x, z);

    public static float Value(uint seed, float x, float z)
    {
        int x0 = (int)MathF.Floor(x), z0 = (int)MathF.Floor(z);
        float fx = x - x0, fz = z - z0;
        float u = fx * fx * (3f - 2f * fx);
        float v = fz * fz * (3f - 2f * fz);
        float a = Lattice(seed, x0, z0);
        float b = Lattice(seed, x0 + 1, z0);
        float c = Lattice(seed, x0, z0 + 1);
        float d = Lattice(seed, x0 + 1, z0 + 1);
        float top = a + (b - a) * u;
        float bottom = c + (d - c) * u;
        return top + (bottom - top) * v;
    }

    public static float Fbm(uint seed, float x, float z, int octaves)
    {
        float sum = 0f, amp = 0.5f, norm = 0f, freq = 1f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Value(seed + (uint)i * 1013u, x * freq, z * freq) * amp;
            norm += amp;
            amp *= 0.5f;
            freq *= 2f;
        }
        return sum / norm;
    }
}

public enum SpawnCategory { Guard, Vendor, Boss, Hollow, HollowBoss, Cache, StrayDog, Resident }

/// <summary>Where generated NPCs live. Faction spawn points draw from the faction's population when they respawn.</summary>
public sealed class SpawnPoint
{
    public int Index;
    public ushort Type;
    public int Faction;
    public float X, Z;
    public float WanderRadius = 3f;
    public SpawnCategory Category;
    public int BuildingId = -1;

    public bool IsBoss => Category == SpawnCategory.Boss || Category == SpawnCategory.HollowBoss;
    /// <summary>Playable factions pay for every respawn from a population pool; when it runs dry they can be wiped out.</summary>
    public bool UsesPopulation => Faction >= FactionId.FirstPlayable && Faction <= FactionId.LastPlayable;

    // Runtime
    public int EntityId;
    public double RespawnAt;
}

public sealed class WorldLayout
{
    public int Size;
    public int MainWidth;
    public readonly List<BuildingInfo> Buildings = new();
    public readonly List<ZoneInfo> Zones = new();
    public readonly List<SpawnPoint> Spawns = new();
    public readonly float[] PlayerSpawnX = new float[FactionId.Count];
    public readonly float[] PlayerSpawnZ = new float[FactionId.Count];
    public byte[] Biome;
    public readonly Dictionary<int, BuildingInfo> TileToBuilding = new();
    /// <summary>Floor points beside the beds of each medic building, by building id: revived characters wake on one.</summary>
    public readonly Dictionary<int, List<(float X, float Z)>> WakeSpots = new();

    /// <summary>The faction's medic building (where its revived characters wake up), or null.</summary>
    public BuildingInfo MedicOf(int faction)
    {
        foreach (BuildingInfo b in Buildings)
            if (b.Kind == BuildingKind.Medic && b.Faction == faction) return b;
        return null;
    }

    public int BiomeAt(int x, int z)
    {
        if (x < 0 || z < 0 || x >= Size || z >= Size) return FactionId.None;
        return Biome[z * Size + x];
    }

    public BuildingInfo InteriorAt(int x, int z)
    {
        if (x < MainWidth) return null;
        foreach (BuildingInfo b in Buildings)
            if (b.InteriorContains(x, z)) return b;
        return null;
    }

    public BuildingInfo BuildingById(int id)
    {
        foreach (BuildingInfo b in Buildings)
            if (b.Id == id) return b;
        return null;
    }

    public ZoneInfo ZoneAt(int x, int z) => ZoneInfo.Find(Zones, x, z);
}
