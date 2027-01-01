using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>One world mix. The camera is 60 units overhead, so use ground distance
    /// from the listener and project onto camera right for the stereo position.</summary>
    internal sealed class CombatAudio
    {
        readonly WorldView view;
        readonly AudioSource insects, shout;
        readonly AudioSource dayAir, nightAir, roomAir;
        int lastDrip;
        float nextDistant, nextNearbyStep, nextDetection;
        BuildingInfo lastRoom;
        bool wasDark;
        static readonly int[] daylightSounds = { 1, 2, 4, 5, 6 };
        static readonly int[] nightSounds = { 1, 2, 3, 4, 5, 6, 7, 8 };
        int lastDistant;

        readonly AudioSource[] voices = new AudioSource[16];
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, int> last = new Dictionary<string, int>();
        readonly System.Random random = new System.Random();

        public CombatAudio(WorldView world, GameObject owner)
        {
            view = world;
            if (Object.FindObjectOfType<AudioListener>() == null)
                view.Rig.Cam.gameObject.AddComponent<AudioListener>();
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>("HotW/Combat")) clips[clip.name] = clip;
            insects = Dedicated(owner,"can-flies",true);
            shout = Dedicated(owner,"hoarder-shout",false);
            shout.volume=.6f;
            dayAir=Dedicated(owner,"air-day",true);
            nightAir=Dedicated(owner,"air-night",true);
            roomAir=Dedicated(owner,"air-room",true);
            for (int i = 0; i < voices.Length; ++i)
            {
                AudioSource voice = owner.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voices[i] = voice;
            }
        }

        AudioSource Dedicated(GameObject owner,string key,bool loop)
        {
            AudioSource source=owner.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.loop=loop;
            AudioClip clip;
            if(clips.TryGetValue(key,out clip)) source.clip=clip;
            return source;
        }

        public void SceneSound(string cue,Vector3 at,float gain)
        {
            Play(cue,at.x,at.z,gain);
        }

        public void RoofDrip(Vector3 at)
        {
            lastDrip=(lastDrip+random.Next(1,3))%3;
            SceneSound(lastDrip==0 ? "roof-drip" : "roof-drip-"+(lastDrip+1),at,.135f);
        }

        static void FadeAir(AudioSource source,float gain,float dt)
        {
            if(source.clip==null) return;
            source.volume=Mathf.MoveTowards(source.isPlaying?source.volume:0,gain,dt*.095f);
            if(source.volume>0 && !source.isPlaying) source.Play();
            else if(source.volume==0 && source.isPlaying) source.Stop();
        }

        public void Ambience(BuildingInfo room,float dt)
        {
            float dark=Mathf.SmoothStep(0,1,view.World.Cycle.Darkness(view.World.Now));
            bool inside=room!=null, night=dark>.53f;
            float env=GameClient.Instance.Settings.Environment;
            float air=env*(view.Console.Active?0:inside ? .13f : 1);
            FadeAir(dayAir,air*(1-dark)*.17f,dt);
            FadeAir(nightAir,air*dark*.23f,dt);
            FadeAir(roomAir,inside && !view.Console.Active ? .14f*env : 0,dt);
            // Distant sounds recur independently of the wind loops. They
            // belong to the environment rather than following the listener.
            if(lastRoom!=room || wasDark!=night || nextDistant==0)
            {
                lastRoom=room;
                wasDark=night;
                nextDistant=Time.time+3+(float)random.NextDouble()*4;
            }
            if(Time.time<nextDistant || view.Console.Active) return;
            float a=(float)random.NextDouble()*Mathf.PI*2;
            bool creak=inside && random.Next(3)!=0;
            float radius=creak ? 2 : 6.5f+3f*(float)random.NextDouble();
            float x=view.PlayerX+radius*Mathf.Sin(a), z=view.PlayerZ+radius*Mathf.Cos(a);
            if(creak) Play("air-creak",x,z,.08f,2,ambience:true);
            else
            {
                int[] pool=night ? nightSounds : daylightSounds;
                int cue;
                do { cue=pool[random.Next(pool.Length)]; } while(cue==lastDistant);
                lastDistant=cue;
                float gain=inside ? .11f : night ? .26f : .18f;
                Play("air-far-"+cue,x,z,gain,ambience:true);
            }
            nextDistant=Time.time+(inside?15:night?11:21)+(float)random.NextDouble()*16;
        }

        public void Detected(ClientEntity e)
        {
            if(e.Dying || e.Def==null || Time.time<nextDetection || view.Console.Active) return;
            string cue=e.TypeId==EntityTypes.WashedLarvae?"larva":e.TypeId==EntityTypes.Rat?"rat":e.TypeId==EntityTypes.Maggot?"grub":
                e.TypeId==EntityTypes.DitchHeron?"crow":e.TypeId==EntityTypes.StrayDog?"dog":
                e.Def.Kind==EntityKind.Pest?"wild":"human";
            Play("alert-"+cue,e.X,e.Z,.7f,2);
            nextDetection=Time.time+.16f;
        }

        string Surface(int x,int z,byte type)
        {
            BuildingInfo house=view.World.InteriorAt(x,z);
            if(house!=null && house.Kind==BuildingKind.House)
            {
                if(HouseStyle.Valid(house.Style))
                {
                    int u,v;
                    HousePlan.Local(house,x,z,out u,out v);
                    if(HousePlan.Kitchen(house,u,v)) return "tile";
                }
                return "boards";
            }
            switch(type)
            {
                case GroundType.Stone: case GroundType.Road: return "road";
                case GroundType.Grass: case GroundType.Lawn: return "grass";
                case GroundType.WoodFloor: return "boards";
                case GroundType.Snow: return "snow";
                case GroundType.Mud: return "mud";
                case GroundType.Sand: case GroundType.Ash: return "sand";
                default: return "earth";
            }
        }

        public void Footfalls(ClientEntity e,float now)
        {
            // Distance already drives the sprite walk. Discard time spent
            // standing, sliding after a hit, dashing or outside earshot.
            bool rat=e.TypeId==EntityTypes.Rat,dog=e.TypeId==EntityTypes.StrayDog;
            bool larva=e.TypeId==EntityTypes.WashedLarvae;
            if(!e.IsPlayer && !rat && !dog && !larva && (e.Def==null || e.Def.Kind!=EntityKind.Npc))return;
            float dx=e.X-view.PlayerX,dz=e.Z-view.PlayerZ,d2=dx*dx+dz*dz;
            if(view.Console.Active || d2>49 || !EntityAnim.Has(e.Anim,EntityAnim.Moving) ||
                EntityAnim.Has(e.Anim,EntityAnim.Dashing) || EntityAnim.Has(e.Anim,EntityAnim.Stunned))
            {
                e.FootReady=false;
                return;
            }
            int x=Mathf.FloorToInt(e.X),z=Mathf.FloorToInt(e.Z);
            TileMap map=view.World.Map;
            byte ground=map.GroundAt(x,z);
            if(ground==GroundType.Void) return;
            bool wet=map.Wading(e.X,e.Z);
            if(!e.FootReady)
            {
                e.LastFootDistance=e.Walked-.69f;
                e.FootReady=true;
                e.WetFeet=wet;
            }
            bool edge=wet!=e.WetFeet;
            if(!edge && (now<e.NextFootAt || e.Walked-e.LastFootDistance<(wet ? 1.02f : larva ? .94f : rat ? .76f : 1.28f)))return;
            e.WetFeet=wet;
            e.LastFootDistance=e.Walked;
            e.NextFootAt=now+(edge ? .24f : .164f);
            if(!e.IsLocal && now<nextNearbyStep) return;
            if(!e.IsLocal)nextNearbyStep=now+.13f;
            float gain=e.IsLocal ? .215f : (e.IsPlayer ? .17f : larva ? .21f : .125f)*(1-d2/49);
            gain*=.86f+.22f*(float)random.NextDouble();
            if(edge) Play(wet?"water-enter":"water-leave",e.X,e.Z,gain*1.3f);
            else
            {
                string key=wet?"wade":larva?"larva":rat?"scurry":dog?"paws":Surface(x,z,ground);
                Play("step-"+key,e.X,e.Z,gain,4);
            }
        }

        public void Shout(bool start)
        {
            if (start && shout.clip!=null) { shout.volume=.6f*GameClient.Instance.Settings.Effects; shout.Play(); }
            else if(shout.isPlaying) shout.Stop();
        }

        public void Flies(BuildingInfo room)
        {
            if (insects.clip==null) return;
            float level=0;
            if (room!=null && room==HousePlan.HoardHouse(view.World.Buildings) && !view.Console.Active)
            {
                int x,z;
                HousePlan.CanTile(room,out x,out z);
                Vector3 delta=new Vector3(x+.5f-view.PlayerX,0,z+.5f-view.PlayerZ);
                float distance=delta.magnitude;
                level=.165f*GameClient.Instance.Settings.Environment*Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.8f,.6f,distance));
                insects.panStereo=Mathf.Clamp(Vector3.Dot(view.Rig.Cam.transform.right,delta)*.32f,-.75f,.75f);
            }
            // A separate loop can't steal a combat voice or repeat on every frame.
            insects.volume=Mathf.MoveTowards(insects.isPlaying?insects.volume:0,level,Time.unscaledDeltaTime*2f);
            if(insects.volume>0 && !insects.isPlaying) insects.Play();
            if(insects.volume==0 && insects.isPlaying) insects.Stop();
        }

        public void Loot(LootSource source)
        {
            switch(source)
            {
                case LootSource.Remains: PlayInterface("loot-remains"); break;
                case LootSource.Dropped: PlayInterface("loot-dropped"); break;
                case LootSource.Reward: PlayInterface("loot-reward"); break;
                case LootSource.Timber: PlayInterface("loot-timber"); break;
            }
        }

        void Play(string key, float x, float z, float volume, int takes = 1, float delay = 0f, bool hardware = false, bool ambience = false)
        {
            if (!view.Local.Initialized || (!hardware && view.Console.Active)) return;
            Vector3 delta = new Vector3(x - view.PlayerX, 0, z - view.PlayerZ);
            float distance = delta.magnitude;
            if (distance >= 15f) return;
            ClientSettings settings = GameClient.Instance.Settings;
            float level = volume * (ambience ? settings.Environment : settings.Effects) * Mathf.Clamp01((15f - distance) / 13f);
            AudioSource slot = null;
            for (int i = 0; i < voices.Length; ++i)
            {
                AudioSource v = voices[i];
                if (!v.isPlaying) { slot = v; break; }
                if (v.volume < level && (slot == null || v.volume < slot.volume)) slot = v;
            }
            if (slot == null) return;
            if (takes > 1)
            {
                int previous;
                int take = last.TryGetValue(key, out previous) ?
                    (previous + random.Next(1, takes)) % takes : random.Next(takes);
                last[key] = take;
                key += "-" + (take + 1);
            }
            AudioClip clip;
            if (!clips.TryGetValue(key, out clip)) return;
            slot.clip = clip;
            slot.volume = level;
            slot.panStereo = Mathf.Clamp(Vector3.Dot(view.Rig.Cam.transform.right, delta) * .105f, -.7f, .7f);
            if (delay > 0f) slot.PlayDelayed(delay);
            else slot.Play();
        }

        // Packed at the same rate as the combat mix. Decode only the speaker in use.
        static readonly AudioClip[] syllables = new AudioClip[96];
        static byte[] bank;
        public void Letter(int role, char letter, int index)
        {
            const int frames=1664;
            int shape="aeiou".IndexOf(char.ToLowerInvariant(letter));
            if(shape<0)shape=5+(letter+index*3)%7;
            int id=role*12+shape;
            if (syllables[id]==null)
            {
                if (bank==null)
                {
                    TextAsset data=Resources.Load<TextAsset>("HotW/Voices");
                    if(data==null) return;
                    bank=data.bytes;
                }
                if (bank.Length < (id+1)*frames*2) return;
                float[] samples=new float[frames];
                for(int j=0;j<frames;j++)
                {
                    int i=(id*frames+j)*2;
                    samples[j]=unchecked((short)(bank[i]|(bank[i+1]<<8)))/32768f;
                }
                AudioClip clip=AudioClip.Create("Breath "+id,frames,1,11025,false);
                clip.SetData(samples,0);
                syllables[id]=clip;
            }
            const string key="voice";
            clips[key]=syllables[id];
            Play(key,view.PlayerX,view.PlayerZ,.245f);
        }

        public void Outside(string cue,float x,float z,float gain)
        {
            Play(cue,x,z,gain,ambience:cue=="barrel" || cue=="wire" || cue=="embers" || cue=="pawn-tick" || cue=="pawn-tock");
        }

        float _lastAtmKey=-1f, _lastAtmResult=-1f;
        public void PlayInterface(string cue)
        {
            // Rate-limit only the speaker. Transactions and screen pulses remain immediate.
            float now=Time.unscaledTime;
            if (cue=="atm-key")
            {
                float elapsed=now-_lastAtmKey;
                if (elapsed<.085f) return;
                _lastAtmKey=now;
                Play(cue,view.PlayerX,view.PlayerZ,elapsed<.38f?.13f:.25f,4);
                return;
            }
            if (cue.StartsWith("atm-"))
            {
                float elapsed=now-_lastAtmResult;
                if (elapsed<.16f) return;
                _lastAtmResult=now;
                Play(cue,view.PlayerX,view.PlayerZ,elapsed<.58f?.24f:.50f);
                return;
            }
            Play(cue, view.PlayerX, view.PlayerZ, .54f);
        }

        // Only the hardware can still be heard over the cartridge and camera pan.
        // Listen for the server response. A button press alone cannot seat a cartridge.
        DialogMsg _deck;
        float _nextSwitch;
        void Deck(string action, float level)
        {
            Play("console-"+action,view.PlayerX,view.PlayerZ,level,hardware:true);
        }

        public void ConsoleSelection()
        {
            if (_deck==null || _deck.Playing || Time.unscaledTime<_nextSwitch) return;
            Deck("select",.33f);
            _nextSwitch=Time.unscaledTime+.072f;
        }

        public void ConsoleResponse(DialogMsg message)
        {
            DialogMsg old=_deck;
            _deck=message.NpcId==Arcade.Target && message.Options.Count>0 ? message : null;
            if (_deck==null)
            {
                if (old!=null) Deck(old.Playing ? "stop" : "close",.44f);
                return;
            }
            if (old!=null && old.Revision==message.Revision) return;
            if (_deck.Playing) Deck("power",.54f);
            else if (old==null) Deck("open",.46f);
            else if (old.Playing) Deck("stop",.49f);
            else if (_deck.Cartridge!=old.Cartridge || _deck.Text==Arcade.Seated)
            {
                if (old.Cartridge==0) Deck("insert",.51f);
                else if (_deck.Cartridge==0) Deck("eject",.52f);
                else Deck("swap",.51f);
            }
            else if (!string.IsNullOrEmpty(_deck.Text)) Deck("jam",.44f);
        }

        public void Reload(ClientEntity e)
        {
            Play("reload",e.X,e.Z,.52f);
        }

        public void GroundDrop(ItemDef item)
        {
            Play("ground-drop",view.PlayerX,view.PlayerZ,.62f);
            HandleItem(item,false,.026f);
        }

        public void HandleItem(ItemDef d, bool lift, float delay)
        {
            if (d == null) return;
            string key = d.SoundMaterial.ToString().ToLowerInvariant() + (lift ? "-lift" : "-place");
            Play(key,view.PlayerX,view.PlayerZ,lift ? .42f : .55f,1,delay);
        }

        // The inventory is server authoritative. Remember the destination to
        // play only the dragged item on a swap. Failed moves produce no clink.
        readonly ushort[] expected = new ushort[InventoryLayout.Total];

        public void ExpectMove(int from, int to)
        {
            if (!InventoryLayout.IsValid(from)) return;
            expected[from] = 0;
            if (InventoryLayout.IsValid(to)) expected[to] = view.World.Inventory.Get(from).Id;
        }

        public void InventoryChanged(InventoryMsg before, InventoryMsg after)
        {
            int count = 0;
            int materials = 0;
            for (int i=0;i<after.Slots.Length;i++)
            {
                ItemStack item = after.Get(i), old = before.Get(i);
                if (item.IsEmpty || (old.Id == item.Id && old.Count >= item.Count)) continue;
                bool moved = expected[i] == item.Id;
                expected[i] = 0;
                // The eject spring already covers the returned cartridge.
                if (item.Id==before.ConsoleCartridge && before.ConsoleCartridge!=after.ConsoleCartridge) continue;
                if (!moved)
                {
                    // Positive net counts include partial stacks and Take All.
                    int gained=0;
                    for (int j=0;j<after.Slots.Length;j++)
                    {
                        if (after.Get(j).Id == item.Id) gained += after.Get(j).Count;
                        if (before.Get(j).Id == item.Id) gained -= before.Get(j).Count;
                    }
                    if (gained <= 0) continue;
                }
                ItemDef def = item.Def;
                if (def == null) continue;
                int bit = 1 << (int)def.SoundMaterial;
                if ((materials & bit) != 0) continue;
                materials |= bit;
                HandleItem(def,false,.062f * count++);
            }
        }

        public void Wood(float x, float z, bool fell, bool precise)
        {
            Play("chop",x,z,.76f,2);
            if (precise) Play("knot",x,z,.57f);
            if (fell) Play("timber",x,z,.9f);
        }

        public void Mill(float x, float z) { Play("mill",x,z,.75f); }

        public void LevelPulse(ClientEntity e)
        {
            Play("level-pulse",e.X,e.Z,e.IsLocal ? .63f : .34f);
        }

        public void React(ClientEntity e, bool death)
        {
            if(death && e.IsLocal) Play("last-breath",e.X,e.Z,.71f);
            string voice = e.IsWickedPlayer ? "wicked" : e.TypeId == EntityTypes.Rat ? "rat" :
                e.TypeId == EntityTypes.StrayDog ? "stray" :
                e.TypeId == EntityTypes.WashedLarvae ? "larva" :
                e.TypeId == EntityTypes.DitchHeron ? "heron" :
                e.TypeId == EntityTypes.Maggot ? "grub" : null;
            if (voice == null) return;
            // A shotgun burst or several hits in one snapshot must not sum
            // identical samples at full volume on the same actor.
            if (!death && Time.time < e.NextHurtSound) return;
            e.NextHurtSound = Time.time + .08f;
            Play(voice + (death ? "-death" : "-hit"), e.X, e.Z, death ? .88f : .77f);
        }

        public void Attack(ClientEntity e, ItemDef weapon, byte action)
        {
            if (weapon == null) return;
            float x = e.X, z = e.Z;
            switch (action)
            {
                case EntityActionType.Backhand:
                case EntityActionType.MeleeSwing:
                    switch (weapon.Style)
                    {
                        case MeleeStyle.Bite:
                            string bite = e.TypeId == EntityTypes.WashedLarvae ? "pincer" : e.TypeId == EntityTypes.Maggot ? "grub-bite" :
                                e.TypeId == EntityTypes.StrayDog ? "stray-bite" : "bite";
                            Play(bite, x, z, .72f, 2);
                            break;
                        case MeleeStyle.Rake: Play(weapon.Id == Items.HeronBill ? "heron-strike" : "rake", x, z, .70f, 2); break;
                        case MeleeStyle.Scratch: Play("scratch", x, z, .70f, 2); break;
                        default:
                            if (e.TypeId == EntityTypes.Rat) Play("swipe", x, z, .70f, 2);
                            else if (Items.MotionFor(weapon.Id) == WeaponMotion.Axe) Play("axe", x, z, .71f, 2);
                            else Play("knife-swipe", x, z, .64f, 3);
                            break;
                    }
                    break;
                case EntityActionType.DashStart: Play("knife-dash", x, z, .75f, 2); break;
                case EntityActionType.PistolWhip: Play("whip", x, z, .73f); break;
                case EntityActionType.Fire:
                    switch (Items.MotionFor(weapon.Id))
                    {
                        case WeaponMotion.Smg: Play("smg", x, z, .58f, 2); break;
                        case WeaponMotion.Rifle: Play("rifle", x, z, .74f, 2); break;
                        default: Play("pistol-shot", x, z, .71f, 3); break;
                    }
                    break;
                case EntityActionType.OrbBolt: Play("orb-bolt", x, z, .64f, 3); break;
                case EntityActionType.CastRelease: Play("orb-cast", x, z, .76f, 2); break;
            }
        }

        // Use the warning's clock, including network age. Interrupts and death
        // remove the warning, so a cancelled special never plays its landing.
        public void Warning(ClientEntity e, float now)
        {
            EntityActionMsg m = e.Warning;
            if (m == null || m.Action == EntityActionType.MeleeWindup) return;
            float elapsed = now - e.WarningStart;
            bool landed = elapsed >= m.Param;
            if (!e.WarningSound && !landed)
            {
                string cue;
                switch (m.Action)
                {
                    case EntityActionType.Spit:
                        if (elapsed < Balance.SpitWindup) return;
                        cue = m.TripleSpit ? "larva-spit" : "spit"; break;
                    case EntityActionType.Throw:
                    case EntityActionType.Volley:
                        if (elapsed < m.Param * .43f) return;
                        cue = m.Action == EntityActionType.Throw ? "throw" : "volley"; break;
                    case EntityActionType.Lunge: cue = "lunge-ready"; break;
                    case EntityActionType.Shove: cue = "brace"; break;
                    case EntityActionType.Pulse: cue = "pulse-ready"; break;
                    default: return;
                }
                e.WarningSound = true;
                Play(cue, m.FromX, m.FromZ, .68f);
            }
            if (!landed) return;
            // DrawWarning consumes the mark this frame. One cluster for a volley.
            switch (m.Action)
            {
                case EntityActionType.Lunge: Play("lunge", m.FromX, m.FromZ, .82f); break;
                case EntityActionType.Shove: Play("shove", m.ToX, m.ToZ, .84f); break;
                case EntityActionType.Pulse: Play("pulse", m.ToX, m.ToZ, .8f); break;
                case EntityActionType.Throw: Play("throw-land", m.ToX, m.ToZ, .73f); break;
                case EntityActionType.Volley: Play("volley-land", m.ToX, m.ToZ, .75f); break;
                case EntityActionType.Spit: Play(m.TripleSpit ? "larva-spit-land" : "spit-land", m.ToX, m.ToZ, .78f); break;
            }
        }
    }
}
