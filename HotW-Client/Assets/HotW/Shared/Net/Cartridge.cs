namespace HotW.Shared
{
    public sealed class CartridgeMsg : Message
    {
        public const byte Start=1, Zone=2, Enter=3, Steps=4, Drive=5, Practice=6, TestExit=7;
        // Practice carries the starting zone. A full developer run begins at 1.
        public const int DeveloperDepthZone=4;
        // Entry carries the zone and the wall the cube travelled through.
        public static int Entrance(int zone,int side){return (zone<<2)|side;}
        public byte Action;
        public int Value;
        public override byte Type {get{return C2S.Cartridge;}}
        public override void Write(PacketWriter w){w.WriteByte(Action);w.WriteInt(Value);}
        public override void Read(PacketReader r){Action=r.ReadByte();Value=r.ReadInt();}
    }

    public sealed class EscapeMsg : Message
    {
        // Positive is the outdoor entity id. Zero ends the live feed.
        public int Entity;
        public override byte Type {get{return S2C.Escape;}}
        public override void Write(PacketWriter w){w.WriteInt(Entity);}
        public override void Read(PacketReader r){Entity=r.ReadInt();}
    }
}
