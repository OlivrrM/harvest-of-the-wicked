namespace HotW.Shared
{
    /// <summary>One floor cell per exterior cell. A separate rim holds the cutaway walls.</summary>
    public static class HousePlan
    {
        // Reuse the existing furniture footprint, even in an already-generated world.
        public static BuildingInfo Workshop(System.Collections.Generic.List<BuildingInfo> buildings)
        {
            BuildingInfo arcade = Arcade.House(buildings), choice = null;
            foreach (BuildingInfo b in buildings)
            {
                if (b == arcade || b.Style == HouseStyle.None || b.Faction != FactionId.Wicked || b.Kind != BuildingKind.House) continue;
                if (choice == null || (b.Style == HouseStyle.Ell && choice.Style != HouseStyle.Ell) ||
                    ((b.Style == HouseStyle.Ell) == (choice.Style == HouseStyle.Ell) && b.Id < choice.Id)) choice = b;
            }
            return choice;
        }

        public static BuildingInfo CollectionHouse(System.Collections.Generic.List<BuildingInfo> buildings)
        {
            BuildingInfo mill = Workshop(buildings), console = Arcade.House(buildings), choice = null;
            foreach (BuildingInfo b in buildings)
            {
                if (b == mill || b == console || !HouseStyle.Valid(b.Style) ||
                    b.Faction != FactionId.Wicked || b.Kind != BuildingKind.House) continue;
                if (choice == null || b.Id < choice.Id) choice = b;
            }
            return choice;
        }

        public static BuildingInfo HoardHouse(System.Collections.Generic.List<BuildingInfo> buildings)
        {
            BuildingInfo mill=Workshop(buildings), console=Arcade.House(buildings), collector=CollectionHouse(buildings), choice=null;
            foreach (BuildingInfo b in buildings)
            {
                if (b==mill || b==console || b==collector || !HouseStyle.Valid(b.Style) ||
                    b.Faction!=FactionId.Wicked || b.Kind!=BuildingKind.House) continue;
                if (choice==null || Width(b)>Width(choice) || (Width(b)==Width(choice) && b.Id<choice.Id)) choice=b;
            }
            return choice;
        }

        public static BuildingInfo PawnHouse(System.Collections.Generic.List<BuildingInfo> buildings)
        {
            BuildingInfo mill=Workshop(buildings), console=Arcade.House(buildings), collector=CollectionHouse(buildings), store=HoardHouse(buildings);
            foreach(BuildingInfo b in buildings)
                if(b!=mill && b!=console && b!=collector && b!=store && HouseStyle.Valid(b.Style) &&
                    b.Kind==BuildingKind.House && b.Faction==FactionId.Wicked) return b;
            return null;
        }

        // Match FrontFence and SideFence in WorldGenerator.Suburb. The anchors on the
        // two side returns face inwards from the gap, opposite the neighbouring lot.
        public static bool ShopFence(BuildingInfo shop,int x,int z,int turns)
        {
            if(shop==null)return false;
            int col,row,front=HouseStyle.Turns(shop);
            HouseStyle.TileCell(shop.Style,front,shop.X,shop.Z,x,z,out col,out row);
            int distance=row-Depth(shop)+1;
            int direction=(turns-front+4)&3;
            if(direction==0)return distance==2 && col>=0 && col<Width(shop);
            if(distance<0 || distance>2)return false;
            return direction==3 && col==-1 || direction==1 && col==Width(shop);
        }

        public static string Display(BuildingInfo b,int u,int v)
        {
            if(v==Depth(b)-1)
            {
                if(u==Width(b)/2+1)return "clock";
                if(u==0)return "rifles";
                if(u==Width(b)/2)return "shelves";
                if(u==1)return "pawn_case";
                if(u==Width(b)-1 && Width(b)>5)return "speaker";
            }
            int aisle=b.Style==HouseStyle.Tee?2:0;
            if(u==Width(b)-1 && v==aisle)return "radios";
            if(u==0 && v==aisle)return "cabinet";
            if(b.Style==HouseStyle.Tee && v==0 && u==2)return "speaker";
            int counter=Depth(b)-3; // Leave a clear aisle for the broker, including four-tile homes.
            if(v==counter && u==Width(b)/2+1)return "counter_till";
            if(v==counter && u==Width(b)/2)return "counter";
            // Leave the entrance side open so customers can step around the counter.
            return null;
        }

        public const int AtmTarget = int.MinValue+3;

        // A cash machine is bolted to a wall. Only its open side is usable.
        public static bool AtMachine(TileMap map,float x,float z)
        {
            for(int tx=(int)x-2;tx<=(int)x+2;tx++)
            for(int tz=(int)z-2;tz<=(int)z+2;tz++)
            {
                if(!map.InBounds(tx,tz) || map.BlockAt(tx,tz)!=BlockType.Atm) continue;
                float nx,nz;
                Scenery.TurnOffset(0,-1,map.DataAt(tx,tz),out nx,out nz);
                float dx=x-tx-.5f,dz=z-tz-.5f;
                if(dx*nx+dz*nz>=-.05f && dx*dx+dz*dz<3.25f)return true;
            }
            return false;
        }

        public const int CanTarget = int.MinValue + 2;
        public static void CanTile(BuildingInfo house, out int x, out int z)
        {
            HouseStyle.CellTile(house.Style,HouseStyle.Turns(house),house.InX+1,house.InZ+1,0,2,out x,out z);
        }

        public static bool CanInReach(BuildingInfo house,int space,float x,float z)
        {
            if (house==null || house.Id!=space || house.Destroyed || house.OnFire) return false;
            int tx,tz;
            CanTile(house,out tx,out tz);
            float dx=x-tx-.5f,dz=z-tz-.5f;
            return dx*dx+dz*dz<=1.38f*1.38f;
        }

        // Leave a central aisle from the door to the keeper and a crossing in front of him.
        public static string HoardPile(BuildingInfo b,int u,int v)
        {
            int w=Width(b), back=Depth(b)-1;
            if (u==0 && v==back-2) return "can";
            if (v==back)
            {
                if (u==2) return "open";
                if (u==w-1) return "fridge";
                if (u==0) return "tower";
                return u==1 ? "tumble" : u==w-2 ? "trunk" : u%2==0 ? "tapes" : "archive";
            }
            if (b.Style==HouseStyle.Tee)
            {
                if (v==3 && u==2) return null;
                if (v==2 && u==4) return "spill";
                if (v==1 && u==4) return "wreck";
                if (v==0 && u==4) return null;
            }
            if (u==w/2 || v==back-2 && u>0 && u<w-1) return null;
            if (u==0) return v==0 ? "low" : v==back-1 ? "fan" : "books";
            if (u==w-1) return v==0 ? "books" : v==back-1 ? "wreck" : "spill";
            if (v==back-1) return u==1 ? "lean" : u<w/2 ? "books" : u==w-2 ? "records" : "open";
            if (b.Style==HouseStyle.Tee && v==1 && u==2) return "books";
            if (v==0) return u<w/2 ? "records" : "low";
            return null;
        }

        // Offset in the same local axes used by the quarter-turned art.
        public static void Offset(BuildingInfo b, int u, int v, out int dx, out int dz)
        {
            switch (HouseStyle.Turns(b))
            {
                case 1: dx = v; dz = -u; break;
                case 2: dx = -u; dz = -v; break;
                case 3: dx = -v; dz = u; break;
                default: dx = u; dz = v; break;
            }
        }

        public static int ShelfColumn(BuildingInfo b) { return Width(b) >= 6 ? 3 : 2; }

        public static bool Mill(BuildingInfo b, int x, int z)
        {
            if (b == null || b.Destroyed || b.OnFire) return false;
            int u,v;
            Local(b,x,z,out u,out v);
            return v == Depth(b)-1 && u == (b.Style == HouseStyle.Ell ? 5 : Width(b)-2) && Floor(b,x,z);
        }

        // The visible lino patch and its footfalls share one rotated footprint.
        public static bool Kitchen(BuildingInfo b,int u,int v)
        {
            if (b.Style==HouseStyle.None || v<Depth(b)-2) return false;
            return b.Style==HouseStyle.Ell ? u<2 : u>=Width(b)-2;
        }

        public static bool Floor(BuildingInfo b, int x, int z)
        {
            return b.FootprintContains(b.X + x - b.InX - 1, b.Z + z - b.InZ - 1);
        }

        // Local coordinates from the left corner of the front elevation, looking into the room.
        public static void Local(BuildingInfo b, int x, int z, out int u, out int v)
        {
            int a = x - b.InX - 1, d = z - b.InZ - 1;
            switch (HouseStyle.Turns(b))
            {
                case 1: u = b.H - 1 - d; v = a; break;
                case 2: u = b.W - 1 - a; v = b.H - 1 - d; break;
                case 3: u = d; v = b.W - 1 - a; break;
                default: u = a; v = d; break;
            }
        }

        public static int Width(BuildingInfo b) { return (HouseStyle.Turns(b) & 1) == 0 ? b.W : b.H; }
        public static int Depth(BuildingInfo b) { return (HouseStyle.Turns(b) & 1) == 0 ? b.H : b.W; }

        // Both the server hitbox and client model come from this sparse floor plan.
        public static string Furniture(BuildingInfo b, int u, int v)
        {
            int w = Width(b), back = Depth(b) - 1;
            if (b.Style == HouseStyle.None && b.Faction == FactionId.None)
            {
                if (v == back && u == 0) return "bench";
                if (v == back && u == w - 1) return "radio";
                if (u == 0 && v == 0) return "case";
                return null;
            }
            if (b.Style == HouseStyle.Ell)
            {
                if (v == back && u == 0) return "fridge";
                if (v == back && u == 1) return "stove";
                if (v == back && u == 5) return "bench";
                if (u == 0 && v == 0) return "radio";
                if (u == 5 && v == 2) return "case";
                return null;
            }
            if (v == back && u < 2) return u == 0 ? "sofa" : "cushion";
            if (v == back && u == w - 1) return "fridge";
            if (v == back && u == w - 2) return "stove";
            if (b.Style == HouseStyle.Tee)
            {
                if (v == 2 && u == 0) return "tv";
                if (v == 2 && u == 6) return "radio";
            }
            else if (u == 0 && v == 0) return "tv";
            return null;
        }
    }
}
