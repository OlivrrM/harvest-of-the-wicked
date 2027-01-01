using HotW.Server.Data;
using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>Anything that lives in an instance: players, NPCs, bosses, pests and loot bags.</summary>
public abstract class ServerEntity
{
    public int Id;
    public ushort TypeId;
    public EntityTypeDef Def;
    public EntityKind Kind;
    public int Faction;
    public string Name = "";
    public int Level;
    public int Hp, MaxHp;
    public float Radius = 0.35f;
    public PlayerSimState Sim;
    public readonly SimContext Ctx = new();
    public float SlowTimer;
    public bool Alive = true;
    public bool Removed;
    /// <summary>Building id while inside an interior room, -1 in the open world. Entities only see their own space.</summary>
    public int Space = -1;
    public long CellKey = long.MinValue;
    public double LastDamagedAt = -1000;
    public double LastAttackAt = -1000;
    public byte SpawnFlags;
    public readonly List<SimEvent> Events = new();
    public MeleeSwing Swing;
    public readonly HashSet<int> DashHits = new();
    public bool GodMode;
    public int LastDashedBy;
    public double LastDashedAt;
    /// <summary>Stuns taken recently; each one lasts half as long as the one before.</summary>
    public int StunCount;
    public double LastStunAt = -1000;
    /// <summary>Damage multiplier (NPCs that spawned above their usual level hit harder).</summary>
    public float DamageMult = 1f;

    public float X { get => Sim.X; set => Sim.X = value; }
    public float Z { get => Sim.Z; set => Sim.Z = value; }

    public virtual bool IsPlayer => false;
    public virtual bool IsCivilian => false;
    public bool InFlight => this is NpcEntity { Airborne: true, Windup.Action: EntityActionType.MeleeWindup };
    public bool Invulnerable => InFlight || GodMode || (Def != null && Def.Invulnerable);
    public bool Targetable => Alive && !Removed && Kind != EntityKind.LootBag;
    public WeaponType WeaponKind => Ctx.Weapon != null ? Ctx.Weapon.Weapon : WeaponType.None;
    public byte Anim => EntityAnim.Pack(Sim.Flags, WeaponKind, IsCivilian);

    public byte HpByte => MaxHp <= 0 ? (byte)0 : (byte)Math.Clamp((int)Math.Ceiling(Hp * 255.0 / MaxHp), 0, 255);
}

public sealed class PlayerEntity : ServerEntity
{
    public long ResetRequestedAt;
    public Session Session;
    public CharacterRecord Character;
    public RosterRecord Roster;
    /// <summary>Every inventory slot: equipment, containers and items (see InventoryLayout).</summary>
    public readonly ItemStack[] Inv = new ItemStack[InventoryLayout.Total];
    /// <summary>Stats before equipment (level, proficiency, earned Lifeblood), indexed by StatId.</summary>
    public readonly int[] BaseStats = new int[StatId.Count];
    /// <summary>The part of each stat that comes from equipment.</summary>
    public readonly int[] GearStats = new int[StatId.Count];
    /// <summary>Total stats. Kept up to date by Instance.RecalcStats.</summary>
    public readonly int[] Stats = new int[StatId.Count];
    public readonly Queue<PlayerInput> Inputs = new();
    public uint LastInputSeq;
    public byte TeleportSeq;
    public byte CivState;
    public float CivTimer;
    public readonly HashSet<int> Known = new();
    public readonly HashSet<int> SentChunks = new();
    public DialogState Dialog;
    public ArcadeSession Game;
    public bool StatsDirty = true, InventoryDirty = true;
    public int PendingDollars;
    public double RegenAccumulator;
    public double NextStuckAllowed;
    public double NextChatAt;
    public double LastPlaceAt;
    public int ChunkScanCursor;
    public double AbilityReadyAt;
    public byte LastAbility;
    public double VanishUntil;
    public float DetectionRadius;
    /// <summary>Armour and weapon others last saw (a change is broadcast as an EntityLook).</summary>
    public ushort LookArmour, LookWeapon;

    public override bool IsPlayer => true;
    public override bool IsCivilian => CivState == CivilianState.Civilian;

    public ref ItemStack WeaponStack => ref Inv[InventoryLayout.Weapon];
    public int Lifeblood => Stats[StatId.Lifeblood];

    public int StatFor(WeaponType t)
    {
        int s = StatId.ForWeapon(t);
        return s >= 0 ? Stats[s] : 0;
    }

    public ItemDef Equipped(int slot) => Inv[slot].IsEmpty ? null : Inv[slot].Def;
    public ushort ArmourId => Inv[InventoryLayout.Armour].IsEmpty ? (ushort)0 : Inv[InventoryLayout.Armour].Id;

