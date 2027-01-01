using System;

namespace HotW.Shared
{
    public static class Protocol
    {
        /// <summary>
        /// Bump whenever the wire format changes; mismatched clients are refused.
        /// 5: block 23 (RuinWall), which older clients cannot draw.
        /// 6: smaller block hitboxes (BlockDef.Half); older clients would predict movement differently.
        /// 7: thinner tree trunks (0.3 tiles), for the same reason.
        /// 8: hedges (bushes) no longer block walkers.
        /// 9: FactionStateMsg carries each faction's standing and total buildings.
        /// 10: village scenery blocks (well, campfire, fence, barn, shack, sedge, bin bag) and the saw bench interact (target -1).
        /// 11: BuildingInfo carries a house style (shaped footprints); lawn ground, kerbside props, parked cars and
        ///     chain-link fences, whose hitboxes may lie off the tile's middle.
        /// 12: cars are two tiles wide and three long, the hitboxes of their -x column leaning the other way
        ///     (Scenery.LeftColumnBit).
        /// 13: a car's anchor may carry Scenery.SecondModelBit (the same bit), so only part tiles lean (LeftColumn).
        /// 14: water can be waded through at half speed (TileMap.Wading), and kerbside props block with smaller
        ///     boxes; older clients would predict movement differently.
        /// 15: stray dogs (entity 16, bite 113) and the reversed player melee sweep.
        /// 16: equipped weapon on spawn and equipment changes, for weapon-specific animations.
        /// 17: West Wood residents and Peons (entity types 17 to 21).
        /// 18: Resident firearms, with dedicated weapon IDs and firing poses.
        /// 19: Cartridge items and console state in inventories and dialogs.
        /// 20: Cube Fall cartridge in inventory, loot and console slots.
        /// 21: Console seed, Cube Fall navigation and the outdoor cube.
        /// 22: Cube Fall service platform, room links and doorway collision.
        /// 23: Shared facility obstacle footprints and pursuit collision.
        /// 24: Service entrance direction and full door collision.
        /// 25: Progressive facility dimensions and route generation in the shared replay.
        /// 26: Reduced capture radius on the last Cube Fall facility floor.
        /// 27: Ability gear replaces hats. PlayerState carries the last cast for cooldown display.
        /// 28: Nine stats, revised movement and attack timing. MeleeSwing carries the effective cooldown.
        /// 29: Timed reloads, hit reactions and world-space enemy attack warnings.
        /// 30: NPC spawns can carry an individual collision radius and sprite scale.
        /// 31: Tier 0 starter equipment and revised melee dash and charged orb prediction.
        /// 32: Maggot type, toxic spit projectile and direction-locked Spit warning.
        /// 33: Spit carries one fixed landing site and time to impact.
        /// 34: Smaller Toxic Spit hit radius and matching ground warning.
        /// 35: Shorter Toxic Spit wind-up keeps the visual launch in sync with impact.
        /// 36: NPC melee wind-ups carry the committed attack origin and heading.
        /// 37: Predicted backhand weapon and return swing action.
        /// 38: Control statuses and positioned Blind volley.
        /// 40: Primary pointer distance, harvest and sawmill events, timber loot.
        /// 39: Loot source, item stacks and revision-checked dialog choices.
        /// 41: Jaw Collection status and ground drop acknowledgement.
        /// 42: Speaker, offer icons, conversation revisions and predicted tree chops.
        /// 43: Cartridge offers and revisions in console dialogs.
        /// 44: Flush plank collision faces shared by prediction and the server.
        /// 45: Account storage pages, the Hoarder and solid stockpiles.
        /// 46: Scrunched can interaction, hoard collision and live bank pack.
        /// 47: The current biome in PlayerState for wilderness music.
        /// 48: Washed Larvae body snapshots, hit locations and three-way spit.
        /// 52: Shop floor collision, roadside signs and approach to the Maw.
        /// 51: Delayed pawn lots, metered poles, feed strength and worksite fixtures.
        /// 50: Market, grid installations, bank drag targets and new residents.
        /// 49: Forestry progress and admin Wicked respawn request.
        /// </summary>
        public const int Version = 53;
        public const string GameVersion = "0.3.0";
        public const int DefaultTcpPort = 7777;
        public const int DefaultWebSocketPort = 7778;
        public const int TickRate = 30;
        public const float TickDt = 1f / 30f;
        public const int MaxFrameSize = 1 << 20;
        /// <summary>Inventory slot of the weapon (see InventoryLayout for every slot).</summary>
        public const byte SlotWeapon = InventoryLayout.Weapon;
        /// <summary>InventoryMove destination that drops the item on the ground.</summary>
        public const byte SlotDrop = InventoryLayout.Drop;
        public const int MaxChatLength = 200;
        public const int MaxNameLength = 16;
    }

    /// <summary>Client to server message ids.</summary>
    public static class C2S
    {
        public const byte Hello = 1;
        public const byte Register = 2;
        public const byte Login = 3;
        public const byte ListInstances = 4;
        public const byte JoinInstance = 5;
        public const byte CreateCharacter = 6;
        public const byte EnterWorld = 7;
        public const byte LeaveWorld = 8;
        public const byte Input = 9;
        public const byte Interact = 10;
        public const byte InventoryMove = 11;
        public const byte PlaceBlock = 12;
        public const byte Chat = 13;
        public const byte Ping = 14;
        public const byte DialogChoice = 15;
        public const byte Logout = 16;
        public const byte TransferCharacter = 17;
        public const byte UseAbility = 18;
        public const byte Cartridge = 19;
    }

