using System;

namespace HotW.Shared
{
    /// <summary>Turns received frames ([type byte][payload]) back into message objects.</summary>
    public static class MessageFactory
    {
        public static Message CreateC2S(byte type)
        {
            switch (type)
            {
                case C2S.Hello: return new HelloMsg();
                case C2S.Register: return new RegisterMsg();
                case C2S.Login: return new LoginMsg();
                case C2S.ListInstances: return new ListInstancesMsg();
                case C2S.JoinInstance: return new JoinInstanceMsg();
                case C2S.CreateCharacter: return new CreateCharacterMsg();
                case C2S.EnterWorld: return new EnterWorldMsg();
                case C2S.LeaveWorld: return new LeaveWorldMsg();
                case C2S.Input: return new InputMsg();
                case C2S.Interact: return new InteractMsg();
                case C2S.InventoryMove: return new InventoryMoveMsg();
                case C2S.PlaceBlock: return new PlaceBlockMsg();
                case C2S.Chat: return new ChatSendMsg();
                case C2S.Ping: return new PingMsg();
                case C2S.Cartridge: return new CartridgeMsg();
                case C2S.DialogChoice: return new DialogChoiceMsg();
                case C2S.Logout: return new LogoutMsg();
                case C2S.TransferCharacter: return new TransferCharacterMsg();
                case C2S.UseAbility: return new UseAbilityMsg();
                default: return null;
            }
        }

        public static Message CreateS2C(byte type)
        {
            switch (type)
            {
                case S2C.HelloAck: return new HelloAckMsg();
                case S2C.AuthResult: return new AuthResultMsg();
                case S2C.InstanceList: return new InstanceListMsg();
                case S2C.Roster: return new RosterMsg();
                case S2C.Error: return new ErrorMsg();
                case S2C.WorldInit: return new WorldInitMsg();
                case S2C.Chunk: return new ChunkMsg();
                case S2C.TileChanges: return new TileChangesMsg();
                case S2C.EntitySpawn: return new EntitySpawnMsg();
                case S2C.EntityDespawn: return new EntityDespawnMsg();
                case S2C.EntityUpdates: return new EntityUpdatesMsg();
                case S2C.PlayerState: return new PlayerStateMsg();
                case S2C.Stats: return new StatsMsg();
                case S2C.Inventory: return new InventoryMsg();
                case S2C.ProjectileSpawn: return new ProjectileSpawnMsg();
                case S2C.ProjectileEnd: return new ProjectileEndMsg();
                case S2C.EntityAction: return new EntityActionMsg();
                case S2C.Damage: return new DamageMsg();
                case S2C.TimeSync: return new TimeSyncMsg();
                case S2C.Chat: return new ChatMsg();
                case S2C.Notice: return new NoticeMsg();
                case S2C.Died: return new DiedMsg();
                case S2C.Pong: return new PongMsg();
                case S2C.Escape: return new EscapeMsg();
                case S2C.Dialog: return new DialogMsg();
                case S2C.Reputation: return new ReputationMsg();
                case S2C.BuildingState: return new BuildingStateMsg();
                case S2C.FactionState: return new FactionStateMsg();
                case S2C.Kicked: return new KickedMsg();
                case S2C.EntityLook: return new EntityLookMsg();
                default: return null;
            }
        }

        /// <summary>Parses a frame sent by a client. Throws ProtocolException when it is malformed.</summary>
        public static Message ParseC2S(byte[] frame)
        {
            return Parse(frame, true);
        }

        /// <summary>Parses a frame sent by the server. Throws ProtocolException when it is malformed.</summary>
        public static Message ParseS2C(byte[] frame)
        {
            return Parse(frame, false);
        }

        static Message Parse(byte[] frame, bool fromClient)
        {
            if (frame == null || frame.Length < 1) throw new ProtocolException("Empty frame");
            Message m = fromClient ? CreateC2S(frame[0]) : CreateS2C(frame[0]);
            if (m == null) throw new ProtocolException("Unknown message type " + frame[0]);
            m.Read(new PacketReader(frame, 1, frame.Length - 1));
            return m;
        }
    }
}
