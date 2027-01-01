using System;
using System.Collections.Generic;

namespace HotW.Shared
{
    public sealed class HelloAckMsg : Message
    {
        public bool Ok;
        public string ServerName;
        public string Motd;
        public string Text;
        public bool RegistrationOpen;

        public override byte Type { get { return S2C.HelloAck; } }

        public override void Write(PacketWriter w)
        {
            w.WriteBool(Ok);
            w.WriteString(ServerName);
            w.WriteString(Motd);
            w.WriteString(Text);
            w.WriteBool(RegistrationOpen);
        }

        public override void Read(PacketReader r)
        {
            Ok = r.ReadBool();
            ServerName = r.ReadString();
            Motd = r.ReadString();
            Text = r.ReadString();
            RegistrationOpen = r.ReadBool();
        }
    }

    public sealed class AuthResultMsg : Message
    {
        public bool Ok;
        public string Text;
        public string Username;
        public bool IsAdmin;

        public override byte Type { get { return S2C.AuthResult; } }

        public override void Write(PacketWriter w)
        {
            w.WriteBool(Ok);
            w.WriteString(Text);
            w.WriteString(Username);
            w.WriteBool(IsAdmin);
        }

        public override void Read(PacketReader r)
        {
            Ok = r.ReadBool();
            Text = r.ReadString();
            Username = r.ReadString();
            IsAdmin = r.ReadBool();
        }
    }

    public sealed class InstanceSummary
    {
        public int Id;
        public string Name;
        public string Description;
        public string Status;
        public int PlayersOnline;
        public byte AliveMask;
        public int Day;
        public bool HasCharacter;
        public byte ActiveFaction;
        public string ActiveName;
        public int ActiveLevel;

        public void Write(PacketWriter w)
        {
            w.WriteInt(Id);
            w.WriteString(Name);
            w.WriteString(Description);
            w.WriteString(Status);
            w.WriteInt(PlayersOnline);
            w.WriteByte(AliveMask);
            w.WriteInt(Day);
            w.WriteBool(HasCharacter);
            w.WriteByte(ActiveFaction);
            w.WriteString(ActiveName);
            w.WriteInt(ActiveLevel);
        }

        public static InstanceSummary Read(PacketReader r)
        {
            InstanceSummary s = new InstanceSummary();
            s.Id = r.ReadInt();
            s.Name = r.ReadString();
            s.Description = r.ReadString();
            s.Status = r.ReadString();
            s.PlayersOnline = r.ReadInt();
            s.AliveMask = r.ReadByte();
            s.Day = r.ReadInt();
            s.HasCharacter = r.ReadBool();
            s.ActiveFaction = r.ReadByte();
            s.ActiveName = r.ReadString();
            s.ActiveLevel = r.ReadInt();
            return s;
        }
    }

    public sealed class InstanceListMsg : Message
    {
        public List<InstanceSummary> Instances = new List<InstanceSummary>();

        public override byte Type { get { return S2C.InstanceList; } }

        public override void Write(PacketWriter w)
        {
            w.WriteUShort((ushort)Instances.Count);
            for (int i = 0; i < Instances.Count; i++) Instances[i].Write(w);
        }

        public override void Read(PacketReader r)
        {
            int n = r.ReadUShort();
            Instances = new List<InstanceSummary>(n);
            for (int i = 0; i < n; i++) Instances.Add(InstanceSummary.Read(r));
        }
    }

    public sealed class RosterSlot
    {
        public bool Exists;
        public string Name = "";
        public int Level;
        public bool Alive;
        public bool Eliminated;
    }

    /// <summary>The five-character rotation for one instance. Slots are indexed by faction id (1..5).</summary>
    public sealed class RosterMsg : Message
    {
        public int InstanceId;
        public string InstanceName;
        public byte ActiveFaction;
        public bool NeedsCreate;
        public string Text;
        public RosterSlot[] Slots = new RosterSlot[FactionId.Count];

        public RosterMsg()
        {
            for (int i = 0; i < Slots.Length; i++) Slots[i] = new RosterSlot();
        }

