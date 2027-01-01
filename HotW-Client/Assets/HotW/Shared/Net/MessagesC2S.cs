using System;

namespace HotW.Shared
{
    public sealed class HelloMsg : Message
    {
        public int ProtocolVersion;
        public string ClientVersion;
        public byte Platform;

        public override byte Type { get { return C2S.Hello; } }

        public override void Write(PacketWriter w)
        {
            w.WriteInt(ProtocolVersion);
            w.WriteString(ClientVersion);
            w.WriteByte(Platform);
        }

        public override void Read(PacketReader r)
        {
            ProtocolVersion = r.ReadInt();
            ClientVersion = r.ReadString(64);
            Platform = r.ReadByte();
        }
    }

    public sealed class RegisterMsg : Message
    {
        public string Username;
        public string Password;

        public override byte Type { get { return C2S.Register; } }
        public override void Write(PacketWriter w) { w.WriteString(Username); w.WriteString(Password); }
        public override void Read(PacketReader r) { Username = r.ReadString(64); Password = r.ReadString(256); }
    }

    public sealed class LoginMsg : Message
    {
        public string Username;
        public string Password;

        public override byte Type { get { return C2S.Login; } }
        public override void Write(PacketWriter w) { w.WriteString(Username); w.WriteString(Password); }
        public override void Read(PacketReader r) { Username = r.ReadString(64); Password = r.ReadString(256); }
    }

    public sealed class ListInstancesMsg : Message
    {
        public override byte Type { get { return C2S.ListInstances; } }
        public override void Write(PacketWriter w) { }
        public override void Read(PacketReader r) { }
    }

    public sealed class JoinInstanceMsg : Message
    {
        public int InstanceId;

        public override byte Type { get { return C2S.JoinInstance; } }
        public override void Write(PacketWriter w) { w.WriteInt(InstanceId); }
        public override void Read(PacketReader r) { InstanceId = r.ReadInt(); }
    }

    /// <summary>Creates the active faction's character. Characters are always named after the account.</summary>
    public sealed class CreateCharacterMsg : Message
    {
        public override byte Type { get { return C2S.CreateCharacter; } }
        public override void Write(PacketWriter w) { }
        public override void Read(PacketReader r) { }
    }

    public sealed class EnterWorldMsg : Message
    {
        public override byte Type { get { return C2S.EnterWorld; } }
        public bool DebugWicked;
        public override void Write(PacketWriter w) { w.WriteByte((byte)(DebugWicked ? 1 : 0)); }
        public override void Read(PacketReader r) { DebugWicked = r.ReadByte() != 0; }
    }

    public sealed class LeaveWorldMsg : Message
    {
        public override byte Type { get { return C2S.LeaveWorld; } }
        public override void Write(PacketWriter w) { }
        public override void Read(PacketReader r) { }
    }

    public sealed class InputMsg : Message
    {
        public PlayerInput Input;

        public override byte Type { get { return C2S.Input; } }
        public override void Write(PacketWriter w) { Input.Write(w); }
        public override void Read(PacketReader r) { Input = PlayerInput.Read(r); }
    }

    public sealed class InteractMsg : Message
    {
        /// <summary>Entity to interact with, or 0 for the nearest interactable entity.</summary>
        public int TargetId;

        public override byte Type { get { return C2S.Interact; } }
        public override void Write(PacketWriter w) { w.WriteInt(TargetId); }
        public override void Read(PacketReader r) { TargetId = r.ReadInt(); }
    }

    public sealed class InventoryMoveMsg : Message
    {
        public byte From;
        public byte To;

        public override byte Type { get { return C2S.InventoryMove; } }
        public override void Write(PacketWriter w) { w.WriteByte(From); w.WriteByte(To); }
        public override void Read(PacketReader r) { From = r.ReadByte(); To = r.ReadByte(); }
    }

    public sealed class PlaceBlockMsg : Message
    {
        public int X;
        public int Z;
        public byte Slot;

        public override byte Type { get { return C2S.PlaceBlock; } }
        public override void Write(PacketWriter w) { w.WriteInt(X); w.WriteInt(Z); w.WriteByte(Slot); }
        public override void Read(PacketReader r) { X = r.ReadInt(); Z = r.ReadInt(); Slot = r.ReadByte(); }
    }

    public sealed class ChatSendMsg : Message
    {
        public string Text;

        public override byte Type { get { return C2S.Chat; } }
        public override void Write(PacketWriter w) { w.WriteString(Text); }
        public override void Read(PacketReader r) { Text = r.ReadString(1024); }
    }

    public sealed class PingMsg : Message
    {
        public uint ClientTime;

        public override byte Type { get { return C2S.Ping; } }
        public override void Write(PacketWriter w) { w.WriteUInt(ClientTime); }
        public override void Read(PacketReader r) { ClientTime = r.ReadUInt(); }
    }

    public sealed class DialogChoiceMsg : Message
    {
        public int NpcId;
        public byte Option, Target;
        public int Revision;

        public override byte Type { get { return C2S.DialogChoice; } }
        public override void Write(PacketWriter w) { w.WriteInt(NpcId); w.WriteByte(Option); w.WriteInt(Revision); w.WriteByte(Target); }
        public override void Read(PacketReader r) { NpcId = r.ReadInt(); Option = r.ReadByte(); Revision = r.ReadInt(); Target=r.ReadByte(); }
    }

    public sealed class LogoutMsg : Message
    {
        public override byte Type { get { return C2S.Logout; } }
        public override void Write(PacketWriter w) { }
        public override void Read(PacketReader r) { }
    }

    /// <summary>
    /// Takes the active, living character of one instance to another instance (like taking a Terraria
    /// character to another world). The character keeps its progress and fills its faction's slot there.
    /// </summary>
    public sealed class TransferCharacterMsg : Message
    {
        public int FromInstanceId;
        public int ToInstanceId;

        public override byte Type { get { return C2S.TransferCharacter; } }
        public override void Write(PacketWriter w) { w.WriteInt(FromInstanceId); w.WriteInt(ToInstanceId); }
        public override void Read(PacketReader r) { FromInstanceId = r.ReadInt(); ToInstanceId = r.ReadInt(); }
    }

    /// <summary>Uses the equipped ability (Shift), aimed at a point in the world (the cursor).</summary>
    public sealed class UseAbilityMsg : Message
    {
        public float X;
        public float Z;

        public override byte Type { get { return C2S.UseAbility; } }
        public override void Write(PacketWriter w) { w.WriteFloat(X); w.WriteFloat(Z); }
        public override void Read(PacketReader r) { X = r.ReadFiniteFloat(); Z = r.ReadFiniteFloat(); }
    }
}
