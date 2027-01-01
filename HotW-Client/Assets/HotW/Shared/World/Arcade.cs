using System.Collections.Generic;

namespace HotW.Shared
{
    public static class Arcade
    {
        public const int Target = int.MinValue + 1;
        public const float Reach = 1.85f;
        // A successful swap can have the same item ID on both sides.
        public const string Seated = "Cartridge seated. Ready to play.";
        // A fixed address, even when the house burns down. No new map tiles or RNG.
        public static BuildingInfo House(List<BuildingInfo> buildings)
        {
            BuildingInfo first = null;
            foreach (BuildingInfo b in buildings)
                if (b.Faction == FactionId.Wicked && b.Kind == BuildingKind.House &&
                    (b.Style == HouseStyle.Box || b.Style == HouseStyle.Tee) &&
                    (first == null || b.Id < first.Id)) first = b;
            return first;
        }

        public static void Television(BuildingInfo b, out int x, out int z)
        {
            int v = b.Style == HouseStyle.Tee ? 2 : 0;
            x = b.InX + 1;
            z = b.InZ + 1;
            switch (HouseStyle.Turns(b))
            {
                case 1: x += v; z += b.H - 1; break;
                case 2: x += b.W - 1; z += b.H - 1 - v; break;
                case 3: x += b.W - 1 - v; break;
                default: z += v; break;
            }
        }

        public static bool InReach(BuildingInfo b, int space, float px, float pz)
        {
            if (b == null || space != b.Id || b.Destroyed || b.OnFire) return false;
            int x, z;
            Television(b, out x, out z);
            float dx = px - x - .5f, dz = pz - z - .5f;
            return dx * dx + dz * dz <= Reach * Reach;
        }
    }
}