    public ItemStack GetSlot(int slot) => InventoryLayout.IsValid(slot) ? Inv[slot] : new ItemStack();

    public void SetSlot(int slot, ItemStack s)
    {
        if (s.Count == 0) s = new ItemStack();
        if (InventoryLayout.IsValid(slot)) Inv[slot] = s;
        InventoryDirty = true;
    }
}

public enum AiState { Idle, Chase, Return }

public sealed class NpcEntity : ServerEntity
{
    public SpawnPoint Spawn;
    public float HomeX, HomeZ;
    public AiState State;
    public LarvaPose Body;
    public int[] LinkDamage;
    public double CounterbiteUntil;
    public int TargetId;
    public int PendingAlert;
    public double NextAlert;
    public double NextThink;
    public double FearUntil, BlindUntil, RerollMoveAt, RerollAimAt;
    public float PanicX, PanicZ, BlindAim;
    public PlayerInput Input;
    public float WanderX, WanderZ;
    public bool CarryingScrap, UsingMachine;
    public double AtMachineUntil;
    public int DisplayX, DisplayZ, LastGesture;
    public bool HasWander;
    public double NextWander;
    public double ErrandUntil, FleeUntil;
    public int LastPorch = -1;
    public bool ApproachingDoor;
    public double LeaveAt, NextVisit;
    public bool WantsCast;
    public double NextAttackDecision;
    public bool StepLeft, Airborne, DoublePeck;
    public double FollowUntil;
    public float FollowAim;
    public double SpecialReadyAt, RecoveryUntil, AdvanceReadyAt;
    public int ObservedTarget;
    public double ObservedAt, TrackingSince, ChaseStarted;
    public float ObservedX, ObservedZ, LeadX, LeadZ;
    public EntityActionMsg Windup;
    public byte WindupAttack;
    public int SpecialCount;
    public int Magazine;
    /// <summary>Who attacked this NPC and when (it fights back even against factions it does not hate).</summary>
    public readonly Dictionary<int, double> Aggro = new();
    /// <summary>Players who damaged it; each one earns the kill XP.</summary>
    public readonly HashSet<int> Taggers = new();
    public readonly List<int> Path = new();
    public int PathIndex;
    public double NextPathAt;
    public int PathGoalX = int.MinValue, PathGoalZ = int.MinValue;
    public float ProgressX, ProgressZ;
    public double ProgressCheckAt;
    public double FarSince = -1;
    public bool Asleep;
    public float AimError;
    /// <summary>When it gave up the chase and started back home.</summary>
    public double ReturnStartedAt;
    /// <summary>Fractional hit points regenerated but not yet applied.</summary>
    public float RegenCarry;

    public bool IsPest => Kind == EntityKind.Pest;
    public bool IsStatic => Def.Static;
}

public sealed class LootBagEntity : ServerEntity
{
    public bool Reward;
    public string ReservedFor;
    public readonly List<ItemStack> Items = new();
    public double ExpireAt;
    /// <summary>Faction that may not loot this bag (a boss's own faction never gets its rewards).</summary>
    public int ForbiddenFaction;
    public SpawnPoint Spawn;
}

public sealed class ServerProjectile
{
    public int Id;
    public int OwnerId;
    public int OwnerFaction;
    public bool OwnerIsPlayer;
    public byte Kind;
    public ushort ShotSeq;
    public ProjectileState State;
    public float Radius;
    public int BaseDamage;
    public int Lethality;
    public bool Slows;
    public WeaponType Weapon;
    /// <summary>Firearms: light, medium or heavy (decides how much flight distance adds to damage).</summary>
    public AmmoType GunClass;
    public int Space;
    public readonly List<PathSegment> Segments = new();
    public readonly List<WallImpact> Impacts = new();
}

public sealed class MeleeSwing
{
    public float Aim;
    public float Elapsed;
    public float Duration;
    public float OriginX, OriginZ;
    public float Range;
    public MeleeStyle Style;
    public ItemDef Weapon;
    /// <summary>A pistol whip: next to no damage, but it stuns.</summary>
    public bool Whip, Backhand;
    public float PointerRange;
    public int Trunk = -1;
    public int Lethality;
    public readonly HashSet<int> Hit = new();
    public readonly HashSet<int> HitTiles = new();
    /// <summary>Buildings already struck by this swing: a blade hits a building once, however many of its walls it sweeps.</summary>
    public readonly HashSet<int> HitBuildings = new();
}

public sealed class DialogState
{
    public bool AtCan;
    public Action InventoryChanged;
    public Action<int,int> Target;
    public int Revision;
    public int EntityId;
    public readonly List<Action> Handlers = new();
}
