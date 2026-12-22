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

    public sealed class WorldInitMsg : Message
    {
        public int InstanceId;
        public string InstanceName;
        public int Width;
        public int Height;
        /// <summary>Tiles with x >= MainWidth belong to the interior zone (building rooms).</summary>
        public int MainWidth;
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
        /// <summary>Worn armour and hat item ids (players), for the clothing hue and the hat graphic.</summary>
        public ushort Armour;
        public ushort Hat;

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

    public struct EntityUpdate
    {
        public int Id;
        public float X, Z;
        public ushort Facing;
        public byte Anim;
        /// <summary>Health as 0..255 of max health.</summary>
        public byte Hp;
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
        }
    }

    /// <summary>Authoritative state of the local player, used for prediction reconciliation.</summary>
    public sealed class PlayerStateMsg : Message
    {
        public uint LastInputSeq;
        public byte TeleportSeq;
        public PlayerSimState State;
        public int Hp;
        public int MaxHp;
        public float SlowTimer;
        /// <summary>Seconds until the chain ability can be used again.</summary>
        public float AbilityCooldown;
        public double Time;

        public override byte Type { get { return S2C.PlayerState; } }

        public override void Write(PacketWriter w)
        {
            w.WriteUInt(LastInputSeq);
            w.WriteByte(TeleportSeq);
            State.Write(w);
            w.WriteInt(Hp);
            w.WriteInt(MaxHp);
            w.WriteFloat(SlowTimer);
            w.WriteFloat(AbilityCooldown);
            w.WriteDouble(Time);
        }

        public override void Read(PacketReader r)
        {
            LastInputSeq = r.ReadUInt();
            TeleportSeq = r.ReadByte();
            State = PlayerSimState.Read(r);
            Hp = r.ReadInt();
            MaxHp = r.ReadInt();
            SlowTimer = r.ReadFiniteFloat();
            AbilityCooldown = r.ReadFiniteFloat();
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
        public byte CivState;
        public float CivTimer;
        /// <summary>Movement speed including Quickness and haste but not temporary slows.</summary>
        public float MoveSpeed;
        public int Kills;

        public override byte Type { get { return S2C.Stats; } }

        public int Lifeblood { get { return Stats[StatId.Lifeblood]; } }
        public int Invocation { get { return Stats[StatId.Invocation]; } }
        public int Finesse { get { return Stats[StatId.Finesse]; } }
        public int Deadeye { get { return Stats[StatId.Deadeye]; } }
        public int Quickness { get { return Stats[StatId.Quickness]; } }
        public int Hardiness { get { return Stats[StatId.Hardiness]; } }

        public override void Write(PacketWriter w)
        {
            w.WriteString(Name);
            w.WriteInt(Level);
            w.WriteLong(Xp);
            w.WriteLong(XpNext);
            for (int i = 0; i < StatId.Count; i++) { w.WriteInt(Stats[i]); w.WriteInt(Gear[i]); }
            for (int i = 0; i < 4; i++) { w.WriteInt(ProfXp[i]); w.WriteInt(ProfNext[i]); }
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

        public override byte Type { get { return S2C.Inventory; } }

        public override void Write(PacketWriter w)
        {
            w.WriteByte((byte)Slots.Length);
            for (int i = 0; i < Slots.Length; i++) Slots[i].Write(w);
        }

        public override void Read(PacketReader r)
        {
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

        public override byte Type { get { return S2C.EntityAction; } }
        public override void Write(PacketWriter w) { w.WriteInt(Id); w.WriteByte(Action); w.WriteUShort(Angle); w.WriteFloat(Param); }
        public override void Read(PacketReader r) { Id = r.ReadInt(); Action = r.ReadByte(); Angle = r.ReadUShort(); Param = r.ReadFiniteFloat(); }
    }

    public sealed class DamageMsg : Message
    {
        public int TargetId;
        public int Amount;
        public byte Flags;
        public int SourceId;
        public int TargetHp;

        public override byte Type { get { return S2C.Damage; } }
        public override void Write(PacketWriter w) { w.WriteInt(TargetId); w.WriteInt(Amount); w.WriteByte(Flags); w.WriteInt(SourceId); w.WriteInt(TargetHp); }
        public override void Read(PacketReader r) { TargetId = r.ReadInt(); Amount = r.ReadInt(); Flags = r.ReadByte(); SourceId = r.ReadInt(); TargetHp = r.ReadInt(); }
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

    /// <summary>Server driven NPC dialog. An empty option list closes the dialog.</summary>
    public sealed class DialogMsg : Message
    {
        public int NpcId;
        public string Title;
        public string Text;
        public List<string> Options = new List<string>();

        public override byte Type { get { return S2C.Dialog; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(NpcId);
            w.WriteString(Title);
            w.WriteString(Text);
            w.WriteByte((byte)Options.Count);
            for (int i = 0; i < Options.Count; i++) w.WriteString(Options[i]);
        }

        public override void Read(PacketReader r)
        {
            NpcId = r.ReadInt();
            Title = r.ReadString(256);
            Text = r.ReadString(4096);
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
        public ushort Hat;

        public override byte Type { get { return S2C.EntityLook; } }
        public override void Write(PacketWriter w) { w.WriteInt(Id); w.WriteUShort(Armour); w.WriteUShort(Hat); }
        public override void Read(PacketReader r) { Id = r.ReadInt(); Armour = r.ReadUShort(); Hat = r.ReadUShort(); }
    }

    public sealed class KickedMsg : Message
    {
        public string Reason;

        public override byte Type { get { return S2C.Kicked; } }
        public override void Write(PacketWriter w) { w.WriteString(Reason); }
        public override void Read(PacketReader r) { Reason = r.ReadString(); }
    }
}