        public override byte Type { get { return S2C.Roster; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(InstanceId);
            w.WriteString(InstanceName);
            w.WriteByte(ActiveFaction);
            w.WriteBool(NeedsCreate);
            w.WriteString(Text);
            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            {
                RosterSlot s = Slots[f];
                w.WriteBool(s.Exists);
                w.WriteString(s.Name);
                w.WriteInt(s.Level);
                w.WriteBool(s.Alive);
                w.WriteBool(s.Eliminated);
            }
        }

        public override void Read(PacketReader r)
        {
            InstanceId = r.ReadInt();
            InstanceName = r.ReadString();
            ActiveFaction = r.ReadByte();
            NeedsCreate = r.ReadBool();
            Text = r.ReadString();
            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            {
                RosterSlot s = new RosterSlot();
                s.Exists = r.ReadBool();
                s.Name = r.ReadString(64);
                s.Level = r.ReadInt();
                s.Alive = r.ReadBool();
                s.Eliminated = r.ReadBool();
                Slots[f] = s;
            }
        }
    }

    public sealed class ErrorMsg : Message
    {
        public string Text;

        public override byte Type { get { return S2C.Error; } }
        public override void Write(PacketWriter w) { w.WriteString(Text); }
        public override void Read(PacketReader r) { Text = r.ReadString(); }
    }

    // Grid[0] is the furnace. Each subsequent point connects to a preceding support.
    public sealed class Support
    {
        public int X,Z,Parent;
        public static bool Meter(int x,int z) { return (x+z*2)%3==0 || (x+z)%7==0; }
        public bool Broken;
        public bool InReach(float x,float z)
        {
            float dx=x-X-.5f,dz=z-Z-.5f;
            return dx*dx+dz*dz<=2.85f*2.85f;
        }
    }

    public sealed class WorldInitMsg : Message
    {
        public int InstanceId;
        public string InstanceName;
        public int Width;
        public int Height;
        /// <summary>Tiles with x >= MainWidth belong to the interior zone (building rooms).</summary>
        public int MainWidth;
        public List<Support> Grid=new List<Support>();
        public int MyEntityId;
        public byte MyFaction;
        public double ServerTime;
        public float DayLength;
        public float NightLength;
        public uint MoonSeed;
        public float FullMoonChance;
        public byte AliveMask;
        public List<BuildingInfo> Buildings = new List<BuildingInfo>();
        public List<ZoneInfo> Zones = new List<ZoneInfo>();

        public override byte Type { get { return S2C.WorldInit; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(InstanceId);
            w.WriteString(InstanceName);
            w.WriteInt(Width);
            w.WriteInt(Height);
            w.WriteInt(MainWidth);
            w.WriteUShort((ushort)Grid.Count);
            foreach(Support a in Grid){ w.WriteInt(a.X);w.WriteInt(a.Z);w.WriteInt(a.Parent);w.WriteByte((byte)(a.Broken?1:0)); }
            w.WriteInt(MyEntityId);
            w.WriteByte(MyFaction);
            w.WriteDouble(ServerTime);
            w.WriteFloat(DayLength);
            w.WriteFloat(NightLength);
            w.WriteUInt(MoonSeed);
            w.WriteFloat(FullMoonChance);
            w.WriteByte(AliveMask);
            w.WriteUShort((ushort)Buildings.Count);
            for (int i = 0; i < Buildings.Count; i++) Buildings[i].Write(w);
            w.WriteUShort((ushort)Zones.Count);
            for (int i = 0; i < Zones.Count; i++) Zones[i].Write(w);
        }

        public override void Read(PacketReader r)
        {
            InstanceId = r.ReadInt();
            InstanceName = r.ReadString();
            Width = r.ReadInt();
            Height = r.ReadInt();
            MainWidth = r.ReadInt();
            int posts=r.ReadUShort();
            for(int i=0;i<posts;i++)
            {
                Support a=new Support { X=r.ReadInt(),Z=r.ReadInt(),Parent=r.ReadInt(),Broken=r.ReadByte()!=0 };
                if(a.Parent<0||a.Parent>i)throw new ProtocolException("Invalid pole");
                Grid.Add(a);
            }
            if (Width <= 0 || Height <= 0 || Width > 8192 || Height > 8192) throw new ProtocolException("Bad world size");
            MyEntityId = r.ReadInt();
            MyFaction = r.ReadByte();
            ServerTime = r.ReadDouble();
            DayLength = r.ReadFiniteFloat();
            NightLength = r.ReadFiniteFloat();
            MoonSeed = r.ReadUInt();
            FullMoonChance = r.ReadFiniteFloat();
            AliveMask = r.ReadByte();
            int nb = r.ReadUShort();
            Buildings = new List<BuildingInfo>(nb);
            for (int i = 0; i < nb; i++) Buildings.Add(BuildingInfo.Read(r));
            int nz = r.ReadUShort();
            Zones = new List<ZoneInfo>(nz);
            for (int i = 0; i < nz; i++) Zones.Add(ZoneInfo.Read(r));
        }
    }

