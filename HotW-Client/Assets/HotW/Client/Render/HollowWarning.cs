using HotW.Shared;
using UnityEngine;

namespace HotW.Client
{
    // Call once per house during the existing building mesh rebuild.
    public static class HollowWarning
    {
        static readonly string[] Keys = {
            "hollow_warning_scarecrow",
            "hollow_warning_carcass",
            "hollow_warning_mannequin"
        };

        // A stable draw from the server world seed and the house identity.
        static int Pick(uint seed, BuildingInfo b)
        {
            unchecked
            {
                uint h = seed ^ 0xc794b86du ^ (uint)b.Id * 0x9e3779b9u;
                h ^= (uint)b.X * 0x85ebca6bu ^ (uint)b.Z * 0xc2b2ae35u;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return (int)(h % 3u);
            }
        }

        public static void Emit(GeometryBuffer g, BuildingInfo b, WorldArt.BuildingPlacement p, uint seed, float burn, TileMap map)
        {
            if (b.Destroyed || b.Faction != 0 || p == null || p.Model == null) return;
            string key = p.Model.Key;
            if (key != "westwood_hideout" && key != "westwood_hideout_east" && key != "westwood_hideout_west") return;
            int dx = b.OutX - b.DoorX, dz = b.OutZ - b.DoorZ;
            if (System.Math.Abs(dx) + System.Math.Abs(dz) != 1) return;

            // The two-tile clearing can reach a shoreline. Try either side, then the nearer row.
            int x = 0, z = 0;
            for (int spot = 0; spot < 4; ++spot)
            {
                int outward = 2 - spot / 2, side = (spot % 2 == 0) ? 1 : -1;
                x = b.DoorX + outward * dx - side * dz;
                z = b.DoorZ + outward * dz + side * dx;
                if (!map.IsLoadedAt(x, z)) return;
                if (map.BlockAt(x, z) == BlockType.None && map.GroundAt(x, z) != GroundType.Water) break;
                if (spot == 3) return;
            }
            int index = Pick(seed, b);
            // One visible warning even if an individual asset is missing during import.
            for (int i = 0; i < Keys.Length; ++i)
            {
                WorldArt.Model prop = WorldArt.Attachment(Keys[(index + i) % Keys.Length], 0);
                if (prop == null) continue;
                Vector3 at = new Vector3(x + .5f, p.Origin.y, z + .5f);
                WorldArt.Emit(g, prop, at, p.Turns, false, false, Color.white, burn);
                return;
            }
        }
    }
}
