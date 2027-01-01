using System;
using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>A floating number or word above the world (damage, level up...).</summary>
    public sealed class FloatingText
    {
        public float X, Z, Y;
        public string Text;
        public Color Color;
        public float Start;
        public float Life = 1.1f;
        public float Offset;
        public bool Placed;
        public bool Number, Heavy;
        public float Size=15;
    }

    /// <summary>
    /// Everything that exists while the player is in an instance: the world state, prediction, camera,
    /// terrain, entities, effects and lighting. Created on WorldInit, disposed when leaving the world.
    /// </summary>
    public sealed class WorldView
    {
        public const double InterpDelay = 0.12;
        const float DeathLinger = 0.6f;

        public readonly ClientWorld World;
        public readonly LocalPlayer Local;
        public readonly CameraRig Rig;
        bool _watchingCube;
        float _indoorYaw;
        public readonly LightField Light;
        public readonly EffectsManager Effects;
        public readonly ProjectileManager Projectiles;
        public ClientEntity Me { get; private set; }

        readonly NetClient _net;
        readonly InputMapper _input;
        readonly GameObject _root;
        readonly ChunkRenderer _chunks;
        readonly EntityViews _views;
        readonly BuildingRenderer _buildings;
        readonly BuildingAttachments _attachments;
        readonly FireSprites _fire;
        readonly StreetLife _streetLife;
        internal readonly VideoConsole Console;
        internal Pad ConsolePad;
        readonly InputState _consoleInput = new InputState();
        readonly EffectBatch _batch;
        readonly CombatAudio _audio;
        readonly List<float> _aimXs = new List<float>(16);
        readonly List<float> _aimZs = new List<float>(16);
        readonly List<int> _gone = new List<int>();

        public readonly List<FloatingText> Popups = new List<FloatingText>();
        /// <summary>The entity the interact key would use, or BenchTarget for the saw bench at BenchX, BenchZ.</summary>
        public int InteractTargetId;
        /// <summary>InteractTargetId for a saw bench on an open deck (the server finds the bench itself).</summary>
        public const int BenchTarget = -1;
        public int BenchX, BenchZ;
        /// <summary>Inventory item slot holding the block being placed, or 0 when not building.</summary>
        public int BuildSlot;
        /// <summary>B: show every bag and belt slot instead of the first four.</summary>
        public bool ShowClimate;
        bool _showAllBags, _roomKnown, _inside;
        public bool ShowAllBags
        {
            get { return _showAllBags; }
            set
            {
                if (_showAllBags == value) return;
                if (value) ShowClimate = false;
                _showAllBags = value;
                _audio.PlayInterface(value ? "bag-open" : "bag-close");
            }
        }

        public void ConsoleSelection() { _audio.ConsoleSelection(); }
        public void ConsoleResponse(DialogMsg message)
        {
            Console.Dialog(message);
            _audio.ConsoleResponse(message);
        }
        public void HoarderShout(bool start) { _audio.Shout(start); }
        public void OpenLoot(LootSource source) { _audio.Loot(source); }
        public void ShopSound(string cue) { if(cue.StartsWith("atm-")) _streetLife.AtmPulse=Time.time; _audio.PlayInterface(cue); }
        public void AsideSound() { _audio.PlayInterface("aside"); }
        public void Letter(int role, char letter, int index) { _audio.Letter(role,letter,index); }
        public void LiftItem(ItemStack item) { _audio.HandleItem(item.Def,true,0f); }

        public bool AtFire { get { return !Light.Indoors && World.Init.Grid.Count!=0 && World.Init.Grid[0].InReach(PlayerX,PlayerZ); } }

        public void MoveItem(int from, int to)
        {
            if(to==InventoryLayout.Drop && from>=InventoryLayout.FirstItem && AtFire) to=InventoryLayout.Burn;
            _audio.ExpectMove(from,to);
            _net.Send(new InventoryMoveMsg { From=(byte)from, To=(byte)to });
        }
        public int PreviewX, PreviewZ;
        public bool PreviewValid;
        public string PreviewReason;
        public bool InputEnabled = true;
        bool _first = true;
        float _lastX, _lastZ;

        public WorldView(WorldInitMsg init, NetClient net, InputMapper input, Camera cam, ClientSettings settings)
        {
            HotWMaterials.Init();
            _net = net;
            _input = input;
            World = new ClientWorld(init);
            Local = new LocalPlayer(World, net);
            Local.SimEventRaised = OnLocalSimEvent;
            _root = new GameObject("World " + init.InstanceName);
            Rig = new CameraRig(cam, settings.StartYaw, settings.StartZoom > 0 ? settings.StartZoom : settings.Zoom);
            Light = new LightField(World);
            BuildingModels buildingModels = new BuildingModels(HousePlan.PawnHouse(World.Buildings));
            _chunks = new ChunkRenderer(World, buildingModels, _root.transform);
            _views = new EntityViews(_root.transform);
            _buildings = new BuildingRenderer(World, buildingModels, _root.transform);
            _attachments = new BuildingAttachments(World, buildingModels, _root.transform);
            _fire = new FireSprites(World, buildingModels);
            _streetLife = new StreetLife(World, buildingModels, _root.transform);
            Console = new VideoConsole(World, _root.transform, Rig, net);
            _audio = new CombatAudio(this, _root);
            Effects = new EffectsManager(World, buildingModels);
            Projectiles = new ProjectileManager(World, Effects);
            _batch = new EffectBatch();
        }

        public float PlayerX { get { return Console.Outside!=null ? Console.Outside.X : Local.Initialized ? Local.RenderX : 0f; } }
        public float PlayerZ { get { return Console.Outside!=null ? Console.Outside.Z : Local.Initialized ? Local.RenderZ : 0f; } }
        public int ChunkVertices { get { return _chunks.Vertices; } }
        public ClientEntity HoveredCreature(Vector2 mouse)
        {
            ClientEntity best=null;
            float nearest=float.MaxValue;
            foreach(ClientEntity e in World.Entities.Values)
            {
                if(e.IsLocal || e.IsPlayer || e.IsLootBag || e.Dying || e.MaxHp<=0 ||
                    e.IsBoss || e.IsInteractable || !Light.IsVisible(e.X,e.Z)) continue;
                float score;
                if(_views.UnderPointer(e,Rig.Cam,mouse,out score) && score<nearest)
                { best=e; nearest=score; }
            }
            return best;
        }

        public int EntityViewCount { get { return _views.Count; } }
        public int EffectQuads { get { return _batch.Quads; } }

        static Color ItemColor(ItemDef w)
        {
            return w != null ? TilePalette.FromHex(w.Color) : new Color(0.85f, 0.85f, 0.9f);
        }

        // ------------------------------------------------------------------ messages

        public void Handle(Message m)
        {
            switch (m.Type)
            {
                case S2C.Escape: Console.Escape(((EscapeMsg)m).Entity); break;
                case S2C.Chunk: World.ApplyChunk((ChunkMsg)m); break;
                case S2C.TileChanges: OnTileChanges((TileChangesMsg)m); break;
                case S2C.EntitySpawn: OnSpawn((EntitySpawnMsg)m); break;
                case S2C.EntityDespawn: OnDespawn((EntityDespawnMsg)m); break;
                case S2C.EntityUpdates: OnUpdates((EntityUpdatesMsg)m); break;
                case S2C.PlayerState:
                {
                    PlayerStateMsg ps = (PlayerStateMsg)m;
                    bool wasReloading = Local.State.ReloadLeft > 0f;
                    Local.OnPlayerState(ps);
                    if (!wasReloading && Local.State.ReloadLeft > 0f && Me != null) _audio.Reload(Me);
                    if (Me != null)
                    {
                        Me.Hp = ps.Hp;
                        Me.MaxHp = ps.MaxHp;
                    }
                    break;
                }
                case S2C.Stats:
                    World.Stats = (StatsMsg)m;
                    World.StatsReceivedAt = Time.time;
                    break;
                case S2C.Inventory:
                    if (World.InventoryVersion > 0) _audio.InventoryChanged(World.Inventory,(InventoryMsg)m);
                    World.Inventory = (InventoryMsg)m;
                    Console.SetSlot(World.Inventory.ConsoleCartridge);
                    World.InventoryVersion++;
                    if (BuildSlot > 0)
                    {
                        ItemDef d = World.Inventory.Get(BuildSlot).Def;
                        if (d == null || d.PlacesBlock == BlockType.None) BuildSlot = 0;
                    }
                    break;
                case S2C.ProjectileSpawn: Projectiles.OnSpawn((ProjectileSpawnMsg)m); break;
                case S2C.ProjectileEnd: Projectiles.OnEnd((ProjectileEndMsg)m); break;
                case S2C.EntityAction: OnAction((EntityActionMsg)m); break;
                case S2C.Damage: OnDamage((DamageMsg)m); break;
                case S2C.TimeSync: World.Clock.Observe(((TimeSyncMsg)m).ServerTime); break;
                case S2C.Reputation:
                {
                    short[] src = ((ReputationMsg)m).Table.Raw;
                    Array.Copy(src, World.Rep.Raw, src.Length);
                    break;
                }
                case S2C.BuildingState: World.ApplyBuildingState((BuildingStateMsg)m); break;
                case S2C.EntityLook:
                {
                    EntityLookMsg look = (EntityLookMsg)m;
                    ClientEntity le = World.Find(look.Id);
                    if (le != null)
                    {
                        le.Armour = look.Armour;
                        le.Hat = look.Hat;
                        le.WeaponId = look.WeaponId;
                        ItemDef held = Items.Get(le.WeaponId);
                        le.Cooldown = held == null ? 0.5f : held.Cooldown;
                    }
                    break;
                }
                case S2C.FactionState:
                {
                    FactionStateMsg f = (FactionStateMsg)m;
                    World.FactionState = f;
                    World.AliveMask = f.AliveMask;
                    break;
                }
            }
        }

        // The chunk already shows the stump. Pivot a temporary copy of the old tree
        // at its cut, then let the crown pass below ground as the chips settle.
        sealed class FallingTree
        {
            public Mesh Mesh;
            public Transform Root;
            public float Start;
            public Vector3 Foot, Axis;
        }
        readonly List<FallingTree> _falling = new List<FallingTree>();

        void FellTree(int x, int z)
        {
            if (!WorldArt.Enabled || _falling.Count >= 12 || Mathf.Abs(PlayerX-x)>20 || Mathf.Abs(PlayerZ-z)>20) return;
            bool piece;
            int biome = TileMap.NaturalBiome(BlockType.Tree, World.Map.DataAt(x,z));
            var models = WorldArt.BlockModels(BlockType.Tree, WorldArt.PieceNone, biome, World.Map.GroundAt(x,z), out piece);
            if (models == null || models.Count == 0) return;
            var model = WorldArt.Pick(models,x,z);
            var tree = new FallingTree();
            tree.Mesh = WorldProp.Bake("Falling trunk",model,ChunkMeshBuilder.PropTurns(model,BlockType.Tree,x,z));
            tree.Root = WorldProp.Attach(_root.transform,tree.Mesh);
            tree.Start = Time.time;
            tree.Foot = new Vector3(x+.5f,0,z+.5f);
            tree.Root.localPosition = tree.Foot;
            tree.Axis = new Vector3(.32f,0,(x+z)%2==0 ? 1f : -1f).normalized;
            _falling.Add(tree);
        }

        void UpdateFallingTrees(bool clear)
        {
            for (int i=_falling.Count-1;i>=0;i--)
            {
                FallingTree tree = _falling[i];
                float t = (Time.time-tree.Start)/.82f;
                if (clear || t >= 1f)
                {
                    UnityEngine.Object.Destroy(tree.Mesh);
                    if (tree.Root != null) UnityEngine.Object.Destroy(tree.Root.gameObject);
                    _falling.RemoveAt(i);
                    continue;
                }
                float tilt = Mathf.Min(1f,t*1.26f);
                tree.Root.localRotation = Quaternion.AngleAxis(95f*tilt*tilt,tree.Axis);
                tree.Root.localPosition = tree.Foot - Vector3.up * (1.85f*Mathf.SmoothStep(0f,1f,(t-.72f)/.28f));
            }
        }

        void OnTileChanges(TileChangesMsg m)
        {
            for (int i = 0; i < m.Changes.Count; i++)
            {
                TileChange c = m.Changes[i];
                byte old = World.Map.BlockAt(c.X, c.Z);
                if (old != c.Block && World.Map.IsLoadedAt(c.X, c.Z))
                {
                    if (old == BlockType.Tree && c.Block == BlockType.Stump) FellTree(c.X,c.Z);
                    Color col = old == BlockType.Tree || old == BlockType.LumberWall || old == BlockType.Door
                        ? new Color(0.55f, 0.4f, 0.25f) : new Color(0.5f, 0.48f, 0.46f);
                    Effects.Puff(c.X + 0.5f, c.Z + 0.5f, col);
                }
            }
            World.ApplyTileChanges(m);
        }

        void OnSpawn(EntitySpawnMsg m)
        {
            ClientEntity e = World.Find(m.Id);
            if (e == null || e.Dying)
            {
                e = new ClientEntity();
                e.Id = m.Id;
                World.Entities[m.Id] = e;
            }
            e.TypeId = m.EntityType;
            e.Def = EntityTypes.Get(m.EntityType);
            if (e.Def != null && (m.Flags & SpawnFlags.CustomSize) != 0)
                e.Def = e.Def.WithSize(m.Radius, m.SpriteScale);
            e.Faction = m.Faction;
            e.Name = m.Name ?? "";
            e.Level = m.Level;
            e.Hp = m.Hp;
            e.MaxHp = m.MaxHp;
            e.HpFraction = m.MaxHp > 0 ? Mathf.Clamp01(m.Hp / (float)m.MaxHp) : 1f;
            e.Flags = m.Flags;
            e.Armour = m.Armour;
            e.Hat = m.Hat;
            e.WeaponId = m.WeaponId;
            e.IsLocal = m.Id == World.MyId;
            ItemDef w = e.IsPlayer ? Items.Get(e.WeaponId) : e.Def != null ? Items.Get(e.Def.Weapon) : null;
            if (w != null) e.Cooldown = w.Cooldown;
            float facing = MathUtil.DequantizeAngle(m.Facing);
            e.AddSnapshot(World.Now, m.X, m.Z, facing, m.Anim);
            e.SetPositionImmediate(m.X, m.Z, facing, m.Anim);
            if (e.IsLocal) Me = e;
        }

        void OnDespawn(EntityDespawnMsg m)
        {
            ClientEntity e = World.Find(m.Id);
            if (e == null || e.IsLocal) return;
            if (m.Reason == DespawnReason.Died)
            {
                BeginDeath(e);
            }
            else
            {
                World.Entities.Remove(m.Id);
                if (InteractTargetId == m.Id) InteractTargetId = 0;
            }
        }

        public void BeginDeath(ClientEntity e)
        {
            if (e.Dying) return;
            e.Dying = true;
            e.DeathTime = Time.time;
            _audio.React(e, true);
            e.Warning = null;
            if(e.Body!=null) Effects.BreakBody(e,0);
            Effects.Death(e);
        }

        // The server has already removed this player. Keep the last view for the burst only.
        public void UpdateDeath(float dt)
        {
            _views.Update(World, Rig, Time.time, false);
            Effects.Update(dt, PlayerX, PlayerZ, Light.Interior);
            Projectiles.Update(dt);
        }

        void OnUpdates(EntityUpdatesMsg m)
        {
            World.Clock.Observe(m.Time);
            for (int i = 0; i < m.Updates.Count; i++)
            {
                EntityUpdate u = m.Updates[i];
                ClientEntity e = World.Find(u.Id);
                if (e == null || e.IsLocal || e.Dying) continue;
                if(u.Body!=null)
                {
                    if(e.Body!=null && u.Body.Count<e.Body.Count)
                        Effects.BreakBody(e,u.Body.Count);
                    e.Body=u.Body;
                }
                e.AddSnapshot(m.Time, u.X, u.Z, MathUtil.DequantizeAngle(u.Facing), u.Anim);
                e.HpFraction = u.Hp / 255f;
                if (e.MaxHp > 0) e.Hp = Mathf.RoundToInt(e.HpFraction * e.MaxHp);
            }
        }

        public int TreeX, TreeZ, TreeLeft;
        public float MarkUntil, MarkTime;

        void OnAction(EntityActionMsg m)
        {
            if(m.Action==EntityActionType.Cashpoint)
            {
                _audio.Outside("atm-ready",m.ToX,m.ToZ,.21f);
                _streetLife.AtmPulse=Time.time;
                return;
            }
            if(m.Action==EntityActionType.Arrange)
            {
                ClientEntity hand;
                if(World.Entities.TryGetValue(m.Id,out hand))
                {
                    hand.TidyAt=Time.time;
                    hand.StockGesture=Mathf.Clamp((int)m.Angle,0,5);
                }
                if(m.Angle!=0)
                    _audio.Outside(m.Angle==5?"pawn-wind":m.Angle==4?"pawn-static":m.Angle==3?"pawn-glass":m.Angle==2?"pawn-clutter":"pawn-rustle",m.ToX,m.ToZ,.38f);
                return;
            }
            if(m.Action==EntityActionType.Feed || m.Action==EntityActionType.Shock)
            {
                ClientEntity worker;
                if(m.Action==EntityActionType.Feed && World.Entities.TryGetValue(m.Id,out worker) && worker.TypeId==EntityTypes.Stoker)
                    worker.FeedAt=Time.time;
                _streetLife.GridEffect(m,_audio);
                return;
            }
            if (m.Action == EntityActionType.GroundDrop)
            {
                _audio.GroundDrop(Items.Get(m.Angle));
                return;
            }
            if (m.Action == EntityActionType.Harvest)
            {
                int tx = (int)m.FromX, tz = (int)m.FromZ;
                bool fell = m.Param <= 0, bonus = m.Angle == 1;
                Effects.Splinters(tx+.5f,tz+.5f,fell,bonus);
                _audio.Wood(tx+.5f,tz+.5f,fell,bonus);
                if (m.Id == World.MyId || (TreeX == tx && TreeZ == tz && MarkUntil > Time.time))
                {
                    TreeX = tx; TreeZ = tz; TreeLeft = (int)m.Param;
                    MarkTime = Time.time;
                    MarkUntil = MarkTime + 7;
                    if (bonus && m.Id == World.MyId)
                        AddPopup(tx+.5f,tz+.5f,1.35f,"x2",new Color(.94f,.74f,.45f));
                }
                return;
            }
            if (m.Action == EntityActionType.Mill)
            {
                _audio.Mill(m.FromX,m.FromZ);
                Effects.Splinters(m.FromX,m.FromZ,false,true);
                return;
            }
            // The caster may be off screen or hidden. The ground target is fixed on release.
            if (m.Action == EntityActionType.BlindVolley)
            {
                Effects.BlindVolley(m);
                return;
            }
            ClientEntity e = World.Find(m.Id);
            if (e == null) return;
            if (m.Action==EntityActionType.Detected) { _audio.Detected(e); return; }
            float angle = MathUtil.DequantizeAngle(m.Angle);
            float now = Time.time;
            ItemDef w = e.IsPlayer ? Items.Get(e.WeaponId) : e.Def != null ? Items.Get(e.Def.Weapon) : null;
            if (e.IsLocal) w = World.UsableWeapon();
            if (m.Warning)
            {
                e.MeleeMark = null;
                e.Warning = m;
                e.WarningSound = false;
                e.WarningStart = now - Mathf.Clamp((float)(World.Now - m.Started), 0, m.Param);
                return;
            }
            if (m.Action == EntityActionType.Interrupt) { e.Warning = e.MeleeMark = null; return; }
            if (m.Action == EntityActionType.Reload)
            {
                if (m.Param > 0 && !e.IsLocal) _audio.Reload(e);
                e.ReloadStart = now;
                e.ReloadDuration = m.Param;
                return;
            }
            switch (m.Action)
            {
                case EntityActionType.Vanished:
                    e.VanishedUntil = now + m.Param;
                    if (m.Param > 0) Effects.Vanish(e.X,e.Z);
                    return;
                case EntityActionType.FearWave:
                    Effects.FearWave(e.X,e.Z,m.Param);
                    return;
                case EntityActionType.Feared: e.FearedUntil = now + m.Param; return;
                case EntityActionType.Blinded: e.BlindedUntil = now + m.Param; return;
            }
            if (!e.IsLocal) _audio.Attack(e, w, m.Action);
            if (m.Action != EntityActionType.LevelUp) e.RecordAction(m.Action, now, angle, m.Param);
            switch (m.Action)
            {
                case EntityActionType.DashStart:
                    if (e.IsPlayer) Effects.DashCut(e, angle);
                    break;
                case EntityActionType.Backhand:
                case EntityActionType.MeleeSwing:
                    if (e.Warning != null && e.Warning.Action == EntityActionType.MeleeWindup)
                    {
                        e.MeleeMark = e.Warning;
                        e.Warning = null;
                    }
                    e.Cooldown = m.Param;
                    e.Chopping = e.IsPlayer && w != null && w.IsTool && MeleeSim.TreeTarget(World.Map,e.X,e.Z,angle,w.Range) >= 0;
                    Effects.MeleeSwing(e, angle, w != null ? w.Range : 1.6f, e.Cooldown, e.IsPlayer, w == null ? MeleeStyle.Swing : w.Style, e.Chopping);
                    break;
                case EntityActionType.Fire:
                    Effects.MuzzleFlash(e.X, e.Z, angle, new Color(1f, 0.7f, 0.3f));
                    break;
                case EntityActionType.OrbBolt:
                    if (!e.IsWickedPlayer) Effects.OrbFlash(e.X, e.Z, angle, ProjectileManager.ColorFor(w != null ? w.ProjectileKind : ProjectileKind.OrbBolt, w, e.Faction), false);
                    break;
                case EntityActionType.CastRelease:
                    if (!e.IsWickedPlayer) Effects.OrbFlash(e.X, e.Z, angle, ProjectileManager.ColorFor(w != null ? w.BigProjectileKind : ProjectileKind.OrbBig, w, e.Faction), true);
                    break;
                case EntityActionType.LevelUp:
                    e.LevelAt = now;
                    _audio.LevelPulse(e);
                    Effects.LevelUp(e.X, e.Z);
                    FloatingText rise=AddPopup(e.X,e.Z,1.6f,"Level " + (int)m.Param,new Color(1f,.84f,.52f));
                    rise.Life=1.44f;
                    rise.Size=23;
                    if (!e.IsLocal) e.Level = (int)m.Param;
                    break;
                case EntityActionType.PistolWhip:
                    Effects.MeleeSwing(e, angle, Balance.WhipRange, Balance.WhipCooldown, false);
                    break;
                case EntityActionType.Stunned:
                    e.StunnedUntil = now + m.Param;
                    AddPopup(e.X, e.Z, 1.5f, "Stunned", new Color(1f, 0.9f, 0.45f));
                    break;
            }
        }

        void OnDamage(DamageMsg m)
        {
            ClientEntity e = World.Find(m.TargetId);
            if (e == null) return;
            // A snapshot can already include this hit. Recover the lost span from
            // the damage event so only the part removed by this hit dissolves.
            e.HpBeforeHit = e.MaxHp > 0 && (m.Flags & DamageFlags.Heal)==0
                ? Mathf.Clamp01((m.TargetHp + m.Amount)/(float)e.MaxHp) : 0f;
            e.Hp = m.TargetHp;
            if (e.MaxHp > 0) e.HpFraction = Mathf.Clamp01(m.TargetHp / (float)e.MaxHp);
            if ((m.Flags & DamageFlags.Heal) != 0)
            {
                HitNumber(e,"+"+m.Amount,new Color(.69f,.91f,.57f),false);
                return;
            }
            ClientEntity source = World.Find(m.SourceId);
            if (source != null && source.TypeId == EntityTypes.DitchHeron) source.BillHitAt = source.SwingAt;
            e.LastHitTime = Time.time;
            if ((m.Flags & DamageFlags.Killed) == 0) _audio.React(e, false);
            if ((m.Flags & (DamageFlags.Killed | DamageFlags.Environment)) == 0)
                Effects.EntityHit(e, World.Find(m.SourceId), m.Amount >= 15 || (m.Flags & DamageFlags.Dash) != 0, m.Part);
            Color c;
            if (e.IsLocal) c = new Color(1f, 0.3f, 0.25f);
            else if ((m.Flags & DamageFlags.Environment) != 0) c = new Color(1f, 0.55f, 0.2f);
            else if (m.SourceId == World.MyId) c = (m.Flags & DamageFlags.Dash) != 0 ? new Color(1f,.69f,.39f) : new Color(.99f,.88f,.69f);
            else c = new Color(0.85f, 0.85f, 0.85f);
            string text = m.Amount.ToString();
            if ((m.Flags & DamageFlags.Ricochet) != 0) text += "*";
            HitNumber(e, e.IsLocal ? "-"+text : text, c,
                (m.Flags & (DamageFlags.Killed|DamageFlags.Dash))!=0 || m.Amount>=Mathf.Max(15,e.MaxHp/3));
        }

        void HitNumber(ClientEntity e,string text,Color color,bool heavy)
        {
            // Keep the number at the point of contact as the target recoils.
            float height=(e.Def!=null ? e.Def.SpriteScale : 1f)*CameraRig.BillboardStretch*.95f+.15f;
            FloatingText f=AddPopup(e.X,e.Z,height,text,color);
            f.Number=true;
            f.Heavy=heavy;
            f.Size=heavy ? 21 : e.IsLocal ? 18 : 16;
            f.Life=heavy ? .94f : .79f;
        }

        public FloatingText AddPopup(float x, float z, float y, string text, Color color)
        {
            FloatingText f = new FloatingText();
            f.X = x;
            f.Z = z;
            f.Y = y;
            f.Text = text;
            f.Color = color;
            f.Start = Time.time;
            Popups.Add(f);
            if (Popups.Count > 60) Popups.RemoveAt(0);
            return f;
        }

        // ------------------------------------------------------------------ local prediction events

        void OnLocalSimEvent(SimEvent ev, ItemDef w)
        {
            if (Me == null || w == null) return;
            float now = Time.time;
            Color col = ItemColor(w);
            switch (ev.Type)
            {
                case SimEventType.Backhand:
                case SimEventType.MeleeSwing:
                    _audio.Attack(Me, w, EntityActionType.MeleeSwing);
                    Me.RecordAction(ev.Type == SimEventType.Backhand ? EntityActionType.Backhand :
                        EntityActionType.MeleeSwing, now, ev.Angle, 0f);
                    Me.Chopping = w.IsTool && MeleeSim.TreeTarget(World.Map,PlayerX,PlayerZ,ev.Angle,w.Range) >= 0;
                    Effects.MeleeSwing(Me, ev.Angle, w.Range, Me.Cooldown, true, w.Style, Me.Chopping);
                    break;
                case SimEventType.DashStart:
                    _audio.Attack(Me, w, EntityActionType.DashStart);
                    Me.RecordAction(EntityActionType.DashStart, now, ev.Angle, 0f);
                    Effects.DashCut(Me, ev.Angle);
                    break;
                case SimEventType.PistolWhip:
                    _audio.Attack(Me, w, EntityActionType.PistolWhip);
                    Me.RecordAction(EntityActionType.PistolWhip, now, ev.Angle, 0f);
                    Effects.MeleeSwing(Me, ev.Angle, Balance.WhipRange, Balance.WhipCooldown, false);
                    break;
                case SimEventType.Fire:
                    _audio.Attack(Me, w, EntityActionType.Fire);
                    Me.RecordAction(EntityActionType.Fire, now, ev.Angle, 0f);
                    Effects.MuzzleFlash(ev.X, ev.Z, ev.Angle, new Color(1f, 0.7f, 0.3f));
                    Projectiles.Predict(World.MyId, ev.ShotSeq, w.ProjectileKind, World.MyFaction, ev.X, ev.Z, ev.Angle,
                        w.ProjectileSpeed, w.Range, w.Ricochet, w.ProjectileRadius, w);
                    break;
                case SimEventType.OrbBolt:
                    _audio.Attack(Me, w, EntityActionType.OrbBolt);
                    Me.RecordAction(EntityActionType.OrbBolt, now, ev.Angle, 0f);
                    if (!Me.IsWickedPlayer) Effects.OrbFlash(ev.X, ev.Z, ev.Angle, col, false);
                    Projectiles.Predict(World.MyId, ev.ShotSeq, w.ProjectileKind, World.MyFaction, ev.X, ev.Z, ev.Angle,
                        w.ProjectileSpeed, w.Range, 0f, w.ProjectileRadius, w);
                    break;
                case SimEventType.CastRelease:
                    _audio.Attack(Me, w, EntityActionType.CastRelease);
                    Me.RecordAction(EntityActionType.CastRelease, now, ev.Angle, 0f);
                    if (!Me.IsWickedPlayer) Effects.OrbFlash(ev.X, ev.Z, ev.Angle, col, true);
                    Projectiles.Predict(World.MyId, ev.ShotSeq, w.BigProjectileKind, World.MyFaction, ev.X, ev.Z, ev.Angle,
                        w.BigProjectileSpeed, w.Range, 0f, w.BigProjectileRadius, w);
                    break;
            }
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>Optional input override (automated play); null uses the real input.</summary>
        public Action<InputState> InputOverride;

        public void Update(float dt)
        {
            Camera cam = Rig.Cam;
            _input.BuildMode = BuildSlot > 0;
            _input.Update(cam, Rig.Yaw, PlayerX, PlayerZ);
            InputState inp = _input.State;
            if (InputOverride != null) InputOverride(inp);
            if (Console.Active) inp = _consoleInput;
            if (!InputEnabled)
            {
                inp.ToggleLookAhead = false;
                inp.MoveX = inp.MoveZ = 0f;
                inp.Primary = inp.Secondary = false;
            }

            ItemDef weapon = World.UsableWeapon();
            if(weapon!=null && weapon.Weapon==WeaponType.Melee && !weapon.CanDash) inp.Secondary=false;
            if (Me != null)
            {
                Me.WeaponId = weapon == null ? (ushort)0 : weapon.Id;
                Me.Cooldown = weapon != null ? Balance.AttackCooldown(weapon, World.Stats != null ? World.Stats.Haste : 0) : 0.5f;
            }
            bool scope=inp.Secondary && weapon!=null && weapon.Weapon==WeaponType.Firearm &&
                Local.State.ReloadLeft<=0 && !Local.IsStunned;
            Rig.Update(dt,PlayerX,PlayerZ,inp,scope,Console.Active);
            if(!inp.UsingController && !Console.Active && InputOverride==null)
                _input.AimMouse(cam,PlayerX,PlayerZ);
            Local.Update(dt, inp, InputEnabled);
            if (Me != null) Me.ReturnReady = inp.Primary && Local.State.BackhandWeapon != 0;
            if (InputEnabled && inp.Reload && weapon != null && weapon.Weapon == WeaponType.Firearm && Local.State.ReloadLeft <= 0f)
                _net.Send(new InventoryMoveMsg { From = InventoryLayout.Weapon, To = InventoryLayout.Reload });
            if (inp.ToggleBags && InputEnabled) ShowAllBags = !ShowAllBags;
            if (inp.Ability && InputEnabled && Local.Initialized) UseAbility(inp);

            if (Me != null && Local.Initialized)
            {
                float x = Local.RenderX, z = Local.RenderZ;
                float d = Mathf.Sqrt((x - _lastX) * (x - _lastX) + (z - _lastZ) * (z - _lastZ));
                if (d < 3f) Me.Walked += d;
                _lastX = x;
                _lastZ = z;
                Me.SetPositionImmediate(x, z, Local.State.Facing, Local.AnimByte);
                Me.ReloadDuration = Local.State.ReloadTotal;
                Me.ReloadStart = Time.time - (Local.State.ReloadTotal - Local.State.ReloadLeft);
                Me.Hp = Local.Hp;
                Me.MaxHp = Local.MaxHp;
                Me.HpFraction = Local.HpFraction;
                if (World.Stats != null) Me.Level = World.Stats.Level;
            }

            double renderTime = World.Now - InterpDelay;
            float now = Time.time;
            _gone.Clear();
            foreach (ClientEntity e in World.Entities.Values)
            {
                if (e.Dying)
                {
                    if (now - e.DeathTime > DeathLinger) _gone.Add(e.Id);
                    continue;
                }
                if (!e.IsLocal) e.Sample(renderTime);
                if(Local.Initialized) _audio.Footfalls(e,now);
                float pulse = now-e.LevelAt;
                if (pulse < .54f && Light.IsVisible(e.X,e.Z))
                    Light.AddLight(e.X,e.Z, Balance.LevelPulseRadius+.8f,new Color(1f,.69f,.35f),
                        1.7f * Mathf.Clamp01(pulse*32) * Mathf.Pow(1-pulse/.54f,2));
                if (EntityAnim.Has(e.Anim, EntityAnim.Dashing)) Effects.DashTrail(e.X, e.Z, new Color(0.7f, 0.85f, 1f));
                bool stunned = e.IsLocal ? Local.IsStunned : (EntityAnim.Has(e.Anim, EntityAnim.Stunned) || now < e.StunnedUntil);
                e.Stunned = stunned;
                if (stunned)
                {
                    float top = (e.Def != null ? e.Def.SpriteScale : 1f) * CameraRig.BillboardStretch * 0.95f + 0.1f;
                    Effects.StunStars(e.X, e.Z, top);
                }
                if (!e.IsWickedPlayer && EntityAnim.Has(e.Anim, EntityAnim.Casting))
                {
                    float progress = e.IsLocal ? Local.State.CastProgress : 0.5f + 0.5f * Mathf.Sin(now * 6f);
                    ItemDef w = e.IsLocal ? weapon : (e.Def != null ? Items.Get(e.Def.Weapon) : null);
                    Effects.CastCharge(e.X, e.Z, progress, ItemColor(w));
                }
            }
            for (int i = 0; i < _gone.Count; i++) World.Entities.Remove(_gone[i]);

            bool snap = Local.ConsumeTeleport() || _first;
            if (Local.Initialized) _first = false;
            BuildingInfo room = World.InteriorAt(Mathf.FloorToInt(Local.RenderX), Mathf.FloorToInt(Local.RenderZ));
            if (Local.Initialized)
            {
                bool indoor = room != null;
                if (_roomKnown && indoor != _inside) _audio.PlayInterface(indoor ? "door-open" : "door-close");
                _roomKnown = true;
                _inside = indoor;
                _audio.Flies(room);
                _audio.Ambience(room,dt);
            }
            // Look back at the front steps. The player's indoor angle can put
            // the entire landing behind the roof, depending on the house facing.
            bool outside = Console.Outside != null;
            if (outside != _watchingCube)
            {
                if (outside)
                {
                    _indoorYaw = Rig.Yaw;
                    BuildingInfo home = Console.House;
                    Rig.Yaw = Mathf.Atan2(home.DoorX - home.OutX, home.DoorZ - home.OutZ) * Mathf.Rad2Deg;
                }
                else Rig.Yaw = _indoorYaw;
                _watchingCube = outside;
                snap = true;
            }
            Rig.Follow(PlayerX,PlayerZ);

            Console.Update(dt, room, ConsolePad);
            _streetLife.Video = Console.Feeding ? Console.House : null;
            UpdateFallingTrees(false);
            _views.SetOpacity(Console.ActorOpacity);
            UpdateInteraction(inp);
            UpdateBuilding(inp);

            bool attackHeld = InputEnabled && (inp.Primary || inp.Secondary) && weapon != null;
            _views.Update(World, Rig, now, attackHeld);
            _buildings.Update(Rig.Focus.x, Rig.Focus.z);
            _attachments.Update(dt, PlayerX, PlayerZ, Rig.Focus.x, Rig.Focus.z);
            _chunks.Update(Rig.Focus.x, Rig.Focus.z, snap ? 40f : 4f);
            Effects.Update(dt, PlayerX, PlayerZ, Light.Interior);
            Projectiles.Update(dt);
            if (Console.Outside != null) Light.AddLight(PlayerX,PlayerZ,2.6f,new Color(.83f,.97f,.89f),.85f);
            if (room != null && room.Kind == BuildingKind.House && !room.OnFire && room!=HousePlan.PawnHouse(World.Buildings))
            {
                Vector3 window = StreetLife.Window(room);
                // A little reflected light from the tube on the boards in front of the set.
                if (room.Style == HouseStyle.Tee || room.Style == HouseStyle.Box)
                {
                    Vector3 tv = window + WorldArt.TurnQuarter(new Vector3(-2f, 0f,
                        room.Style == HouseStyle.Tee ? -1.65f : -2.65f), HouseStyle.Turns(room));
                    float glow = .43f + .025f * Mathf.Sin(now * 9.7f) * Mathf.Sin(now * 6f);
                    Light.AddLight(tv.x, tv.z, 2.75f, new Color(.37f, .72f, 1f), glow);
                }
            }
            Light.Update(PlayerX, PlayerZ, World.Now, 0.45f);

            BuildingInfo inside = Light.Interior;
            if (inside != null && inside.OnFire)
            {
                float f = 0.75f + 0.25f * Mathf.Sin(now * 8.3f) * Mathf.Sin(now * 3.1f + 0.4f);
                cam.backgroundColor = new Color(0.22f * f, 0.05f * f, 0.02f * f);
            }
            else
            {
                cam.backgroundColor = Color.black;
            }

            for (int i = Popups.Count - 1; i >= 0; i--)
                if (now - Popups[i].Start > Popups[i].Life) Popups.RemoveAt(i);
        }

        void UpdateInteraction(InputState inp)
        {
            InteractTargetId = 0;
            if (Me == null) return;
            float best = Balance.InteractRange * Balance.InteractRange;
            foreach (ClientEntity e in World.Entities.Values)
            {
                if (e.IsLocal || e.Dying || !e.IsInteractable) continue;
                float dx = e.X - PlayerX, dz = e.Z - PlayerZ;
                float d = dx * dx + dz * dz;
                if (d <= best)
                {
                    best = d;
                    InteractTargetId = e.Id;
                }
            }
            BuildingInfo room=Light.Interior;
            if(room==null && HousePlan.AtMachine(World.Map,PlayerX,PlayerZ)) InteractTargetId=HousePlan.AtmTarget;
            if (room!=null && room==HousePlan.HoardHouse(World.Buildings) &&
                HousePlan.CanInReach(room,room.Id,PlayerX,PlayerZ))
            {
                foreach (ClientEntity keeper in World.Entities.Values)
                    if (keeper.TypeId==EntityTypes.Hoarder && !keeper.Dying)
                    { InteractTargetId=HousePlan.CanTarget; break; }
            }
            if (InteractTargetId == 0 && Console.House != null && Arcade.InReach(Console.House,
                World.InteriorAt((int)PlayerX,(int)PlayerZ) == Console.House ? Console.House.Id : -1,PlayerX,PlayerZ))
                InteractTargetId = Arcade.Target;
            if (InteractTargetId == 0) FindBench();
            if (inp.Interact && InputEnabled && InteractTargetId != 0)
            {
                InteractMsg im = new InteractMsg();
                im.TargetId = InteractTargetId;
                _net.Send(im);
            }
        }

        /// <summary>A saw bench on an open deck within reach, when no one is nearer to talk to.</summary>
        void FindBench()
        {
            BuildingInfo room = World.InteriorAt((int)PlayerX,(int)PlayerZ);
            if (room != null && room != HousePlan.Workshop(World.Buildings)) return;
            const float Reach = 2.5f;
            int x0 = Mathf.FloorToInt(PlayerX - Reach), x1 = Mathf.FloorToInt(PlayerX + Reach);
            int z0 = Mathf.FloorToInt(PlayerZ - Reach), z1 = Mathf.FloorToInt(PlayerZ + Reach);
            float best = Reach * Reach;
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (!World.Map.InBounds(x,z)) continue;
                    if (room != null)
                    {
                        if (World.Map.BlockAt(x,z) != BlockType.Table || !HousePlan.Mill(room,x,z)) continue;
                    }
                    else
                    {
                        if (World.Map.BlockAt(x,z) != BlockType.SawBench) continue;
                        BuildingInfo b = World.BuildingAtFootprint(x,z);
                        if (b == null || b.Destroyed || !BuildingKind.HasOpenDeck(b.Kind,b.Faction)) continue;
                    }
                    float dx = x + 0.5f - PlayerX, dz = z + 0.5f - PlayerZ;
                    float d = dx * dx + dz * dz;
                    if (d > best) continue;
                    best = d;
                    InteractTargetId = BenchTarget;
                    BenchX = x;
                    BenchZ = z;
                }
            }
        }

        void UpdateBuilding(InputState inp)
        {
            if (BuildSlot <= 0) return;
            if (inp.Cancel || Input.GetMouseButtonDown(1))
            {
                BuildSlot = 0;
                return;
            }
            PreviewX = Mathf.FloorToInt(inp.AimPoint.x);
            PreviewZ = Mathf.FloorToInt(inp.AimPoint.z);
            string reason;
            PreviewValid = BuildRules.CanPlaceAt(World.Map, World.Zones, World.MainWidth, PreviewX, PreviewZ, out reason);
            float dx = PreviewX + 0.5f - PlayerX, dz = PreviewZ + 0.5f - PlayerZ;
            if (PreviewValid && dx * dx + dz * dz > BuildRules.MaxPlaceDistance * BuildRules.MaxPlaceDistance)
            {
                PreviewValid = false;
                reason = "Too far away.";
            }
            if (PreviewValid && Light.Indoors)
            {
                PreviewValid = false;
                reason = "You can't build indoors.";
            }
            ItemDef placing=World.Inventory.Get(BuildSlot).Def;
            if(PreviewValid && placing!=null && (placing.PlacesBlock==BlockType.LumberWall || placing.PlacesBlock==BlockType.Door))
            {
                foreach(ClientEntity entity in World.Entities.Values)
                {
                    if(entity.Dying || entity.IsLootBag || !HotW.Shared.Collision.BlocksTimberPlacement(World.Map,PreviewX,PreviewZ,
                        placing.PlacesBlock,entity.X,entity.Z,entity.Radius)) continue;
                    PreviewValid=false;
                    reason="Someone is in the way.";
                    break;
                }
            }
            PreviewReason = reason;
            if (InputEnabled && !_input.PointerOverUi && Input.GetMouseButtonDown(0) && PreviewValid)
            {
                PlaceBlockMsg pb = new PlaceBlockMsg();
                pb.X = PreviewX;
                pb.Z = PreviewZ;
                pb.Slot = (byte)BuildSlot;
                _net.Send(pb);
            }
        }

        /// <summary>
        /// Number keys and right click use items. Loose containers reveal the sockets for manual placement.
        /// </summary>
        public void UseSlot(int slot)
        {
            if (slot == InventoryLayout.Bag1) return;
            InventoryMsg inv = World.Inventory;
            if (inv == null) return;
            ItemStack s = inv.Get(slot);
            ItemDef d = s.Def;
            if (d == null) return;
            int to = -1;
            if (InventoryLayout.IsEquip(slot) || InventoryLayout.IsContainerSlot(slot))
            {
                // Take it off into the first free slot of another container.
                for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total && to < 0; i++)
                {
                    if (!inv.Get(i).IsEmpty || !InventoryLayout.ItemSlotOpen(inv.Slots, i)) continue;
                    if (InventoryLayout.IsContainerSlot(slot) && InventoryLayout.ContainerOf(i) == slot) continue;
                    to = i;
                }
            }
            else if (d.PlacesBlock != BlockType.None)
            {
                BuildSlot = BuildSlot == slot ? 0 : slot;
                return;
            }
            else if (d.IsWeapon || d.Category == ItemCategory.Ammo)
            {
                to = InventoryLayout.Weapon;
            }
            else if (d.IsGear)
            {
                to = InventoryLayout.EquipSlotFor(d);
            }
            else if (d.IsContainer)
            {
                // A click reveals the sockets. Drag the item into the one you want.
                ShowAllBags = true;
                return;
            }
            if (to < 0 || to == slot) return;
            MoveItem(slot,to);
        }

        string _abilityHint;
        float _abilityHintUntil;
        public string AbilityHint { get { return Time.time < _abilityHintUntil ? _abilityHint : null; } }

        /// <summary>Shift: the equipped ability, aimed where the mouse (or right stick) points.</summary>
        void UseAbility(InputState inp)
        {
            InventoryMsg inv = World.Inventory;
            ItemDef gear = inv != null ? inv.Get(InventoryLayout.Ability).Def : null;
            if (gear == null || gear.Ability == GearAbility.None)
            {
                // Repeated presses share one line above the panel.
                _abilityHint = gear == null ? "No ability equipped" : "No active effect yet";
                _abilityHintUntil = Time.time + 1.15f;
                return;
            }
            if (Local.AbilityCooldownLeft > 0f) return;
            UseAbilityMsg m = new UseAbilityMsg();
            m.X = inp.AimPoint.x;
            m.Z = inp.AimPoint.z;
            _net.Send(m);
        }

        public void LateUpdate()
        {
            WorldArt.AnimateWater(Time.time);
            _batch.Begin(Rig.Cam);
            if (Console.CloseUp) { _batch.End(); return; }
            _streetLife.Draw(_batch, Light, Rig.Cam, PlayerX, PlayerZ, _audio);
            foreach (ClientEntity e in World.Entities.Values)
            {
                if (e.Dying) continue;
                if (Time.time-e.LevelAt<.66f && Light.IsVisible(e.X,e.Z))
                    Effects.DrawPulse(_batch,e,Time.time-e.LevelAt);
                if (e.FearedUntil > Time.time || e.BlindedUntil > Time.time || e.VanishedUntil > Time.time)
                    Effects.DrawControl(_batch, e, Time.time);
                if (e.Warning != null) _audio.Warning(e, Time.time);
                if (e.Warning != null || e.MeleeMark != null) Effects.DrawWarning(_batch, Light, e, Time.time);
                float body = e.Radius * (e.Def != null ? Mathf.Max(1f, e.Def.SpriteScale * 0.8f) : 1f);
                if(e.Body!=null)
                {
                    _views.LarvaContact(_batch,e,World.Map,Console.ActorOpacity);
                    Effects.LarvaTrail(e);
                }
                // Wading, the shadow would be under the water: a faint ripple rings the waterline instead.
                if (World.Map.Wading(e.X, e.Z)) Effects.Ripple(_batch, e.X, e.Z, body, Time.time + e.Id * 0.37f);
                else if (e.Def != null && (e.Def.SpriteKey == "maggot" || e.Def.SpriteKey == "rat" || e.Def.SpriteKey == "ditch_heron"))
                    Effects.CreatureShadow(_batch, e, Console.ActorOpacity);
                else if (e.Body==null && e.VanishedUntil <= Time.time) Effects.Shadow(_batch, e.X, e.Z, body, Console.ActorOpacity);
                if (EntityAnim.Has(e.Anim, EntityAnim.Casting))
                {
                    float p = e.IsLocal ? Local.State.CastProgress : 0.5f;
                    if (e.IsWickedPlayer) _views.DrawHandMagic(_batch, e, p);
                    Color ring = e.IsWickedPlayer ? new Color(1f, 0.05f, 0.08f) : new Color(0.8f, 0.6f, 1f);
                    Effects.GroundRing(_batch, e.X, e.Z, 0.5f + p * 0.7f, ring, 0.35f + 0.5f * p);
                }
            }
            if (InteractTargetId==HousePlan.CanTarget && Light.Interior!=null)
            {
                int cx,cz;
                HousePlan.CanTile(Light.Interior,out cx,out cz);
                Effects.GroundRing(_batch,cx+.5f,cz+.5f,.49f,new Color(1f,.9f,.4f),.52f);
            }
            else if (InteractTargetId == BenchTarget)
                Effects.GroundRing(_batch, BenchX + 0.5f, BenchZ + 0.5f, 0.7f + 0.08f * Mathf.Sin(Time.time * 5f), new Color(1f, 0.9f, 0.4f), 0.7f);
            else if (InteractTargetId != 0)
            {
                ClientEntity t = World.Find(InteractTargetId);
                if (t != null)
                {
                    float radius = t.IsLootBag ? .55f : Mathf.Clamp(.38f*(t.Def!=null?t.Def.SpriteScale:1),.26f,.75f);
                    Effects.GroundRing(_batch,t.X,t.Z,radius*(1+.05f*Mathf.Sin(Time.time*3f)),new Color(1f,.9f,.4f),.7f);
                }
            }
            DrawAimLine();
            if (BuildSlot > 0)
            {
                Color32 c = PreviewValid ? new Color32(90, 255, 110, 90) : new Color32(255, 80, 70, 90);
                _batch.Ground(PreviewX + 0.5f, PreviewZ + 0.5f, 0.03f, 0.5f, 0.5f, 0f, EffectBatch.CellSolid, c, EffectBatch.Alpha);
                ItemDef placing=World.Inventory.Get(BuildSlot).Def;
                if(placing!=null && placing.PlacesBlock==BlockType.LumberWall)
                {
                    TileMap.Shape shape=TileMap.TimberShape(PreviewX,PreviewZ,World.Map.TimberMask(PreviewX,PreviewZ));
                    c.a=217;
                    for(int i=0;i<shape.Count;i++)
                    {
                        TileMap.Box b=shape[i];
                        _batch.Ground((b.Left+b.Right)*.5f,(b.Top+b.Bottom)*.5f,.042f,
                            (b.Right-b.Left)*.5f,(b.Top-b.Bottom)*.5f,0,EffectBatch.CellSolid,c,EffectBatch.Alpha);
                    }
                }
                Effects.GroundRing(_batch, PlayerX, PlayerZ, BuildRules.MaxPlaceDistance, new Color(1f, 1f, 1f), 0.15f);
            }
            Effects.LightGlows(_batch, Light.StaticLights, Light.Darkness, PlayerX, PlayerZ);
            _fire.Draw(_batch, PlayerX, PlayerZ, Light.Darkness, Light.Indoors);
            Effects.Draw(_batch);
            Projectiles.Draw(_batch, Light);
            BuildingInfo inside = Light.Interior;
            if (inside != null && inside.OnFire) Effects.BurningSurroundings(_batch, inside, PlayerX, PlayerZ);
            _batch.End();
        }

        /// <summary>
        /// Firearms, only while aiming (right click held): two lines show the arc a shot can fly in (it narrows
        /// the longer you aim) and the bullet's path and its ricochets are traced. Orbs never ricochet, so they
        /// get neither.
        /// </summary>
        void DrawAimLine()
        {
            if (!Local.Initialized || Me == null || Me.Dying || !Local.IsAiming) return;
            ItemDef w = World.UsableWeapon();
            if (w == null || w.Weapon != WeaponType.Firearm) return;
            float ox = Local.RenderX - Local.State.X, oz = Local.RenderZ - Local.State.Z;
            float aim = _input.State.AimAngle;
            int surplus = Balance.PrecisionSurplus(World.Stats != null ? World.Stats.Precision : 0, w.Tier);
            float half = Balance.GunArc(w.GunClass, surplus, Local.State.Focus) * 0.5f * Mathf.Deg2Rad;
            float len = Mathf.Min(w.Range, 7f);
            float px = Local.RenderX, pz = Local.RenderZ;
            Color32 edge = new Color32(245, 212, 160, 171);
            for (int k = -1; k <= 1; k += 2)
            {
                float a = aim + k * half;
                float sx, sz;
                for (float reach = .5f; reach < len; reach += .56f)
                {
                    float end = Mathf.Min(len, reach + .37f);
                    sx = px + Mathf.Cos(a)*reach;
                    sz = pz + Mathf.Sin(a)*reach;
                    float ex = px + Mathf.Cos(a)*end, ez = pz + Mathf.Sin(a)*end;
                    _batch.GroundLine(sx,sz,ex,ez,.054f,.064f,new Color32(28,16,14,142),EffectBatch.Alpha);
                    _batch.GroundLine(sx,sz,ex,ez,.06f,.028f,edge,EffectBatch.Alpha);
                }
            }
            _aimXs.Clear();
            _aimZs.Clear();
            ProjectileSim.TracePath(World.Map, Local.State.X, Local.State.Z, aim, w.Range, w.Ricochet, _aimXs, _aimZs);
            Color32 line = new Color32(255, 145, 83, 130);
            for (int i = 0; i + 1 < _aimXs.Count; i++)
            {
                byte a = (byte)Mathf.Max(40, 140 - i * 30);
                line.a = a;
                _batch.GroundLine(_aimXs[i] + ox, _aimZs[i] + oz, _aimXs[i + 1] + ox, _aimZs[i + 1] + oz, .054f, .085f, new Color32(25,13,17,a), EffectBatch.Alpha);
                _batch.GroundLine(_aimXs[i] + ox, _aimZs[i] + oz, _aimXs[i + 1] + ox, _aimZs[i + 1] + oz, 0.06f, 0.035f, line, EffectBatch.Additive);
                if (i > 0) _batch.Ground(_aimXs[i] + ox, _aimZs[i] + oz, 0.07f, 0.12f, 0.12f, 0f, EffectBatch.CellDot, new Color32(255, 220, 160, a), EffectBatch.Additive);
            }
        }

        public void Dispose()
        {
            UpdateFallingTrees(true);
            Console.Dispose();
            _chunks.Dispose();
            _views.Dispose();
            _streetLife.Dispose();
            _buildings.Dispose();
            _attachments.Dispose();
            _batch.Dispose();
            Light.Dispose();
            if (_root != null) UnityEngine.Object.Destroy(_root);
            Rig.Cam.backgroundColor = Color.black;
            Rig.Cam.rect = new Rect(0f, 0f, 1f, 1f);
        }
    }
}