    public sealed class ChunkMsg : Message
    {
        public short Cx;
        public short Cz;
        public byte[] Data;

        public override byte Type { get { return S2C.Chunk; } }
        public override void Write(PacketWriter w) { w.WriteShort(Cx); w.WriteShort(Cz); w.WriteByteArray(Data); }
        public override void Read(PacketReader r) { Cx = r.ReadShort(); Cz = r.ReadShort(); Data = r.ReadByteArray(8192); }
    }

    public struct TileChange
    {
        public int X, Z;
        public byte Ground, Block, Data;
    }

    public sealed class TileChangesMsg : Message
    {
        public List<TileChange> Changes = new List<TileChange>();

        public override byte Type { get { return S2C.TileChanges; } }

        public override void Write(PacketWriter w)
        {
            w.WriteUShort((ushort)Changes.Count);
            for (int i = 0; i < Changes.Count; i++)
            {
                TileChange c = Changes[i];
                w.WriteShort((short)c.X);
                w.WriteShort((short)c.Z);
                w.WriteByte(c.Ground);
                w.WriteByte(c.Block);
                w.WriteByte(c.Data);
            }
        }

        public override void Read(PacketReader r)
        {
            int n = r.ReadUShort();
            Changes = new List<TileChange>(n);
            for (int i = 0; i < n; i++)
            {
                TileChange c = new TileChange();
                c.X = r.ReadShort();
                c.Z = r.ReadShort();
                c.Ground = r.ReadByte();
                c.Block = r.ReadByte();
                c.Data = r.ReadByte();
                Changes.Add(c);
            }
        }
    }

    public sealed class EntitySpawnMsg : Message
    {
        public int Id;
        public ushort EntityType;
        public byte Faction;
        public float X, Z;
        public ushort Facing;
        public string Name;
        public int Hp, MaxHp;
        public byte Flags;
        public byte Anim;
        public int Level;
        public float Radius, SpriteScale;
        /// <summary>Worn equipment IDs for the player appearance and weapon-specific motions.</summary>
        public ushort Armour;
        public ushort Hat, WeaponId;

        public override byte Type { get { return S2C.EntitySpawn; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(Id);
            w.WriteUShort(EntityType);
            w.WriteByte(Faction);
            w.WriteFloat(X);
            w.WriteFloat(Z);
            w.WriteUShort(Facing);
            w.WriteString(Name);
            w.WriteInt(Hp);
            w.WriteInt(MaxHp);
            w.WriteByte(Flags);
            w.WriteByte(Anim);
            w.WriteInt(Level);
            w.WriteUShort(Armour);
            w.WriteUShort(Hat);
            w.WriteUShort(WeaponId);
            if ((Flags & SpawnFlags.CustomSize) != 0)
            {
                w.WriteFloat(Radius);
                w.WriteFloat(SpriteScale);
            }
        }

        public override void Read(PacketReader r)
        {
            Id = r.ReadInt();
            EntityType = r.ReadUShort();
            Faction = r.ReadByte();
            X = r.ReadFiniteFloat();
            Z = r.ReadFiniteFloat();
            Facing = r.ReadUShort();
            Name = r.ReadString(128);
            Hp = r.ReadInt();
            MaxHp = r.ReadInt();
            Flags = r.ReadByte();
            Anim = r.ReadByte();
            Level = r.ReadInt();
            Armour = r.ReadUShort();
            Hat = r.ReadUShort();
            WeaponId = r.ReadUShort();
            if ((Flags & SpawnFlags.CustomSize) != 0)
            {
                Radius = r.ReadFiniteFloat();
                SpriteScale = r.ReadFiniteFloat();
            }
        }
    }

    public sealed class EntityDespawnMsg : Message
    {
        public int Id;
        public byte Reason;

        public override byte Type { get { return S2C.EntityDespawn; } }
        public override void Write(PacketWriter w) { w.WriteInt(Id); w.WriteByte(Reason); }
        public override void Read(PacketReader r) { Id = r.ReadInt(); Reason = r.ReadByte(); }
    }

    // Relative to the head in 1/40 tile units. One actor, one target and one health bar.
    public sealed class LarvaPose
    {
        public const int Links = 5;
        public const float Pitch = .43f;
        public byte Count;
        public readonly float[] X = new float[Links], Z = new float[Links];
    }

    public struct EntityUpdate
    {
        public int Id;
        public float X, Z;
        public ushort Facing;
        public byte Anim;
        /// <summary>Health as 0..255 of max health.</summary>
        public byte Hp;
        public LarvaPose Body;
    }

