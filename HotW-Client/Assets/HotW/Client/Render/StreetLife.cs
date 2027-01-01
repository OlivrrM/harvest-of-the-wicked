using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    // Local scenery only. No simulation ticks, targetable entities or random gameplay state.
    sealed partial class StreetLife
    {
        readonly ClientWorld _world;
        readonly BuildingModels _models;
        readonly BuildingInfo _leak;
        readonly Mesh _body, _head, _wing;
        readonly Transform _parent;
        readonly Bird[] _birds = new Bird[2];

        sealed class Bird
        {
            public BuildingInfo Home;
            public Transform Body, Head, Left, Right;
            public bool Visible;
            public Vector3 Start, Heading;
            public float Next, Depart;
            public bool Present, Ground, Departed;
            public int Visit;
        }

        public StreetLife(ClientWorld world, BuildingModels models, Transform parent)
        {
            _world = world;
            _models = models;
            _parent = parent;
            _body = WorldProp.Bake("hush_crow");
            _head = WorldProp.Bake("hush_head");
            _wing = WorldProp.Bake("hush_wing");
            BuildingInfo first = null;
            for (int i = 0; i < world.Buildings.Count; i++)
            {
                BuildingInfo b = world.Buildings[i];
                if (b.Kind != BuildingKind.House || !HouseStyle.Valid(b.Style)) continue;
                if (first == null) first = b;
                if (b.Style == HouseStyle.Tee && _leak == null) _leak = b;
                int slot = b.Style == HouseStyle.Box ? 0 : 1;
                if (_birds[slot] == null) _birds[slot] = new Bird { Home = b, Ground = slot == 1, Next = Time.time + slot * 4 };
            }
            if (_leak == null) _leak = first;
        }

        public void Draw(EffectBatch batch, LightField light, Camera camera, float x, float z, CombatAudio audio)
        {
            float time = Time.time;
            for (int i = 0; i < _birds.Length; i++)
                if (_birds[i] != null) _birds[i].Visible = false;
            DrawScene(batch, light, camera, x, z, time, audio);
            for (int i = 0; i < _birds.Length; i++)
            {
                Bird b = _birds[i];
                if (b != null && b.Body != null && b.Body.gameObject.activeSelf != b.Visible)
                    b.Body.gameObject.SetActive(b.Visible);
            }
        }

        public float AtmPulse=-5;
        bool _insideShop;
        float _nextBarrel;
        float _nextTick;
        bool _tock;

        void ShopStreet(EffectBatch batch,float x,float z,float t,CombatAudio audio)
        {
            BuildingInfo shop=HousePlan.PawnHouse(_world.Buildings);
            if(shop!=null && !shop.Destroyed && _world.IsNight)
            {
                // Pull only toward the camera to clear the opaque shade without screen drift.
                Vector3 lamp=BuildingRenderer.PawnLamp(shop)-batch.CameraForward*.245f;
                batch.Billboard(lamp,.29f,EffectBatch.CellGlow,new Color32(255,196,106,242),EffectBatch.Additive);
                batch.Billboard(lamp,1.07f,EffectBatch.CellGlow,new Color32(226,142,63,91),EffectBatch.Additive);
            }
            float best=23;
            int bx=0,bz=0;
            for(int a=(int)x-5;a<=(int)x+5;a++)
            for(int b=(int)z-5;b<=(int)z+5;b++)
            {
                byte block=_world.Map.BlockAt(a,b);
                if(block==BlockType.FireDrum)
                {
                    float dist=(a+.5f-x)*(a+.5f-x)+(b+.5f-z)*(b+.5f-z);
                    if(dist<best){best=dist;bx=a;bz=b;}
                }
                else if(block==BlockType.Atm)
                {
                    float age=t-AtmPulse;
                    int turns=_world.Map.DataAt(a,b);
                    Vector3 screen=new Vector3(a+.5f,1.19f,b+.5f)+WorldArt.TurnQuarter(new Vector3(-.085f,0,-.236f),turns);
                    float pulse=age<.42f?1-age/.42f:0;
                    float hum=.84f+.08f*Mathf.Sin(t*41f)+.08f*Mathf.Sin(t*17f);
                    batch.Billboard(screen,.42f,EffectBatch.CellGlow,new Color32(145,159,85,(byte)(hum*(48+pulse*131))),EffectBatch.Additive);
                    if(pulse>0)
                    {
                        Vector3 slot=screen+WorldArt.TurnQuarter(new Vector3(.08f,-.53f,-.042f),turns);
                        Vector3 end=WorldArt.TurnQuarter(new Vector3(.125f,0,0),turns);
                        batch.Streak(slot-end,slot+end,.031f,EffectBatch.CellSolid,new Color32(185,159,87,(byte)(172*pulse)),EffectBatch.Additive);
                    }
                }
            }
            if(best<23 && t>_nextBarrel)
            {
                _nextBarrel=t+.81f;
                audio.Outside("barrel",bx+.5f,bz+.5f,.19f*(1-best/23));
            }
        }

        void ShopClock(BuildingInfo room,float time,CombatAudio audio)
        {
            if(time<_nextTick) return;
            int tx,tz;
            HouseStyle.CellTile(room.Style,HouseStyle.Turns(room),room.InX+1,room.InZ+1,HousePlan.Width(room)/2+1,0,out tx,out tz);
            audio.Outside(_tock?"pawn-tock":"pawn-tick",tx+.5f,tz+.5f,.23f);
            _tock=!_tock;
            _nextTick=time+1f;
        }

        void DrawScene(EffectBatch batch, LightField light, Camera camera, float x, float z, float time, CombatAudio audio)
        {
            if(!light.Indoors)_insideShop=false;
            if (light.Indoors)
            {
                BuildingInfo room = light.Interior;
                if (room != null && room.Kind == BuildingKind.House && !room.OnFire)
                {
                    if (room==HousePlan.HoardHouse(_world.Buildings)) CanFlies(batch,room,time);
                    else if(room==HousePlan.PawnHouse(_world.Buildings))
                    {
                        if(!_insideShop)audio.PlayInterface("pawn-bell");
                        _insideShop=true;
                        ShopClock(room,time,audio);
                        foreach(ClientEntity e in _world.Entities.Values)
                        {
                            float age=time-(float)e.TidyAt;
                            if(e.Dying || age<.23f || age>1.29f || (e.StockGesture!=3 && e.StockGesture!=4))continue;
                            for(int n=0;n<4;n++)
                            {
                                float f=(age-.23f-.096f*n)*1.63f;
                                if(f<0 || f>1)continue;
                                Vector3 p=new Vector3(e.X,.79f,e.Z)+batch.CameraRight*((n%2==0?-1:1)*(.14f+f*.24f));
                                p+=batch.CameraUp*(f*.46f-f*f*.63f+.08f*(n%3));
                                batch.Streak(p,p+batch.CameraUp*.043f,.026f,EffectBatch.CellSolid,
                                    new Color32(181,199,184,(byte)(230*(1-f))),EffectBatch.Alpha);
                            }
                        }
                    }
                    else Television(batch, room, time);
                    Vector3 window = Vector3.Lerp(Window(room,room==HousePlan.CollectionHouse(_world.Buildings)), LightField.RoomCentre(room), light.Bulb);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = time * .64f + i * 1.73f;
                        Vector3 mote = window + WorldArt.TurnQuarter(new Vector3(.44f * Mathf.Sin(a),
                            .52f + .33f * Mathf.Sin(1.4f * a), -.59f + .42f * Mathf.Cos(.71f * a)), HouseStyle.Turns(room));
                        batch.Billboard(mote, .026f, EffectBatch.CellDot,
                            new Color32(255, 220, 163, (byte)(44 * (1 + Mathf.Cos(a * 2)))), EffectBatch.Alpha);
                    }
                }
                if (_leak != null && light.Interior == _leak && !_leak.OnFire)
                    Drip(batch, _leak, time, audio);
                return;
            }
            ShopStreet(batch,x,z,time,audio);
            Power(batch,x,z,time,audio);
            Vector3 viewer = new Vector3(x, 0, z);
            for (int i = 0; i < _birds.Length; i++)
            {
                Bird bird = _birds[i];
                if (bird == null || time < bird.Next) continue;
                BuildingInfo b = bird.Home;
                if (!bird.Present && (b.Destroyed || b.OnFire || Mathf.Abs(x - b.DoorX) > 21 || Mathf.Abs(z - b.DoorZ) > 21)) continue;
                if (b.Destroyed || b.OnFire) bird.Depart = Mathf.Min(time, bird.Depart);
                if (!bird.Present)
                {
                    if (!_world.FootprintLoaded(b)) continue;
                    if (!Perch(bird, viewer)) { bird.Next = time + 6f; continue; }
                    bird.Present = true;
                    bird.Departed=false;
                    bird.Depart = time + 9f + (b.Id + bird.Visit * 7) % 10;
                }
                Vector3 delta = viewer - bird.Start;
                delta.y = 0;
                if (delta.sqrMagnitude < (bird.Ground ? 8f : 12f)) bird.Depart = Mathf.Min(time, bird.Depart);
                float fly = time - bird.Depart;
                if(!bird.Departed && fly>=0)
                {
                    bird.Departed=true;
                    if(fly<.25f) audio.SceneSound("perch-flight",bird.Start,.33f);
                }
                // Rise into level flight. Keep the full silhouette until even the
                // outer wing has left the actual viewport, including manual zoom.
                float t = Mathf.Max(0, fly);
                float distance = t < 2f ? t * (2.4f + t) : 8.8f + 6.4f * (t - 2f);
                Vector3 p = bird.Start + bird.Heading * distance + Vector3.up * (5f * (1 - Mathf.Exp(-.6f * t)));
                Vector3 screen = camera.WorldToViewportPoint(p);
                float pad = .95f / (2 * camera.orthographicSize);
                if (fly > 0 && (screen.x < -pad / camera.aspect || screen.x > 1 + pad / camera.aspect ||
                    screen.y < -pad || screen.y > 1 + pad))
                {
                    bird.Present = false;
                    bird.Ground = !bird.Ground;
                    bird.Next = time + 18f + (b.Id + bird.Visit++ * 11) % 20;
                    continue;
                }
                if (fly < 0 && !light.IsVisible(p.x, p.z)) continue;
                // Advance joints at ten poses per second, independent of the path.
                float poseTime = Mathf.Floor(time * 10f) * .1f;
                float peck = bird.Ground && fly < 0 ? Mathf.Pow(Mathf.Max(0, Mathf.Cos(poseTime * 4.2f)), 8) : 0;
                if (bird.Ground && t < .65f)
                    batch.Ground(p.x, p.z, .025f, .28f, .21f, 0, EffectBatch.CellGlow, new Color32(0,0,0,(byte)(130*(1-t/.65f))), EffectBatch.Alpha);
                Crow(batch, bird, p, peck, Mathf.Floor(fly * 10f) * .1f, poseTime);
            }
        }

        static void CanFlies(EffectBatch batch,BuildingInfo room,float time)
        {
            int x,z;
            HousePlan.CanTile(room,out x,out z);
            Vector3 tin=new Vector3(x+.5f,.68f,z+.5f);
            // Slow, broken wisps of sickly vapour. Keep the flies on a faster stepped clock.
            float t=Mathf.Floor(time*12f)/12f;
            for(int i=0;i<3;i++)
            {
                float age=Mathf.Repeat(t*.53f+i*.34f,1f);
                for(int j=0;j<4;j++)
                {
                    float u=age-j*.047f;
                    if(u<0) continue;
                    Vector3 p=tin+new Vector3(.067f*Mathf.Sin(9*u+i*3)+.074f*u,
                        .55f*u,.053f*Mathf.Cos(12*u+i*2));
                    batch.Billboard(p,.046f+.059f*u,EffectBatch.CellDot,
                        new Color32(145,165,55,(byte)(54*Mathf.Sin(u*Mathf.PI))),EffectBatch.Alpha);
                }
            }
            for(int i=0;i<6;i++)
            {
                float a=t*(3.7f+.43f*i)+i*4, radius=.198f+.089f*Mathf.Sin(3*a+i);
                Vector3 p=tin+new Vector3(radius*Mathf.Cos(a),.099f+.12f*Mathf.Sin(1.73f*a),radius*Mathf.Sin(a));
                batch.Billboard(p,.038f,EffectBatch.CellSolid,new Color32(13,9,6,245),EffectBatch.Alpha);
                if(Mathf.Sin(7*a)>.2f) batch.Billboard(p+Vector3.up*.021f,.02f,EffectBatch.CellSolid,
                    new Color32(192,176,134,165),EffectBatch.Alpha);
            }
        }

        public BuildingInfo Video;
        void Television(EffectBatch batch, BuildingInfo room, float time)
        {
            if (room == Video) return;
            if (room.Style != HouseStyle.Tee && room.Style != HouseStyle.Box) return;
            int turn = HouseStyle.Turns(room);
            int v = room.Style == HouseStyle.Tee ? 2 : 0;
            Vector3 tile = new Vector3(room.InX + room.InW * .5f, 0, room.InZ + room.InH * .5f)
                + WorldArt.TurnQuarter(new Vector3((1 - HousePlan.Width(room)) * .5f, 0,
                    v + (1 - HousePlan.Depth(room)) * .5f), turn);
            if (_world.Map.BlockAt(Mathf.FloorToInt(tile.x), Mathf.FloorToInt(tile.z)) != BlockType.Crate) return;
            // den_tv sits against the front wall facing into the room.
            Vector3 p = tile + WorldArt.TurnQuarter(new Vector3(-.05f, .75f, -.234f), turn + 2 & 3);
            Vector3 right = WorldArt.TurnQuarter(new Vector3(.229f, 0, 0), turn + 2 & 3);
            Vector3 up = Vector3.up * .165f;
            int frame = Mathf.FloorToInt(time * 12) & 15;
            float u = frame % 4 * .25f, y = frame / 4 * .25f;
            batch.QuadUv(p - right - up, p - right + up, p + right + up, p + right - up,
                u, y, u + .25f, y + .25f, new Color32(255, 255, 255, 255), EffectBatch.Television);
        }

        bool Perch(Bird bird, Vector3 viewer)
        {
            BuildingInfo b = bird.Home;
            int turn = HouseStyle.Turns(b);
            Vector3 door = new Vector3(b.DoorX + .5f, 0, b.DoorZ + .5f);
            float side = (bird.Visit & 1) == 0 ? 1 : -1;
            bird.Heading = WorldArt.TurnQuarter(new Vector3(side * .56f, 0, -.83f), turn);
            if (!bird.Ground)
            {
                bird.Start = door + WorldArt.TurnQuarter(new Vector3(-side * .83f, 0, 1.45f), turn);
                bird.Start.y = BuildingRenderer.RoofHeightAt(_models, b, bird.Start.x, bird.Start.z);
                return bird.Start.y > .1f;
            }
            for (int k = 0; k < 12; k++)
            {
                Vector3 p = door + WorldArt.TurnQuarter(new Vector3((k % 2 == 0 ? side : -side) * (1.4f + k / 6),
                    0, -1.3f - k / 2 % 3), turn);
                int tx = Mathf.FloorToInt(p.x), tz = Mathf.FloorToInt(p.z);
                byte g = _world.Map.GroundAt(tx, tz);
                if ((g == GroundType.Lawn || g == GroundType.Grass || g == GroundType.Dirt) &&
                    _world.Map.BlockAt(tx, tz) == BlockType.None && (viewer - p).sqrMagnitude > 9f)
                {
                    bird.Start = p;
                    return true;
                }
            }
            return false;
        }

        void Crow(EffectBatch batch, Bird bird, Vector3 p, float peck, float fly, float time)
        {
            if (_body == null || _head == null || _wing == null) return;
            if (bird.Body == null)
            {
                bird.Body = WorldProp.Attach(_parent, _body);
                bird.Head = WorldProp.Attach(bird.Body, _head);
                bird.Left = WorldProp.Attach(bird.Body, _wing);
                bird.Right = WorldProp.Attach(bird.Body, _wing);
                bird.Left.localScale = new Vector3(-1, 1, 1);
                bird.Left.localPosition = new Vector3(-.067f, .21f, -.04f);
                bird.Right.localPosition = new Vector3(.067f, .21f, -.04f);
            }
            bird.Visible = true;
            bool flying = fly >= 0;
            float beat = fly * 16f;
            float bob = flying ? .027f * Mathf.Sin(beat - 1.1f) : -.024f * peck;
            float pitch = flying ? 14f - 6f * Mathf.Min(fly, 1) : -16f * peck;
            float yaw = Mathf.Atan2(-bird.Heading.x, -bird.Heading.z) * Mathf.Rad2Deg;
            // Show the beak against the shingles until it turns into the launch.
            if (!bird.Ground) yaw += 47f * (1 - Mathf.SmoothStep(0, 1, (fly + .21f) / .4f));
            bird.Body.localPosition = p + Vector3.up * bob;
            bird.Body.localRotation = Quaternion.Euler(pitch, yaw, 0);
            bird.Body.localScale = Vector3.one * 1.15f;

            // A sharp sideways cock, then hold the stare until the next peck or take-off.
            float still = (1 - peck) * Mathf.Clamp01(-fly * 6);
            float turn = Mathf.Clamp(Mathf.Sin(time * 1.57f + bird.Visit) * 6, -1, 1) * still;
            float tilt = Mathf.Max(0, turn);
            bird.Head.localPosition = new Vector3(0, .225f - .039f * peck, -.1f - .032f * peck);
            bird.Head.localRotation = Quaternion.Euler(flying ? -17f : 9f * tilt - 21f * peck, 36f * turn, -28f * tilt);
            // Keep the painted eyes just visible at night. Occlude the far eye with the head.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 normal = bird.Head.TransformDirection(new Vector3(s * .8f, .45f, -.39f));
                float facing = Vector3.Dot(normal, -batch.CameraForward);
                if (facing < .18f) continue;
                Vector3 eye = bird.Head.TransformPoint(new Vector3(.051f * s, .081f, -.067f));
                eye -= batch.CameraForward * .022f;
                float size = bird.Body.localScale.x;
                batch.Billboard(eye, .043f * size, EffectBatch.CellDot,
                    new Color32(215, 233, 255, (byte)(238 * Mathf.Clamp01(facing * 1.6f))), EffectBatch.Additive);
                batch.Billboard(eye, .093f * size, EffectBatch.CellGlow,
                    new Color32(163, 188, 255, (byte)(104 * facing)), EffectBatch.Additive);
            }
            if (bird.Left.gameObject.activeSelf != flying)
            {
                bird.Left.gameObject.SetActive(flying);
                bird.Right.gameObject.SetActive(flying);
            }
            if (flying)
            {
                // Lift through the shoulder, with a longer upstroke and a faster downstroke.
                float flap = 9f + 48f * Mathf.Cos(beat + .18f * Mathf.Sin(beat));
                float sweep = 8f + 11f * Mathf.Sin(beat);
                bird.Left.localRotation = Quaternion.Euler(0, sweep, -flap);
                bird.Right.localRotation = Quaternion.Euler(0, -sweep, flap);
            }
        }

        public void Dispose()
        {
            if (_body != null) Object.Destroy(_body);
            if (_head != null) Object.Destroy(_head);
            if (_wing != null) Object.Destroy(_wing);
        }

        public static Vector3 Window(BuildingInfo b, bool collector = false)
        {
            return LightField.RoomCentre(b) +
                WorldArt.TurnQuarter(new Vector3((collector && HousePlan.Width(b)==5 ? 1.5f : 2.5f) - HousePlan.Width(b) * .5f, 0,
                    HousePlan.Depth(b) * .5f - .5f), HouseStyle.Turns(b));
        }

        int _lastDrip = -1;
        void Drip(EffectBatch batch, BuildingInfo b, float time, CombatAudio audio)
        {
            Vector3 at = new Vector3(b.SpawnX + .5f, .028f, b.SpawnZ + .5f) +
                WorldArt.TurnQuarter(new Vector3(.13f, 0, 2.1f), HouseStyle.Turns(b));
            batch.Ground(at.x, at.z, at.y, .46f, .33f, .24f, EffectBatch.CellDot, new Color32(29, 37, 48, 95), EffectBatch.Alpha);
            float t = Mathf.Repeat(time, 3.45f);
            if (t < .57f)
            {
                Vector3 drop = at + Vector3.up * (1.95f * (1f - t * t / (.57f * .57f)));
                batch.Streak(drop, drop + Vector3.up * (.04f + .23f * t), .032f, EffectBatch.CellSolid,
                    new Color32(175, 202, 213, 190), EffectBatch.Alpha);
            }
            else if (t < 1.36f)
            {
                float age = (t - .57f) / .79f, r = .05f + .28f * Mathf.Sqrt(age);
                int cycle=Mathf.FloorToInt(time/3.45f);
                if(age<.21f && cycle!=_lastDrip)
                {
                    _lastDrip=cycle;
                    audio.RoofDrip(at);
                }
                batch.Ground(at.x, at.z, .033f, r, r, 0, EffectBatch.CellRing,
                    new Color32(169, 192, 201, (byte)(150 * (1 - age))), EffectBatch.Alpha);
                if (age < .27f)
                    for (int i = -1; i <= 1; i += 2)
                        batch.Billboard(at + new Vector3(i * age * .68f, 7 * age * (.27f - age), 0), .044f,
                            EffectBatch.CellDot, new Color32(183, 203, 217, 180), EffectBatch.Alpha);
            }
        }
    }
}
