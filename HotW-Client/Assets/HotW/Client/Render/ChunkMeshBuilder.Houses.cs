using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public sealed partial class ChunkMeshBuilder
    {
        void HousePart(string key, Vector3 at, int turn)
        {
            WorldArt.Model m = WorldArt.Attachment((key == "jaws" || key == "mill" || key == "stock" || key == "offcuts" ? "yard_" : "den_") + key, 0);
            if (m == null) return;
            // The den atlas has no faction tint. Tag its blinds and sunlit wood in that
            // channel so the shader can switch them without rebuilding chunks at dusk.
            Color tint = Color.white;
            if (key == "window") tint = new Color(-1, 0, 0);
            if (key == "lit")
            {
                WorldArt.Model oak = WorldArt.Attachment("den_oak", 0);
                Vector2 shift = oak.Uv[0] - m.Uv[0];
                tint = new Color(-2, shift.x, shift.y);
            }
            WorldArt.Emit(_g, m, at, turn & 3, false, false, tint, 1f);
        }

        void HoardPart(string key,Vector3 at,int turn)
        {
            if (key=="fan" || key=="records" || key=="papers" || key=="can" || key=="spill") key="misc_"+key;
            WorldArt.Model m=WorldArt.Attachment("hoard_"+key,0);
            if(m!=null) WorldArt.Emit(_g,m,at,turn&3,false,false,Color.white,1f);
        }

        bool HouseTile(int x, int z, byte block)
        {
            BuildingInfo b = _world.InteriorAt(x, z);
            if (b == null || b.Kind != BuildingKind.House || WorldArt.Attachment("den_oak", 0) == null) return false;
            int u, v;
            HousePlan.Local(b, x, z, out u, out v);
            int turn = HouseStyle.Turns(b), w = HousePlan.Width(b), back = HousePlan.Depth(b) - 1;
            bool collection = b == HousePlan.CollectionHouse(_world.Buildings);
            int window = collection && w == 5 ? 1 : 2;
            bool hut = b.Style == HouseStyle.None && b.Faction == FactionId.None;
            Vector3 at = new Vector3(x + 0.5f, 0, z + 0.5f);
            if (block == BlockType.InteriorExit)
            {
                HousePart("mat", at, turn);
                return true;
            }
            if (block == BlockType.InteriorWall)
            {
                // One panel for each exposed edge. Both faces of a re-entrant corner matter.
                for (int i = 0; i < 4; i++)
                {
                    int dx = i == 1 ? -1 : i == 3 ? 1 : 0;
                    int dz = i == 0 ? -1 : i == 2 ? 1 : 0;
                    if (!HousePlan.Floor(b, x + dx, z + dz))
                    {
                        // At a convex corner only the diagonal cell is floor. Close the
                        // joint with a wall-width post, leaving the outside entirely void.
                        if (!HousePlan.Floor(b, x + dz, z - dx) &&
                            HousePlan.Floor(b, x + dx + dz, z + dz - dx))
                            HousePart("rim", at, i);
                        continue;
                    }
                    string wall = hut ? "boards" : "wall";
                    if (b!=HousePlan.PawnHouse(_world.Buildings) && (v > back && (u == window || u == w - 2 && w > 5) || u == -1 && v == 1)) wall = "window";
                    else if (!hut && (u == w && v == back - 1 || v > back && u == 0)) wall = "portrait";
                    // The adjacent panel already occupies the first .4 tile. Meeting
                    // it here keeps both caps from drawing at the same depth.
                    if (HousePlan.Floor(b, x + dz, z - dx)) wall = "return";
                    HousePart(wall, at, i);
                }
                return true;
            }
            if (!HousePlan.Floor(b, x, z)) return false;
            if(b==HousePlan.PawnHouse(_world.Buildings))
            {
                HousePart("oak",at,turn);
                int rugColumn=b.Style==HouseStyle.Ell ? 2 : w/2;
                // Two faded textiles follow the merchandise aisle, leaving a strip of boards between.
                string textile=null;
                float dxMat=0, dzMat=0;
                if(u==rugColumn && v==back-3){textile="runner"; dzMat=v==0?.43f:0;}
                if(v==back-1 && u==1){textile="kilim"; dxMat=.05f;}
                if(v==back-1 && u==w-2){textile="mat"; dxMat=.24f;}
                if(textile!=null)
                {
                    WorldArt.Model trim=WorldArt.Attachment("works_"+textile,0);
                    Vector3 anchor=at+WorldArt.TurnQuarter(new Vector3(dxMat,0,dzMat),turn);
                    if(trim!=null)WorldArt.Emit(_g,trim,anchor,turn,false,false,Color.white,1);
                }
                string fixture=HousePlan.Display(b,u,v);
                if(fixture!=null)
                {
                    WorldArt.Model m=WorldArt.Attachment("works_"+fixture,0);
                    if(m!=null) WorldArt.Emit(_g,m,at,turn,false,false,Color.white,1);
                }
                return true;
            }
            bool kitchen = HousePlan.Kitchen(b,u,v);
            bool byWindow = v == back && u == window && HousePlan.Furniture(b, u, v) == null;
            HousePart(byWindow ? "lit" : hut ? "old" : kitchen ? "lino" : "oak", at, turn);
            if (!hut && u == 1 && v == back - 1 && b.Style != HouseStyle.Ell)
                HousePart("rug", at + WorldArt.TurnQuarter(new Vector3(-0.25f, 0f, -0.28f), turn), turn);
            // Interior wall starts at +.5 and ends at height .8. Seat the back
            // edge in the wall and keep the jaw teeth below the cap.
            if (collection && v == back && u == HousePlan.ShelfColumn(b))
                HousePart("jaws",at + WorldArt.TurnQuarter(new Vector3(0,.52f,.405f),turn),turn);
            string prop = HousePlan.Furniture(b, u, v);
            if (b == HousePlan.HoardHouse(_world.Buildings))
            {
                if (v<back && (u+v)%3!=0)
                    HoardPart((u+2*v)%4==0?"litter":"papers",at,turn+u+2*v);
                if (v==back-2 && u==1) HoardPart("litter",at,turn+2);
                if (block==BlockType.None) return true;
                string pile=HousePlan.HoardPile(b,u,v);
                if (pile=="fridge") HousePart(pile,at,turn);
                else if (pile!=null)
                {
                    if (pile!="can")
                        at+=WorldArt.TurnQuarter(new Vector3(((u*13+v*3)%5-2)*.036f,0,
                            v==back ? -.06f : ((v*11+u*7)%5-2)*.036f),turn);
                    int facing=pile=="can"?0:v==0?2:u==0 && v<back-1?3:u==w-1 && v<back?1:0;
                    HoardPart(pile,at,turn+facing);
                }
                return true;
            }
            if (b == HousePlan.Workshop(_world.Buildings))
            {
                if (HousePlan.Mill(b,x,z)) prop = "mill";
                else if (prop == "fridge" || prop == "stove") prop = "stock";
                else if (prop == "case") prop = "offcuts";
            }
            if (prop != null && (block == BlockType.Crate || block == BlockType.Table))
                HousePart(prop, at, turn + (v == back ? 0 : 2));
            return true;
        }
    }
}