    public sealed class EntityUpdatesMsg : Message
    {
        public double Time;
        public List<EntityUpdate> Updates = new List<EntityUpdate>();

        public override byte Type { get { return S2C.EntityUpdates; } }

        public override void Write(PacketWriter w)
        {
            w.WriteDouble(Time);
            w.WriteUShort((ushort)Updates.Count);
            for (int i = 0; i < Updates.Count; i++)
            {
                EntityUpdate u = Updates[i];
                w.WriteInt(u.Id);
                w.WriteFloat(u.X);
                w.WriteFloat(u.Z);
                w.WriteUShort(u.Facing);
                w.WriteByte(u.Anim);
                w.WriteByte(u.Hp);
            }
            for (int i=0; i<Updates.Count; i++)
            {
                EntityUpdate u = Updates[i];
                // Sparse extension. Even a fully severed body has an entry.
                if (u.Body == null) continue;
                w.WriteUShort((ushort)i);
                w.WriteByte(u.Body.Count);
                for (int k=0; k<u.Body.Count; k++)
                {
                    w.WriteByte((byte)(128 + (int)System.Math.Round(u.Body.X[k]*40)));
                    w.WriteByte((byte)(128 + (int)System.Math.Round(u.Body.Z[k]*40)));
                }
            }
            w.WriteUShort(65535);
        }

        public override void Read(PacketReader r)
        {
            Time = r.ReadDouble();
            int n = r.ReadUShort();
            Updates = new List<EntityUpdate>(n);
            for (int i = 0; i < n; i++)
            {
                EntityUpdate u = new EntityUpdate();
                u.Id = r.ReadInt();
                u.X = r.ReadFiniteFloat();
                u.Z = r.ReadFiniteFloat();
                u.Facing = r.ReadUShort();
                u.Anim = r.ReadByte();
                u.Hp = r.ReadByte();
                Updates.Add(u);
            }
            for (int i=r.ReadUShort(); i!=65535; i=r.ReadUShort())
            {
                if (i>=n || Updates[i].Body!=null) throw new ProtocolException("Invalid body index");
                EntityUpdate u = Updates[i];
                u.Body = new LarvaPose();
                u.Body.Count = r.ReadByte();
                if (u.Body.Count>LarvaPose.Links) throw new ProtocolException("Too many body sections");
                for (int k=0; k<u.Body.Count; k++)
                {
                    u.Body.X[k] = (r.ReadByte()-128)/40f;
                    u.Body.Z[k] = (r.ReadByte()-128)/40f;
                }
                Updates[i] = u;
            }
        }
    }

    /// <summary>Authoritative state of the local player, used for prediction reconciliation.</summary>
    public sealed class PlayerStateMsg : Message
    {
        public uint LastInputSeq;
        public byte TeleportSeq;
        public byte Biome;
        public PlayerSimState State;
        public int Hp;
        public int MaxHp;
        public float SlowTimer;
        /// <summary>Seconds until the equipped ability can be used again.</summary>
        public float AbilityCooldown;
        /// <summary>The last cast determines the cooldown length even if gear has since changed.</summary>
        public byte LastAbility;
        public double Time;

        public override byte Type { get { return S2C.PlayerState; } }

        public override void Write(PacketWriter w)
        {
            w.WriteUInt(LastInputSeq);
            w.WriteByte(TeleportSeq);
            w.WriteByte(Biome);
            State.Write(w);
            w.WriteInt(Hp);
            w.WriteInt(MaxHp);
            w.WriteFloat(SlowTimer);
            w.WriteFloat(AbilityCooldown);
            w.WriteByte(LastAbility);
            w.WriteDouble(Time);
        }

        public override void Read(PacketReader r)
        {
            LastInputSeq = r.ReadUInt();
            TeleportSeq = r.ReadByte();
            Biome = r.ReadByte();
            State = PlayerSimState.Read(r);
            Hp = r.ReadInt();
            MaxHp = r.ReadInt();
            SlowTimer = r.ReadFiniteFloat();
            AbilityCooldown = r.ReadFiniteFloat();
            LastAbility = r.ReadByte();
            Time = r.ReadDouble();
        }
    }

    public sealed class StatsMsg : Message
    {
        public string Name;
        public int Level;
        public long Xp;
        public long XpNext;
        /// <summary>Total stats (level, proficiency and equipment), indexed by StatId.</summary>
        public int[] Stats = new int[StatId.Count];
        /// <summary>The part of each stat that comes from equipment.</summary>
        public int[] Gear = new int[StatId.Count];
        /// <summary>Proficiency progress indexed by (int)WeaponType.</summary>
        public int[] ProfXp = new int[4];
        public int[] ProfNext = new int[4];
        public int Forestry, ForestryXp;
        public byte CivState;
        public float CivTimer;
        /// <summary>Movement speed including Quickness and haste but not temporary slows.</summary>
        public float MoveSpeed;
        public int Kills;

