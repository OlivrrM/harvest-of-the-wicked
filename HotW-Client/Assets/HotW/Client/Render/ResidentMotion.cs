using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    // Five rows per resident. Stand, travel, melee, work and firearm.
    static class ResidentMotion
    {
        const int Cell = 84, Across = 24, Rows = 25;
        public const double ShotPoseTime = .52;
        static Texture2D _texture, _sawyer, _hoarder, _broker, _stoker, _stock;
        static Sprite[] _frames;
        static bool _loaded;

        static void Load()
        {
            _loaded = true;
            TextAsset page = Resources.Load<TextAsset>("HotW/Motion/residents");
            if (page == null) return;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(page.bytes) || tex.width != Across * Cell || tex.height != Rows * Cell)
            {
                Object.Destroy(tex);
                Debug.LogWarning("Invalid resident animation sheet.");
                return;
            }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            _texture = tex;
            _sawyer = ResidentSheet("sawyer");
            _hoarder = ResidentSheet("hoarder");
            _broker=ResidentSheet("broker"); _stoker=ResidentSheet("stoker");
            _stock=ResidentSheet("stock",12,6);
            _frames = new Sprite[(Rows+32) * 6];
        }

        static Texture2D ResidentSheet(string name,int rows=5,int columns=Across)
        {
            TextAsset asset=Resources.Load<TextAsset>("HotW/Motion/"+name);
            if(asset==null) return null;
            Texture2D sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if (!sheet.LoadImage(asset.bytes) || sheet.width!=columns*Cell || sheet.height!=rows*Cell)
            {
                Object.Destroy(sheet);
                return null;
            }
            sheet.filterMode=FilterMode.Point;
            sheet.wrapMode=TextureWrapMode.Clamp;
            sheet.Apply(false,true);
            return sheet;
        }

        public static Sprite Sample(ClientEntity e, double now, ref double stoppedAt)
        {
            if (!_loaded) Load();
            if (_frames == null) return null;
            int person = e.Def.ResidentVariant - EntityTypes.Resident;
            int row = 0, frame = 0;
            bool sorting=false;
            double hit = (now - e.SwingAt) / MeleeSim.SwingDuration(e.Cooldown);
            if (e.Stunned || e.Dying) stoppedAt = 0;
            else if (e.ReloadDuration > 0 && now < e.ReloadStart + e.ReloadDuration)
            {
                // Lower the gun, work at the belt and shoulder it again.
                double progress = (now - e.ReloadStart) / e.ReloadDuration;
                row = progress < .12 || progress > .88 ? 4 : 3;
                frame = row == 4 ? 0 : (int)(progress * 6);
                stoppedAt = 0;
            }
            else if (e.Warning != null)
            {
                double wind = (now - e.WarningStart) / e.Warning.Param;
                row = 2;
                frame = e.Warning.Action == EntityActionType.MeleeWindup ? (wind < .5 ? 0 : 1) : wind < .25 ? 0 : wind < .44 ? 1 : wind < .53 ? 2 : wind < .7 ? 3 : 4;
                stoppedAt = 0;
            }
            else if (now - e.ShotAt < ShotPoseTime)
            {
                row = 4;
                double t = (now - e.ShotAt) / (e.Def.Weapon == Items.ResidentUzi ? .16 : e.Def.Weapon == Items.ResidentAK ? .34 : .24);
                frame = t < .2 ? 1 : t < .42 ? 2 : t < .62 ? 3 : t < .8 ? 4 : t < 1 ? 5 : 0;
                stoppedAt = 0;
            }
            else if(e.TypeId==EntityTypes.PeonRunner && Time.time-e.TidyAt<1.15)
            {
                float age=Time.time-(float)e.TidyAt;
                sorting=_stock!=null && e.StockGesture>=0;
                row=sorting?e.StockGesture:3;
                frame=Mathf.Min(5,(int)(age*5.5f));
                // The glass tilts twice in quick succession before he catches it.
                if(e.StockGesture==3) frame=age<.10f?0:age<.23f?1:age<.38f?2:age<.52f?3:age<.83f?4:5;
                stoppedAt=now;
            }
            else if(e.TypeId==EntityTypes.Stoker && Time.time-e.FeedAt<.69)
            {
                row=3;
                frame=Mathf.Clamp(2+(int)((Time.time-e.FeedAt)*6),2,5);
                stoppedAt=now;
            }
            else if (hit < 1.46)
            {
                row = 2;
                frame = hit < .16 ? 0 : hit < .36 ? 1 : hit < .61 ? 2 : hit < .85 ? 3 : hit < 1.13 ? 4 : 5;
                stoppedAt = 0;
            }
            else if (EntityAnim.Has(e.Anim, EntityAnim.Moving))
            {
                sorting=_stock!=null && e.StockGesture>=0;
                row=sorting?6+e.StockGesture:1;
                frame = Mathf.FloorToInt(e.Walked * (person >= 3 ? 7.3f : 5.7f)) % 6;
                stoppedAt = 0;
            }
            else
            {
                if(_stock!=null && e.StockGesture>=0)
                {
                    sorting=true; row=e.StockGesture;frame=5;
                }
                else
                {
                if (stoppedAt == 0) stoppedAt = now;
                double pause = now - stoppedAt;
                if (e.TypeId!=EntityTypes.Broker && pause >= .32 && pause < 1.64)
                {
                    row = 3;
                    frame = (int)((pause - .32) / .22) % 6;
                }
                else frame = (int)((now + (e.Id % 7) * .13) * (4.1 + person * .32)) % 6;
                }
            }
            Texture2D custom=sorting?_stock:e.TypeId==EntityTypes.MillHand ? _sawyer :
                e.TypeId==EntityTypes.Hoarder ? _hoarder : e.TypeId==EntityTypes.Broker?_broker:e.TypeId==EntityTypes.Stoker?_stoker:null;
            int start=sorting?Rows+20:custom==null ? 5*person : custom==_sawyer ? Rows : custom==_broker?Rows+10:custom==_stoker?Rows+15:Rows+5;
            int index = (start+row)*6 + frame;
            if (_frames[index] == null)
            {
                int column=sorting ? frame : SpriteSet.DirRight*6+frame;
                int line=sorting ? 11-row : custom!=null ? 4-row : Rows-1-start-row;
                Rect rect = new Rect(column*Cell, line*Cell, Cell, Cell);
                _frames[index] = Sprite.Create(custom!=null ? custom : _texture, rect, new Vector2(.5f, 14f / Cell), 64, 0, SpriteMeshType.FullRect);
            }
            return _frames[index];
        }
    }
}
