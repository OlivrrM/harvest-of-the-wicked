using HotW.Shared;
using UnityEngine;

namespace HotW.Client
{
    // Six columns of pre-rendered poses, with the same bottom pivot as the sheet.
    static class CreatureMotion
    {
        static Sprite[] _stray, _maggot, _rat, _heron;

        // A pair of bounds per scanline captures the actual pose, including
        // the tail and beak. Do not retain a readable copy of the whole atlas.
        static readonly System.Collections.Generic.Dictionary<Sprite,byte[]> _edges =
            new System.Collections.Generic.Dictionary<Sprite,byte[]>();

        internal static void Remember(Sprite frame,Color32[] pixels,int stride)
        {
            Rect r=frame.rect;
            byte[] edges=new byte[2*(int)r.height];
            for(int y=0;y<r.height;y++)
            {
                int i=((int)r.y+y)*stride+(int)r.x;
                edges[y*2]=255;
                for(int x=0;x<r.width;x++)
                {
                    if(pixels[i+x].a<60) continue;
                    if(edges[y*2]==255) edges[y*2]=(byte)x;
                    edges[y*2+1]=(byte)(x+1);
                }
            }
            _edges[frame]=edges;
        }

        public static bool Contains(Sprite frame,float u,float v,float padX,float padY)
        {
            byte[] edges;
            if(!_edges.TryGetValue(frame,out edges)) return true;
            Rect r=frame.rect;
            int first=Mathf.Max(0,Mathf.FloorToInt((v-padY)*r.height));
            int last=Mathf.Min(edges.Length/2-1,Mathf.FloorToInt((v+padY)*r.height));
            for(int y=first;y<=last;y++)
                if(edges[2*y]!=255 && (u+padX)*r.width>=edges[2*y] && (u-padX)*r.width<=edges[2*y+1])return true;
            return false;
        }

        static Sprite[] Load(string key, int width, int rows)
        {
            TextAsset image = Resources.Load<TextAsset>("HotW/Motion/" + key);
            if (image == null) return new Sprite[0];
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(image.bytes) || tex.width != width * 6 || tex.height != rows * 64)
            {
                Object.Destroy(tex);
                return new Sprite[0];
            }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels=tex.GetPixels32();
            Sprite[] frames = new Sprite[rows * 6];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(tex, new Rect(i % 6 * width, (rows - 1 - i / 6) * 64, width, 64),
                    new Vector2(.5f, 0f), 64, 0, SpriteMeshType.FullRect);
            foreach(Sprite frame in frames) Remember(frame,pixels,tex.width);
            tex.Apply(false,true);
            return frames;
        }

        public static Sprite Sample(ClientEntity e, double now, SpriteSet set)
        {
            bool grub = set.Key == "maggot";
            Sprite[] frames = set.Key == "ditch_heron" ? (_heron ?? (_heron = Load("ditch_heron", 144, 4)))
                : set.Key == "rat" ? (_rat ?? (_rat = Load("rat", 144, 3)))
                : grub ? (_maggot ?? (_maggot = Load("maggot", 96, 4)))
                : (_stray ?? (_stray = Load("stray", 80, 3)));
            if (frames.Length == 0) return null;
            return frames[Pose(e, now, set, grub)];
        }

        public static int SpitFrame(float elapsed)
        {
            return Mathf.Clamp((int)(elapsed / Balance.SpitWindup * 4.5f), 0, 3);
        }

        public static bool Striking(ClientEntity e, double now)
        {
            double recovery = e.TypeId == EntityTypes.DitchHeron && e.Def != null && e.Def.Weapon == Items.HeronBill &&
                e.BillHitAt != e.SwingAt ? .92 : .18;
            return now - e.SwingAt < MeleeSim.SwingDuration(e.Cooldown) + recovery;
        }

        static int Pose(ClientEntity e, double now, SpriteSet set, bool grub)
        {
            if (e.Stunned) return 0;
            if (e.Warning != null)
            {
                double wind = (now - e.WarningStart) / e.Warning.Param;
                if (set.Key == "ditch_heron" && e.Warning.Action == EntityActionType.MeleeWindup)
                    return wind < .26 ? 12 : wind < .57 ? 13 : wind < .82 ? 18 : 19;
                if (grub && e.Warning.Action == EntityActionType.Spit)
                {
                    double launch = now - e.WarningStart - Balance.SpitWindup;
                    if (launch < 0) return 18 + SpitFrame((float)(now - e.WarningStart));
                    return launch < .105 ? 22 : launch < .25 ? 23 : 0;
                }
                if (e.Warning.Action == EntityActionType.MeleeWindup) return wind < .55 ? 12 : 13;
                return wind < .42 ? 12 : 13;
            }
            double t = (now - e.SwingAt) / MeleeSim.SwingDuration(e.Cooldown);
            if (set.Key == "ditch_heron")
            {
                if (Striking(e,now))
                {
                    if (t < .32) return 14;
                    if (t < MeleeSim.RakeContact) return 15;
                    if (!Striking(e,now+.12)) return 17;
                    if (t < 1.18) return 16;
                    // Heel kicks and wing tugs pivot on a fixed bill tip.
                    return 20 + ((int)((now-e.SwingAt)*11) % 4);
                }
                if (EntityAnim.Has(e.Anim, EntityAnim.Moving))
                    return 6 + Mathf.FloorToInt(e.Walked * 3.5f) % 6;
                int tick = Mathf.FloorToInt((float)(now + e.Id % 17) * 6) % 48;
                if (tick >= 44) return tick == 44 || tick == 47 ? 5 : 4;
                return Mathf.Abs(3 - (tick / 3) % 6);
            }
            if (set.Key == "rat")
            {
                // The first two poses are the telegraphed windup above.
                if (t < 1.35) return t < .28 ? 14 : t < .74 ? 15 : t < 1.03 ? 16 : 17;
                if (EntityAnim.Has(e.Anim, EntityAnim.Moving))
                    return 6 + Mathf.FloorToInt(e.Walked * 3.5f) % 6;
                return Mathf.FloorToInt((float)(now + (e.Id % 7) * .17) * 4.5f) % 6;
            }
            if (t < .36 && e.LastAction == EntityActionType.MeleeSwing) return 13;
            // Open, snap on the shared contact frame and land heavily.
            if (t < 1.62)
                return 12 + (t < .16 ? 0 : t < .36 ? 1 : t < MeleeSim.BiteContact ? 2 : t < .92 ? 3 : t < 1.21 ? 4 : 5);
            if (EntityAnim.Has(e.Anim, EntityAnim.Moving))
                return 6 + Mathf.FloorToInt(e.Walked * (grub ? 5f : 3f) / Mathf.Max(.05f, set.WalkStride)) % 6;
            float period = set.StandFrameTime / (e.HpFraction < .5f ? Mathf.Max(1f, set.LowHealthSpeedup) : 1f);
            return Mathf.FloorToInt((float)(now + (e.Id % 7) * .13) * 3 / Mathf.Max(.05f, period)) % 6;
        }
    }
}