        public override byte Type { get { return S2C.Stats; } }

        public int Lifeblood { get { return Stats[StatId.Lifeblood]; } }
        public int Invocation { get { return Stats[StatId.Invocation]; } }
        public int Finesse { get { return Stats[StatId.Finesse]; } }
        public int Precision { get { return Stats[StatId.Precision]; } }
        public int Quickness { get { return Stats[StatId.Quickness]; } }
        public int Hardiness { get { return Stats[StatId.Hardiness]; } }
        public int Lethality { get { return Stats[StatId.Lethality]; } }
        public int Haste { get { return Stats[StatId.Haste]; } }
        public int Revitalization { get { return Stats[StatId.Revitalization]; } }

        public override void Write(PacketWriter w)
        {
            w.WriteString(Name);
            w.WriteInt(Level);
            w.WriteLong(Xp);
            w.WriteLong(XpNext);
            for (int i = 0; i < StatId.Count; i++) { w.WriteInt(Stats[i]); w.WriteInt(Gear[i]); }
            for (int i = 0; i < 4; i++) { w.WriteInt(ProfXp[i]); w.WriteInt(ProfNext[i]); }
            w.WriteInt(Forestry); w.WriteInt(ForestryXp);
            w.WriteByte(CivState);
            w.WriteFloat(CivTimer);
            w.WriteFloat(MoveSpeed);
            w.WriteInt(Kills);
        }

        public override void Read(PacketReader r)
        {
            Name = r.ReadString(64);
            Level = r.ReadInt();
            Xp = r.ReadLong();
            XpNext = r.ReadLong();
            for (int i = 0; i < StatId.Count; i++) { Stats[i] = r.ReadInt(); Gear[i] = r.ReadInt(); }
            for (int i = 0; i < 4; i++) { ProfXp[i] = r.ReadInt(); ProfNext[i] = r.ReadInt(); }
            Forestry = r.ReadInt(); ForestryXp = r.ReadInt();
            CivState = r.ReadByte();
            CivTimer = r.ReadFiniteFloat();
            MoveSpeed = r.ReadFiniteFloat();
            Kills = r.ReadInt();
        }

        public int StatFor(WeaponType t)
        {
            int s = StatId.ForWeapon(t);
            return s >= 0 ? Stats[s] : 0;
        }
    }

    /// <summary>The whole inventory, indexed as described by InventoryLayout.</summary>
    public sealed class InventoryMsg : Message
    {
        public ItemStack[] Slots = new ItemStack[InventoryLayout.Total];
        public int ConsoleCartridge;
        public byte JawCollection;

        public override byte Type { get { return S2C.Inventory; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(ConsoleCartridge);
            w.WriteByte(JawCollection);
            w.WriteByte((byte)Slots.Length);
            for (int i = 0; i < Slots.Length; i++) Slots[i].Write(w);
        }

        public override void Read(PacketReader r)
        {
            ConsoleCartridge = r.ReadInt();
            JawCollection = r.ReadByte();
            int n = r.ReadByte();
            ItemStack[] slots = new ItemStack[InventoryLayout.Total];
            for (int i = 0; i < n; i++)
            {
                ItemStack st = ItemStack.Read(r);
                if (i < slots.Length) slots[i] = st;
            }
            Slots = slots;
        }

        public ItemStack Weapon { get { return Slots[InventoryLayout.Weapon]; } }

        public ItemStack Get(int slot)
        {
            if (slot >= 0 && slot < Slots.Length) return Slots[slot];
            return new ItemStack();
        }

        public bool SlotOpen(int slot)
        {
            if (InventoryLayout.IsItemSlot(slot)) return InventoryLayout.ItemSlotOpen(Slots, slot);
            return InventoryLayout.IsValid(slot);
        }
    }

    public sealed class ProjectileSpawnMsg : Message
    {
        public int Id;
        public int OwnerId;
        public ushort ShotSeq;
        public byte Kind;
        public byte Faction;
        public float X, Z;
        public ushort Angle;
        public float Speed;
        public float Range;
        public float Ricochet;
        public float Radius;

