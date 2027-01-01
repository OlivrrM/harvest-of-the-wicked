using System;

namespace HotW.Shared
{
    /// <summary>
    /// Axis separated box-vs-tile collision, against each tile's hitbox (a full tile, a thin prop or
    /// the post and connected spans of a timber wall). Entities only ever collide with tiles (never with each other),
    /// which keeps movement cheap, deterministic and easy to predict on the client.
    /// </summary>
    public static class Collision
    {
        const float Eps = 0.001f;
        const float MaxStep = 0.45f;

        /// <summary>Moves an entity by (dx, dz) and slides along walls. Returns true when something blocked it.</summary>
        public static bool Move(TileMap map, ref float x, ref float z, float dx, float dz, float radius, int faction)
        {
            bool blocked = false;
            float maxd = Math.Max(Math.Abs(dx), Math.Abs(dz));
            int steps = (int)Math.Ceiling(maxd / MaxStep);
            if (steps < 1) steps = 1;
            float sx = dx / steps, sz = dz / steps;
            for (int s = 0; s < steps; s++)
            {
                if (sx != 0f)
                {
                    float nx = x + sx;
                    if (ResolveX(map, x, ref nx, z, sx, radius, faction)) blocked = true;
                    x = nx;
                }
                if (sz != 0f)
                {
                    float nz = z + sz;
                    if (ResolveZ(map, x, z, ref nz, sz, radius, faction)) blocked = true;
                    z = nz;
                }
            }
            return blocked;
        }

        // Test every crossed face, including the two arms at a concave corner.
        // A mover starting inside a box may still slide out of it.
        static bool ResolveX(TileMap map,float ox,ref float nx,float z,float dir,float r,int faction)
        {
            return Resolve(map,true,ox,ref nx,z,dir,r,faction);
        }

        static bool ResolveZ(TileMap map,float x,float oz,ref float nz,float dir,float r,int faction)
        {
            return Resolve(map,false,oz,ref nz,x,dir,r,faction);
        }

        static bool Resolve(TileMap map,bool axisX,float old,ref float next,float side,float dir,float r,int faction)
        {
            int lo=MathUtil.FloorToInt(side-r+Eps), hi=MathUtil.FloorToInt(side+r-Eps);
            bool forward=dir>0;
            float offset=forward?r:-r;
            int start=MathUtil.FloorToInt(old+offset), end=MathUtil.FloorToInt(next+offset);
            float best=next;
            for(int along=Math.Min(start,end); along<=Math.Max(start,end); along++)
                for(int across=lo; across<=hi; across++)
                {
                    int tx=axisX?along:across,tz=axisX?across:along;
                    if(!map.BlocksMovement(tx,tz,faction)) continue;
                    TileMap.Shape shape=map.HitShape(tx,tz,false);
                    for(int i=0;i<shape.Count;i++)
                    {
                        TileMap.Box b=shape[i];
                        if(side+r<=(axisX?b.Bottom:b.Left)+Eps || side-r>=(axisX?b.Top:b.Right)-Eps) continue;
                        if(forward)
                        {
                            float face=axisX?b.Left:b.Bottom;
                            if(old+r<=face+Eps && next+r>face) best=Math.Min(best,face-r-Eps);
                        }
                        else
                        {
                            float face=axisX?b.Right:b.Top;
                            if(old-r>=face-Eps && next-r<face) best=Math.Max(best,face+r+Eps);
                        }
                    }
                }
            bool blocked=best!=next;
            next=best;
            return blocked;
        }

        /// <summary>Whether an entity box at (x, z) overlaps any tile hitbox that blocks it.</summary>
        public static bool Overlaps(TileMap map, float x, float z, float r, int faction)
        {
            int x0 = MathUtil.FloorToInt(x - r + Eps), x1 = MathUtil.FloorToInt(x + r - Eps);
            int z0 = MathUtil.FloorToInt(z - r + Eps), z1 = MathUtil.FloorToInt(z + r - Eps);
            for (int tz = z0; tz <= z1; tz++)
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (!map.BlocksMovement(tx, tz, faction)) continue;
                    if(map.HitShape(tx,tz,false).Overlaps(x,z,r-Eps)) return true;
                }
            return false;
        }

        // Connecting a plank can also extend an existing neighbour into
        // previously free space. Check both sides before spending the item.
        public static bool BlocksTimberPlacement(TileMap map, int tx,int tz,byte block,float x,float z,float r)
        {
            int mask=map.TimberMask(tx,tz);
            if(block==BlockType.LumberWall ? TileMap.TimberShape(tx,tz,mask).Overlaps(x,z,r-Eps) :
                TouchesTile(x,z,r,tx,tz)) return true;
            for(int i=0;i<4;i++)
            {
                int mx=tx+(i==0?-1:i==1?1:0), mz=tz+(i==2?-1:i==3?1:0);
                if(map.BlockAt(mx,mz)==BlockType.LumberWall &&
                   TileMap.TimberShape(mx,mz,1<<(i^1)).Overlaps(x,z,r-Eps)) return true;
            }
            return false;
        }

        /// <summary>Whether a box entity at (x, z) touches tile (tx, tz).</summary>
        public static bool TouchesTile(float x, float z, float r, int tx, int tz)
        {
            return x + r > tx && x - r < tx + 1 && z + r > tz && z - r < tz + 1;
        }
    }
}
