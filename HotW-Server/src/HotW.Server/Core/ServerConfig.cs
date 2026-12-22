using System.Text.Json;
using System.Text.Json.Serialization;

namespace HotW.Server.Core;

/// <summary>server.json. Created with defaults on first run; edit it and restart to change settings.</summary>
public sealed class ServerConfig
{
    public string ServerName { get; set; } = "Harvest of the Wicked";
    public string Motd { get; set; } = "Welcome to Harvest of the Wicked. Stay near the light at night.";
    public string BindAddress { get; set; } = "0.0.0.0";
    public int TcpPort { get; set; } = 7777;
    public bool EnableWebSocket { get; set; } = true;
    public int WebSocketPort { get; set; } = 7778;
    public string DataDirectory { get; set; } = "data";
    public string LogDirectory { get; set; } = "logs";
    public int MaxConnections { get; set; } = 2000;
    public int MaxConnectionsPerIp { get; set; } = 10;
    /// <summary>Failed logins allowed from one IP address in 10 minutes before further attempts are refused.</summary>
    public int LoginFailuresPerIp { get; set; } = 10;
    /// <summary>
    /// Reverse proxies (for example nginx terminating wss:// for WebGL players). WebSocket connections from these
    /// addresses are attributed to the client address in their X-Forwarded-For / X-Real-IP header instead.
    /// </summary>
    public List<string> TrustedProxies { get; set; } = new() { "127.0.0.1", "::1" };
    public int AutosaveSeconds { get; set; } = 60;
    public bool AllowRegistration { get; set; } = true;
    /// <summary>Handy for development servers: the very first account registered becomes an admin.</summary>
    public bool FirstAccountIsAdmin { get; set; } = true;
    public List<string> AdminUsernames { get; set; } = new();
    public int PasswordHashIterations { get; set; } = 100_000;
    public List<InstanceConfig> Instances { get; set; } = new();
    public GameplayConfig Gameplay { get; set; } = new();

    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static ServerConfig LoadOrCreate(string path)
    {
        ServerConfig cfg;
        if (File.Exists(path))
        {
            cfg = JsonSerializer.Deserialize<ServerConfig>(File.ReadAllText(path), Options) ?? new ServerConfig();
        }
        else
        {
            cfg = new ServerConfig();
        }
        if (cfg.Instances.Count == 0)
        {
            cfg.Instances.Add(new InstanceConfig
            {
                Id = 1,
                Name = "Ashfall Vale",
                Description = "The first realm. Five peoples, one gloomy valley and the Hollow festering at its heart.",
                Seed = 0
            });
            cfg.Instances.Add(new InstanceConfig
            {
                Id = 2,
                Name = "Gravemoor",
                Description = "A second realm for those who prefer a different political climate.",
                Seed = 0
            });
        }
        if (!File.Exists(path))
        {
            File.WriteAllText(path, JsonSerializer.Serialize(cfg, Options));
        }
        return cfg;
    }
}

public sealed class InstanceConfig
{
    public int Id { get; set; }
    public string Name { get; set; } = "Instance";
    public string Description { get; set; } = "";
    /// <summary>World seed. 0 picks a random seed the first time the instance is created (it is then saved).</summary>
    public uint Seed { get; set; }
    /// <summary>Width and height of the playable world in tiles.</summary>
    public int WorldSize { get; set; } = 512;
}

public sealed class GameplayConfig
{
    /// <summary>
    /// Surround each faction base with a wall and gates. Off by default (bases are open). Changing it changes the
    /// generated world, so saved terrain edits are discarded the next time an instance loads.
    /// </summary>
    public bool BaseWalls { get; set; } = false;

    /// <summary>
    /// Generate all five faction biomes, their bases and the Hollow's blight and lair. Off for now, until they have
    /// their own art: the whole map is West Wood, with only The Wicked's neighbourhood (in the middle), and every
    /// faction's characters start there. Ruins and abandoned houses still appear. Changing it changes the generated
    /// world, so saved terrain edits are discarded the next time an instance loads.
    /// </summary>
    public bool OtherBiomes { get; set; } = false;

    public float DayLengthSeconds { get; set; } = 720f;
    public float NightLengthSeconds { get; set; } = 480f;
    public float FullMoonChance { get; set; } = 0.2f;

    public int PestsPerPlayerDay { get; set; } = 3;
    public int PestsPerPlayerNight { get; set; } = 9;
    public int PestsPerPlayerFullMoon { get; set; } = 15;
    public int MaxPestsPerInstance { get; set; } = 600;

    /// <summary>
    /// Pests never spawn within this many tiles of a faction base, and never chase anyone into one: standing in your
    /// own base is safe unless other players attack it.
    /// </summary>
    public float PestBaseBuffer { get; set; } = 12f;
    /// <summary>The same for the dangerous full-moon creatures, which keep much further back.</summary>
    public float MoonPestBaseBuffer { get; set; } = 36f;

    /// <summary>
    /// Spawn the playable factions' people: guards, riflemen, mystics, vendors and any faction boss. Off for now,
    /// until they have their own art; pests, the Hollow and supply caches are not affected, and an admin's /spawn
    /// still works. While it is off no faction loses population to respawns.
    /// </summary>
    public bool FactionNpcs { get; set; } = false;

    /// <summary>
    /// The enemy creatures that may spawn: pests (by day, by night and under the full moon) and the Hollow's
    /// creatures, each by its name or sprite key, for example "Thicket Rat" or "rat_b1". Empty for now, so no
    /// enemies spawn at all; add each one here once it has its own art. Names that match nothing are logged at
    /// start-up. An admin's /spawn still spawns any creature, listed or not.
    /// </summary>
    public List<string> Creatures { get; set; } = new();

    public int FactionPopulationMax { get; set; } = 80;
    /// <summary>Seconds per point of population while the faction is under attack by players of other factions.</summary>
    public float PopulationRegenSeconds { get; set; } = 120f;
    /// <summary>Seconds per point of population once the faction has been left in peace for PopulationPeaceSeconds.</summary>
    public float PeacefulPopulationRegenSeconds { get; set; } = 30f;
    public float PopulationPeaceSeconds { get; set; } = 120f;
    public float GuardRespawnSeconds { get; set; } = 90f;
    public float VendorRespawnSeconds { get; set; } = 180f;
    public float BossRespawnSeconds { get; set; } = 900f;
    public int BossPopulationCost { get; set; } = 10;
    public float HollowRespawnSeconds { get; set; } = 60f;

    public float TreeRegrowSeconds { get; set; } = 600f;
    public float LootBagLifetimeSeconds { get; set; } = 180f;
    public float CivilianDelaySeconds { get; set; } = 300f;
    public float BuildingRepairDelaySeconds { get; set; } = 180f;
    public float BuildingRebuildSeconds { get; set; } = 1200f;

    /// <summary>When a dead character comes back around the rotation it loses this fraction of its levels.</summary>
    public float DeathLevelLossFraction { get; set; } = 0.5f;
    public bool DeathDropsInventory { get; set; } = true;

    public int RepLossPerKill { get; set; } = 25;
    public int RepLossPerBossKill { get; set; } = 150;
    public int RepGainForKillingEnemiesOfEnemy { get; set; } = 8;
}