        public override byte Type { get { return S2C.ProjectileSpawn; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(Id);
            w.WriteInt(OwnerId);
            w.WriteUShort(ShotSeq);
            w.WriteByte(Kind);
            w.WriteByte(Faction);
            w.WriteFloat(X);
            w.WriteFloat(Z);
            w.WriteUShort(Angle);
            w.WriteFloat(Speed);
            w.WriteFloat(Range);
            w.WriteFloat(Ricochet);
            w.WriteFloat(Radius);
        }

        public override void Read(PacketReader r)
        {
            Id = r.ReadInt();
            OwnerId = r.ReadInt();
            ShotSeq = r.ReadUShort();
            Kind = r.ReadByte();
            Faction = r.ReadByte();
            X = r.ReadFiniteFloat();
            Z = r.ReadFiniteFloat();
            Angle = r.ReadUShort();
            Speed = r.ReadFiniteFloat();
            Range = r.ReadFiniteFloat();
            Ricochet = r.ReadFiniteFloat();
            Radius = r.ReadFiniteFloat();
        }
    }

    public sealed class ProjectileEndMsg : Message
    {
        public int Id;
        public int OwnerId;
        public ushort ShotSeq;
        public float X, Z;
        public byte Reason;

        public override byte Type { get { return S2C.ProjectileEnd; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(Id);
            w.WriteInt(OwnerId);
            w.WriteUShort(ShotSeq);
            w.WriteFloat(X);
            w.WriteFloat(Z);
            w.WriteByte(Reason);
        }

        public override void Read(PacketReader r)
        {
            Id = r.ReadInt();
            OwnerId = r.ReadInt();
            ShotSeq = r.ReadUShort();
            X = r.ReadFiniteFloat();
            Z = r.ReadFiniteFloat();
            Reason = r.ReadByte();
        }
    }

    public sealed class EntityActionMsg : Message
    {
        public int Id;
        public byte Action;
        public ushort Angle;
        public float Param;
        public float FromX, FromZ, ToX, ToZ;
        public double Started;
        public bool TripleSpit;
        public bool Warning { get { return Action >= EntityActionType.Lunge && Action <= EntityActionType.Pulse || Action == EntityActionType.Spit || Action == EntityActionType.MeleeWindup; } }

        public override byte Type { get { return S2C.EntityAction; } }
        public override void Write(PacketWriter w)
        {
            w.WriteInt(Id); w.WriteByte(Action); w.WriteUShort(Angle); w.WriteFloat(Param);
            if (Action == EntityActionType.Spit) w.WriteByte((byte)(TripleSpit ? 1 : 0));
            if (!Warning && Action != EntityActionType.BlindVolley && Action != EntityActionType.Harvest && Action != EntityActionType.Mill && Action!=EntityActionType.Feed && Action!=EntityActionType.Shock && Action!=EntityActionType.Arrange && Action!=EntityActionType.Cashpoint) return;
            w.WriteFloat(FromX); w.WriteFloat(FromZ); w.WriteFloat(ToX); w.WriteFloat(ToZ); w.WriteDouble(Started);
        }
        public override void Read(PacketReader r)
        {
            Id = r.ReadInt(); Action = r.ReadByte(); Angle = r.ReadUShort(); Param = r.ReadFiniteFloat();
            if (Action == EntityActionType.Spit) TripleSpit = r.ReadByte()!=0;
            if (!Warning && Action != EntityActionType.BlindVolley && Action != EntityActionType.Harvest && Action != EntityActionType.Mill && Action!=EntityActionType.Feed && Action!=EntityActionType.Shock && Action!=EntityActionType.Arrange && Action!=EntityActionType.Cashpoint) return;
            FromX = r.ReadFiniteFloat(); FromZ = r.ReadFiniteFloat(); ToX = r.ReadFiniteFloat(); ToZ = r.ReadFiniteFloat(); Started = r.ReadDouble();
        }

        // These offsets and radii are shared by the ground marks and the server hit test.
        public int Marks { get { return Action == EntityActionType.Volley || TripleSpit ? 3 : 1; } }
        public float Radius
        {
            get
            {
                if (Action == EntityActionType.Pulse) return 3.75f;
                if (Action == EntityActionType.Shove) return 1.85f;
                if (Action == EntityActionType.Spit) return Balance.SpitRadius;
                return Action == EntityActionType.Volley ? .88f : 1.15f;
            }
        }
        public const float SafeRadius = 1.55f;
        public void Centre(int i, out float x, out float z)
        {
            float a = MathUtil.DequantizeAngle(Angle);
            float offset = i == 0 ? 0 : i == 1 ? -1.95f : 1.95f;
            if (TripleSpit) offset *= .72f;
            x = ToX - (float)System.Math.Sin(a) * offset;
            z = ToZ + (float)System.Math.Cos(a) * offset;
        }
    }