    /// <summary>Server to client message ids.</summary>
    public static class S2C
    {
        public const byte HelloAck = 101;
        public const byte AuthResult = 102;
        public const byte InstanceList = 103;
        public const byte Roster = 104;
        public const byte Error = 105;
        public const byte WorldInit = 106;
        public const byte Chunk = 107;
        public const byte TileChanges = 108;
        public const byte EntitySpawn = 109;
        public const byte EntityDespawn = 110;
        public const byte EntityUpdates = 111;
        public const byte PlayerState = 112;
        public const byte Stats = 113;
        public const byte Inventory = 114;
        public const byte ProjectileSpawn = 115;
        public const byte ProjectileEnd = 116;
        public const byte EntityAction = 117;
        public const byte Damage = 118;
        public const byte TimeSync = 119;
        public const byte Chat = 120;
        public const byte Notice = 121;
        public const byte Died = 122;
        public const byte Pong = 123;
        public const byte Dialog = 124;
        public const byte Reputation = 125;
        public const byte BuildingState = 126;
        public const byte FactionState = 127;
        public const byte Kicked = 128;
        public const byte EntityLook = 129;
        public const byte Escape = 130;
    }

    public static class ClientPlatform
    {
        public const byte Unknown = 0, Windows = 1, Mac = 2, Linux = 3, Android = 4, IOS = 5, WebGL = 6, Xbox360 = 7, PS3 = 8, Bot = 9;
    }

    /// <summary>Packed animation byte sent with entity updates.</summary>
    public static class EntityAnim
    {
        public const byte Moving = 1;
        public const byte Aiming = 2;
        public const byte Casting = 4;
        public const byte Dashing = 8;
        public const byte Civilian = 16;
        public const byte Stunned = 128;
        const int WeaponShift = 5;

        public static byte Pack(byte simFlags, WeaponType weapon, bool civilian)
        {
            byte a = (byte)(simFlags & 15);
            if (civilian) a |= Civilian;
            if ((simFlags & PlayerSimState.FlagStunned) != 0) a |= Stunned;
            a |= (byte)(((int)weapon & 3) << WeaponShift);
            return a;
        }

        public static WeaponType Weapon(byte anim) { return (WeaponType)((anim >> WeaponShift) & 3); }
        public static bool Has(byte anim, byte flag) { return (anim & flag) != 0; }
    }

    public static class EntityActionType
    {
        public const byte Backhand = 20, Harvest = 25, Mill = 26, GroundDrop = 27;
        public const byte Detected = 28, Feed=29, Shock=30, Arrange=31, Cashpoint=32;
        public const byte MeleeSwing = 1;
        public const byte Fire = 2;
        public const byte OrbBolt = 3;
        public const byte CastRelease = 4;
        public const byte DashStart = 5;
        public const byte DashEnd = 6;
        public const byte LevelUp = 7;
        public const byte PistolWhip = 8;
        public const byte FearWave = 9; // Param = radius
        // Status actions carry remaining seconds, zero cancels early.
        public const byte Vanished = 21, Feared = 22, Blinded = 23, BlindVolley = 24;
        public const byte Stunned = 10;
        public const byte Reload = 11;
        public const byte Lunge = 12, Throw = 13, Volley = 14, Shove = 15, Pulse = 16, Interrupt = 17, Spit = 18, MeleeWindup = 19;
    }

    public static class DamageFlags
    {
        public const byte Killed = 1;
        public const byte Dash = 2;
        public const byte Ricochet = 4;
        public const byte Environment = 8;
        public const byte Stun = 16;
        public const byte Heal = 32;
        public const byte Periodic = 64;
        public const byte Electric = 128;
    }

    public static class DespawnReason
    {
        public const byte OutOfRange = 0;
        public const byte Died = 1;
        public const byte Removed = 2;
    }

    public static class NoticeKind
    {
        public const byte Info = 0;
        public const byte Warning = 1;
        public const byte Error = 2;
        public const byte Achievement = 3;
        public const byte Broadcast = 4;
    }

    public static class ChatChannel
    {
        public const byte Instance = 0;
        public const byte Faction = 1;
        public const byte System = 2;
        public const byte Whisper = 3;
    }

    public static class SpawnFlags
    {
        public const byte Boss = 1;
        public const byte Interactable = 2;
        public const byte CustomSize = 4;
    }

    public static class ProjectileEndReason
    {
        public const byte Expired = 0;
        public const byte HitWall = 1;
        public const byte HitEntity = 2;
    }

    public static class CivilianState
    {
        public const byte Armed = 0;
        public const byte Disarming = 1;
        public const byte Civilian = 2;
    }

    public abstract class Message
    {
        public abstract byte Type { get; }
        public abstract void Write(PacketWriter w);
        public abstract void Read(PacketReader r);

        /// <summary>Appends this message to the writer as one length-prefixed frame.</summary>
        public void WriteFramed(PacketWriter w)
        {
            int pos = w.BeginFrame();
            w.WriteByte(Type);
            Write(w);
            w.EndFrame(pos);
        }
    }
}