    public sealed class DamageMsg : Message
    {
        public int TargetId;
        public int Amount;
        public byte Flags;
        public int SourceId;
        public int TargetHp;
        public byte Part;

        public override byte Type { get { return S2C.Damage; } }
        public override void Write(PacketWriter w) { w.WriteInt(TargetId); w.WriteInt(Amount); w.WriteByte(Flags); w.WriteInt(SourceId); w.WriteInt(TargetHp); w.WriteByte(Part); }
        public override void Read(PacketReader r) { TargetId = r.ReadInt(); Amount = r.ReadInt(); Flags = r.ReadByte(); SourceId = r.ReadInt(); TargetHp = r.ReadInt(); Part = r.ReadByte(); }
    }

    public sealed class TimeSyncMsg : Message
    {
        public double ServerTime;

        public override byte Type { get { return S2C.TimeSync; } }
        public override void Write(PacketWriter w) { w.WriteDouble(ServerTime); }
        public override void Read(PacketReader r) { ServerTime = r.ReadDouble(); }
    }

    public sealed class ChatMsg : Message
    {
        public byte Channel;
        public string Sender;
        public byte SenderFaction;
        public string Text;

        public override byte Type { get { return S2C.Chat; } }
        public override void Write(PacketWriter w) { w.WriteByte(Channel); w.WriteString(Sender); w.WriteByte(SenderFaction); w.WriteString(Text); }
        public override void Read(PacketReader r) { Channel = r.ReadByte(); Sender = r.ReadString(64); SenderFaction = r.ReadByte(); Text = r.ReadString(2048); }
    }

    public sealed class NoticeMsg : Message
    {
        public byte Kind;
        public string Text;

        public override byte Type { get { return S2C.Notice; } }
        public override void Write(PacketWriter w) { w.WriteByte(Kind); w.WriteString(Text); }
        public override void Read(PacketReader r) { Kind = r.ReadByte(); Text = r.ReadString(2048); }
    }

    public sealed class DiedMsg : Message
    {
        public string KillerName;
        public string Text;
        public byte NextFaction;

        public override byte Type { get { return S2C.Died; } }
        public override void Write(PacketWriter w) { w.WriteString(KillerName); w.WriteString(Text); w.WriteByte(NextFaction); }
        public override void Read(PacketReader r) { KillerName = r.ReadString(128); Text = r.ReadString(2048); NextFaction = r.ReadByte(); }
    }

    public sealed class PongMsg : Message
    {
        public uint ClientTime;
        public double ServerTime;

        public override byte Type { get { return S2C.Pong; } }
        public override void Write(PacketWriter w) { w.WriteUInt(ClientTime); w.WriteDouble(ServerTime); }
        public override void Read(PacketReader r) { ClientTime = r.ReadUInt(); ServerTime = r.ReadDouble(); }
    }

    public enum LootSource : byte { None, Remains, Dropped, Reward, Timber }

    /// <summary>Server driven NPC dialog. An empty option list closes the dialog.</summary>
    public sealed class DialogMsg : Message
    {
        // A bank page uses Offers for one shelf. The pack comes from InventoryMsg.
        public const int ShelfSize = 16, Pack = ShelfSize, Rent = Pack + InventoryLayout.ItemSlotCount,
                         Previous = Rent + 1, Next = Rent + 2;
        public int BankStart = -1, BankSize;

        public ushort Speaker;
        public ItemStack[] Offers;

        public int NpcId;
        public string Title;
        public string Text;
        public List<string> Options = new List<string>();
        public LootSource Loot;
        public int Revision;
        // Each stack corresponds to an option, followed by Take all and Close.
        public List<ItemStack> Contents;
        public int Cartridge;
        public bool Playing;
        public int ArcadeSeed;

        public override byte Type { get { return S2C.Dialog; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(NpcId);
            w.WriteInt(BankStart);
            if (BankStart >= 0) w.WriteInt(BankSize);
            w.WriteUShort(Speaker);
            if (Speaker != 0 || NpcId == Arcade.Target || NpcId==HousePlan.AtmTarget)
            {
                w.WriteInt(Revision);
                w.WriteByte((byte)(Offers == null ? 0 : Offers.Length));
                if (Offers != null) foreach (ItemStack item in Offers) item.Write(w);
            }
            w.WriteInt(Cartridge);
            w.WriteBool(Playing);
            w.WriteInt(ArcadeSeed);
            w.WriteString(Title);
            w.WriteString(Text);
            w.WriteByte((byte)Loot);
            if (Loot != LootSource.None)
            {
                w.WriteInt(Revision);
                w.WriteByte((byte)Contents.Count);
                for (int i = 0; i < Contents.Count; i++) Contents[i].Write(w);
            }
            w.WriteByte((byte)Options.Count);
            for (int i = 0; i < Options.Count; i++) w.WriteString(Options[i]);
        }

        public override void Read(PacketReader r)
        {
            NpcId = r.ReadInt();
            BankStart = r.ReadInt();
            if (BankStart >= 0) BankSize = r.ReadInt();
            Speaker = r.ReadUShort();
            if (Speaker != 0 || NpcId == Arcade.Target || NpcId==HousePlan.AtmTarget)
            {
                Revision = r.ReadInt();
                Offers = new ItemStack[r.ReadByte()];
                for (int i=0; i<Offers.Length; i++) Offers[i]=ItemStack.Read(r);
            }
            Cartridge = r.ReadInt();
            Playing = r.ReadBool();
            ArcadeSeed = r.ReadInt();
            Title = r.ReadString(256);
            Text = r.ReadString(4096);
            Loot = (LootSource)r.ReadByte();
            if (Loot != LootSource.None)
            {
                Revision = r.ReadInt();
                int count = r.ReadByte();
                Contents = new List<ItemStack>(count);
                for (int i = 0; i < count; i++) Contents.Add(ItemStack.Read(r));
            }
            int n = r.ReadByte();
            Options = new List<string>(n);
            for (int i = 0; i < n; i++) Options.Add(r.ReadString(256));
        }
    }

    public sealed class ReputationMsg : Message
    {
        public ReputationTable Table = new ReputationTable();

        public override byte Type { get { return S2C.Reputation; } }
        public override void Write(PacketWriter w) { Table.Write(w); }
        public override void Read(PacketReader r) { Table.Read(r); }
    }

    public sealed class BuildingStateMsg : Message
    {
        public int Id;
        public int Hp;
        public int MaxHp;
        public bool Destroyed;

        public override byte Type { get { return S2C.BuildingState; } }
        public override void Write(PacketWriter w) { w.WriteInt(Id); w.WriteInt(Hp); w.WriteInt(MaxHp); w.WriteBool(Destroyed); }
        public override void Read(PacketReader r) { Id = r.ReadInt(); Hp = r.ReadInt(); MaxHp = r.ReadInt(); Destroyed = r.ReadBool(); }
    }

    public sealed class FactionStateMsg : Message
    {
        public byte AliveMask;
        public int[] Population = new int[FactionId.Count];
        public bool[] BossAlive = new bool[FactionId.Count];
        /// <summary>Buildings of each faction still standing, and how many it has. A faction is wiped out once
        /// none stand and its population is gone.</summary>
        public byte[] BuildingsStanding = new byte[FactionId.Count];
        public byte[] BuildingsTotal = new byte[FactionId.Count];

        public override byte Type { get { return S2C.FactionState; } }

        public override void Write(PacketWriter w)
        {
            w.WriteByte(AliveMask);
            for (int i = 0; i < FactionId.Count; i++)
            {
                w.WriteInt(Population[i]);
                w.WriteBool(BossAlive[i]);
                w.WriteByte(BuildingsStanding[i]);
                w.WriteByte(BuildingsTotal[i]);
            }
        }

        public override void Read(PacketReader r)
        {
            AliveMask = r.ReadByte();
            for (int i = 0; i < FactionId.Count; i++)
            {
                Population[i] = r.ReadInt();
                BossAlive[i] = r.ReadBool();
                BuildingsStanding[i] = r.ReadByte();
                BuildingsTotal[i] = r.ReadByte();
            }
        }
    }

    /// <summary>A player's visible equipment changed (armour hue and hat graphic).</summary>
    public sealed class EntityLookMsg : Message
    {
        public int Id;
        public ushort Armour;
        public ushort Hat, WeaponId;

        public override byte Type { get { return S2C.EntityLook; } }
        public override void Write(PacketWriter w) { w.WriteInt(Id); w.WriteUShort(Armour); w.WriteUShort(Hat); w.WriteUShort(WeaponId); }
        public override void Read(PacketReader r) { Id = r.ReadInt(); Armour = r.ReadUShort(); Hat = r.ReadUShort(); WeaponId = r.ReadUShort(); }
    }

    public sealed class KickedMsg : Message
    {
        public string Reason;

        public override byte Type { get { return S2C.Kicked; } }
        public override void Write(PacketWriter w) { w.WriteString(Reason); }
        public override void Read(PacketReader r) { Reason = r.ReadString(); }
    }
}
