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
        readonly EffectBatch _batch;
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
        public bool ShowAllBags;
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
            Rig = new CameraRig(cam, settings.StartYaw, settings.Zoom);
            Light = new LightField(World);
            BuildingModels buildingModels = new BuildingModels();
            _chunks = new ChunkRenderer(World, buildingModels, _root.transform);
            _views = new EntityViews(_root.transform);
            _buildings = new BuildingRenderer(World, buildingModels, _root.transform);
            _attachments = new BuildingAttachments(World, buildingModels, _root.transform);
            _fire = new FireSprites(World, buildingModels);
            Effects = new EffectsManager(World, buildingModels);
            Projectiles = new ProjectileManager(World, Effects);
            _batch = new EffectBatch();
        }

        public float PlayerX { get { return Local.Initialized ? Local.RenderX : 0f; } }
        public float PlayerZ { get { return Local.Initialized ? Local.RenderZ : 0f; } }
        public int ChunkVertices { get { return _chunks.Vertices; } }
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
                case S2C.Chunk: World.ApplyChunk((ChunkMsg)m); break;
                case S2C.TileChanges: OnTileChanges((TileChangesMsg)m); break;
                case S2C.EntitySpawn: OnSpawn((EntitySpawnMsg)m); break;
                case S2C.EntityDespawn: OnDespawn((EntityDespawnMsg)m); break;
                case S2C.EntityUpdates: OnUpdates((EntityUpdatesMsg)m); break;
                case S2C.PlayerState:
                {
                    PlayerStateMsg ps = (PlayerStateMsg)m;
                    Local.OnPlayerState(ps);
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
                    World.Inventory = (InventoryMsg)m;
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

        void OnTileChanges(TileChangesMsg m)
        {
            for (int i = 0; i < m.Changes.Count; i++)
            {
                TileChange c = m.Changes[i];
                byte old = World.Map.BlockAt(c.X, c.Z);
                if (old != c.Block && World.Map.IsLoadedAt(c.X, c.Z))
                {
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
            e.Faction = m.Faction;
            e.Name = m.Name ?? "";
            e.Level = m.Level;
            e.Hp = m.Hp;
            e.MaxHp = m.MaxHp;
            e.HpFraction = m.MaxHp > 0 ? Mathf.Clamp01(m.Hp / (float)m.MaxHp) : 1f;
            e.Flags = m.Flags;
            e.Armour = m.Armour;
            e.Hat = m.Hat;
            e.IsLocal = m.Id == World.MyId;
            ItemDef w = e.Def != null ? Items.Get(e.Def.Weapon) : null;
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
                e.Dying = true;
                e.DeathTime = Time.time;
                Effects.Death(e.X, e.Z, DeathColor(e));
            }
            else
            {
                World.Entities.Remove(m.Id);
                if (InteractTargetId == m.Id) InteractTargetId = 0;
            }
        }

        static Color DeathColor(ClientEntity e)
        {
            if (e.Faction == FactionId.Hollow) return new Color(0.5f, 0.25f, 0.6f);
            if (e.TypeId == EntityTypes.Wisp) return new Color(0.5f, 0.9f, 1f);
            return new Color(0.55f, 0.08f, 0.08f);
        }

        void OnUpdates(EntityUpdatesMsg m)
        {
            World.Clock.Observe(m.Time);
            for (int i = 0; i < m.Updates.Count; i++)
            {
                EntityUpdate u = m.Updates[i];
                ClientEntity e = World.Find(u.Id);
                if (e == null || e.IsLocal || e.Dying) continue;
                e.AddSnapshot(m.Time, u.X, u.Z, MathUtil.DequantizeAngle(u.Facing), u.Anim);
                e.HpFraction = u.Hp / 255f;
                if (e.MaxHp > 0) e.Hp = Mathf.RoundToInt(e.HpFraction * e.MaxHp);
            }
        }

        void OnAction(EntityActionMsg m)
        {
            ClientEntity e = World.Find(m.Id);
            if (e == null) return;
            float angle = MathUtil.DequantizeAngle(m.Angle);
            float now = Time.time;
            ItemDef w = e.Def != null ? Items.Get(e.Def.Weapon) : null;
            if (e.IsLocal) w = World.UsableWeapon();
            Color col = ItemColor(w);
            if (m.Action != EntityActionType.LevelUp) e.RecordAction(m.Action, now, angle, m.Param);
            switch (m.Action)
            {
                case EntityActionType.MeleeSwing:
                    Effects.MeleeSwing(e.X, e.Z, angle, w != null ? w.Range : 1.6f, w != null ? w.Cooldown : e.Cooldown, col, false);
                    break;
                case EntityActionType.Fire:
                    Effects.MuzzleFlash(e.X, e.Z, angle, new Color(1f, 0.7f, 0.3f));
                    break;
                case EntityActionType.OrbBolt:
                    Effects.OrbFlash(e.X, e.Z, angle, ProjectileManager.ColorFor(w != null ? w.ProjectileKind : ProjectileKind.OrbBolt, w, e.Faction), false);
                    break;
                case EntityActionType.CastRelease:
                    Effects.OrbFlash(e.X, e.Z, angle, ProjectileManager.ColorFor(w != null ? w.BigProjectileKind : ProjectileKind.OrbBig, w, e.Faction), true);
                    break;
                case EntityActionType.LevelUp:
                    Effects.LevelUp(e.X, e.Z);
                    AddPopup(e.X, e.Z, 1.6f, "LEVEL " + (int)m.Param + "!", new Color(1f, 0.85f, 0.3f));
                    if (!e.IsLocal) e.Level = (int)m.Param;
                    break;
                case EntityActionType.PistolWhip:
                    Effects.MeleeSwing(e.X, e.Z, angle, Balance.WhipRange, Balance.WhipCooldown, col, false);
                    break;
                case EntityActionType.Stunned:
                    e.StunnedUntil = now + m.Param;
                    AddPopup(e.X, e.Z, 1.5f, "Stunned", new Color(1f, 0.9f, 0.45f));
                    break;
                case EntityActionType.Ability:
                {
                    // Param = ability * 100 + distance to the target point.
                    int ability = Mathf.FloorToInt(m.Param / 100f);
                    float dist = m.Param - ability * 100f;
                    float tx = e.X + Mathf.Cos(angle) * dist, tz = e.Z + Mathf.Sin(angle) * dist;
                    switch (ability)
                    {
                        case ChainAbility.HealBurst: Effects.HealBurst(e.X, e.Z, Balance.HealRadius); break;
                        case ChainAbility.Blast: Effects.Blast(tx, tz, Balance.BlastRadius); break;
                        case ChainAbility.Haste: Effects.Haste(e.X, e.Z, Balance.HasteRadius); break;
                    }
                    break;
                }
            }
        }

        void OnDamage(DamageMsg m)
        {
            ClientEntity e = World.Find(m.TargetId);
            if (e == null) return;
            e.Hp = m.TargetHp;
            if (e.MaxHp > 0) e.HpFraction = Mathf.Clamp01(m.TargetHp / (float)e.MaxHp);
            if ((m.Flags & DamageFlags.Heal) != 0)
            {
                AddPopup(e.X, e.Z, 1.3f * (e.Def != null ? Mathf.Max(1f, e.Def.SpriteScale) : 1f), "+" + m.Amount, new Color(0.45f, 1f, 0.5f));
                return;
            }
            e.LastHitTime = Time.time;
            Color c;
            if (e.IsLocal) c = new Color(1f, 0.3f, 0.25f);
            else if ((m.Flags & DamageFlags.Environment) != 0) c = new Color(1f, 0.55f, 0.2f);
            else if (m.SourceId == World.MyId) c = (m.Flags & DamageFlags.Dash) != 0 ? new Color(0.6f, 0.9f, 1f) : new Color(1f, 0.95f, 0.6f);
            else c = new Color(0.85f, 0.85f, 0.85f);
            string text = m.Amount.ToString();
            if ((m.Flags & DamageFlags.Ricochet) != 0) text += "*";
            AddPopup(e.X, e.Z, 1.3f * (e.Def != null ? Mathf.Max(1f, e.Def.SpriteScale) : 1f), text, c);
        }

        public void AddPopup(float x, float z, float y, string text, Color color)
        {
            FloatingText f = new FloatingText();
            f.X = x + UnityEngine.Random.Range(-0.2f, 0.2f);
            f.Z = z;
            f.Y = y;
            f.Text = text;
            f.Color = color;
            f.Start = Time.time;
            Popups.Add(f);
            if (Popups.Count > 60) Popups.RemoveAt(0);
        }

        // ------------------------------------------------------------------ local prediction events

        void OnLocalSimEvent(SimEvent ev, ItemDef w)
        {
            if (Me == null || w == null) return;
            float now = Time.time;
            Color col = ItemColor(w);
            switch (ev.Type)
            {
                case SimEventType.MeleeSwing:
                    Me.RecordAction(EntityActionType.MeleeSwing, now, ev.Angle, 0f);
                    Effects.MeleeSwing(ev.X, ev.Z, ev.Angle, w.Range, w.Cooldown, col, false);
                    break;
                case SimEventType.DashStart:
                    Me.RecordAction(EntityActionType.DashStart, now, ev.Angle, 0f);
                    break;
                case SimEventType.PistolWhip:
                    Me.RecordAction(EntityActionType.PistolWhip, now, ev.Angle, 0f);
                    Effects.MeleeSwing(ev.X, ev.Z, ev.Angle, Balance.WhipRange, Balance.WhipCooldown, col, false);
                    break;
                case SimEventType.Fire:
                    Me.RecordAction(EntityActionType.Fire, now, ev.Angle, 0f);
                    Effects.MuzzleFlash(ev.X, ev.Z, ev.Angle, new Color(1f, 0.7f, 0.3f));
                    Projectiles.Predict(World.MyId, ev.ShotSeq, w.ProjectileKind, World.MyFaction, ev.X, ev.Z, ev.Angle,
                        w.ProjectileSpeed, w.Range, w.Ricochet, w.ProjectileRadius, w);
                    break;
                case SimEventType.OrbBolt:
                    Me.RecordAction(EntityActionType.OrbBolt, now, ev.Angle, 0f);
                    Effects.OrbFlash(ev.X, ev.Z, ev.Angle, col, false);
                    Projectiles.Predict(World.MyId, ev.ShotSeq, w.ProjectileKind, World.MyFaction, ev.X, ev.Z, ev.Angle,
                        w.ProjectileSpeed, w.Range, 0f, w.ProjectileRadius, w);
                    break;
                case SimEventType.CastRelease:
                    Me.RecordAction(EntityActionType.CastRelease, now, ev.Angle, 0f);
                    Effects.OrbFlash(ev.X, ev.Z, ev.Angle, col, true);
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
            if (!InputEnabled)
            {
                inp.MoveX = inp.MoveZ = 0f;
                inp.Primary = inp.Secondary = false;
            }

            ItemDef weapon = World.UsableWeapon();
            if (Me != null) Me.Cooldown = weapon != null ? weapon.Cooldown : 0.5f;
            Local.Update(dt, inp, InputEnabled);
            if (inp.ToggleBags) ShowAllBags = !ShowAllBags;
            if (inp.Ability && InputEnabled && Local.Initialized) UseAbility(inp);

            if (Me != null && Local.Initialized)
            {
                float x = Local.RenderX, z = Local.RenderZ;
                float d = Mathf.Sqrt((x - _lastX) * (x - _lastX) + (z - _lastZ) * (z - _lastZ));
                if (d < 3f) Me.Walked += d;
                _lastX = x;
                _lastZ = z;
                Me.SetPositionImmediate(x, z, Local.State.Facing, Local.AnimByte);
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
                if (EntityAnim.Has(e.Anim, EntityAnim.Dashing)) Effects.DashTrail(e.X, e.Z, new Color(0.7f, 0.85f, 1f));
                bool stunned = e.IsLocal ? Local.IsStunned : (EntityAnim.Has(e.Anim, EntityAnim.Stunned) || now < e.StunnedUntil);
                e.Stunned = stunned;
                if (stunned)
                {
                    float top = (e.Def != null ? e.Def.SpriteScale : 1f) * CameraRig.BillboardStretch * 0.95f + 0.1f;
                    Effects.StunStars(e.X, e.Z, top);
                }
                if (EntityAnim.Has(e.Anim, EntityAnim.Casting))
                {
                    float progress = e.IsLocal ? Local.State.CastProgress : 0.5f + 0.5f * Mathf.Sin(now * 6f);
                    ItemDef w = e.IsLocal ? weapon : (e.Def != null ? Items.Get(e.Def.Weapon) : null);
                    Effects.CastCharge(e.X, e.Z, progress, ItemColor(w));
                }
            }
            for (int i = 0; i < _gone.Count; i++) World.Entities.Remove(_gone[i]);

            bool snap = Local.ConsumeTeleport() || _first;
            if (Local.Initialized) _first = false;
            Rig.Update(dt, PlayerX, PlayerZ, inp, Local.IsAiming && weapon != null && weapon.Weapon == WeaponType.Firearm, snap);

            UpdateInteraction(inp);
            UpdateBuilding(inp);

            bool attackHeld = InputEnabled && (inp.Primary || inp.Secondary) && weapon != null;
            _views.Update(World, Rig, now, attackHeld);
            _buildings.Update(Rig.Focus.x, Rig.Focus.z);
            _attachments.Update(dt, PlayerX, PlayerZ, Rig.Focus.x, Rig.Focus.z);
            _chunks.Update(Rig.Focus.x, Rig.Focus.z, snap ? 40f : 4f);
            Effects.Update(dt, PlayerX, PlayerZ, Light.Interior);
            Projectiles.Update(dt);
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
            const float Reach = 2.5f;
            int x0 = Mathf.FloorToInt(PlayerX - Reach), x1 = Mathf.FloorToInt(PlayerX + Reach);
            int z0 = Mathf.FloorToInt(PlayerZ - Reach), z1 = Mathf.FloorToInt(PlayerZ + Reach);
            float best = Reach * Reach;
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (!World.Map.InBounds(x, z) || World.Map.BlockAt(x, z) != BlockType.SawBench) continue;
                    BuildingInfo b = World.BuildingAtFootprint(x, z);
                    if (b == null || b.Destroyed || !BuildingKind.HasOpenDeck(b.Kind, b.Faction)) continue;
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
        /// Uses an inventory slot (number keys, right click): blocks start placing, ammo loads the gun, equipment and
        /// containers are put on (or, from an equipment slot, taken off into the bags).
        /// </summary>
        public void UseSlot(int slot)
        {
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
                int first = d.IsBelt ? InventoryLayout.Belt1 : InventoryLayout.Bag1;
                to = inv.Get(first).IsEmpty ? first : inv.Get(first + 1).IsEmpty ? first + 1 : -1;
            }
            if (to < 0 || to == slot) return;
            InventoryMoveMsg mv = new InventoryMoveMsg();
            mv.From = (byte)slot;
            mv.To = (byte)to;
            _net.Send(mv);
        }

        /// <summary>Space: the chain's ability, aimed where the mouse (or right stick) points.</summary>
        void UseAbility(InputState inp)
        {
            InventoryMsg inv = World.Inventory;
            ItemDef chain = inv != null ? inv.Get(InventoryLayout.Chain).Def : null;
            if (chain == null || chain.Ability == ChainAbility.None)
            {
                AddPopup(PlayerX, PlayerZ, 1.6f, chain == null ? "No chain" : "No ability", new Color(0.8f, 0.8f, 0.8f));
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
            foreach (ClientEntity e in World.Entities.Values)
            {
                if (e.Dying) continue;
                float body = e.Radius * (e.Def != null ? Mathf.Max(1f, e.Def.SpriteScale * 0.8f) : 1f);
                // Wading, the shadow would be under the water: a faint ripple rings the waterline instead.
                if (World.Map.Wading(e.X, e.Z)) Effects.Ripple(_batch, e.X, e.Z, body, Time.time + e.Id * 0.37f);
                else Effects.Shadow(_batch, e.X, e.Z, body);
                if (EntityAnim.Has(e.Anim, EntityAnim.Casting))
                {
                    float p = e.IsLocal ? Local.State.CastProgress : 0.5f;
                    Effects.GroundRing(_batch, e.X, e.Z, 0.5f + p * 0.7f, new Color(0.8f, 0.6f, 1f), 0.35f + 0.5f * p, EffectBatch.Additive);
                }
            }
            if (InteractTargetId == BenchTarget)
                Effects.GroundRing(_batch, BenchX + 0.5f, BenchZ + 0.5f, 0.7f + 0.08f * Mathf.Sin(Time.time * 5f), new Color(1f, 0.9f, 0.4f), 0.7f, EffectBatch.Additive);
            else if (InteractTargetId != 0)
            {
                ClientEntity t = World.Find(InteractTargetId);
                if (t != null)
                    Effects.GroundRing(_batch, t.X, t.Z, 0.7f + 0.08f * Mathf.Sin(Time.time * 5f), new Color(1f, 0.9f, 0.4f), 0.7f, EffectBatch.Additive);
            }
            DrawAimLine();
            if (BuildSlot > 0)
            {
                Color32 c = PreviewValid ? new Color32(90, 255, 110, 90) : new Color32(255, 80, 70, 90);
                _batch.Ground(PreviewX + 0.5f, PreviewZ + 0.5f, 0.03f, 0.5f, 0.5f, 0f, EffectBatch.CellSolid, c, EffectBatch.Alpha);
                Effects.GroundRing(_batch, PlayerX, PlayerZ, BuildRules.MaxPlaceDistance, new Color(1f, 1f, 1f), 0.15f, EffectBatch.Alpha);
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
            if (!Local.Initialized || Me == null || !Local.IsAiming) return;
            ItemDef w = World.UsableWeapon();
            if (w == null || w.Weapon != WeaponType.Firearm) return;
            float ox = Local.RenderX - Local.State.X, oz = Local.RenderZ - Local.State.Z;
            float aim = _input.State.AimAngle;
            int surplus = Balance.DeadeyeSurplus(World.Stats != null ? World.Stats.Deadeye : 0, w.Tier);
            float half = Balance.GunArc(w.GunClass, surplus, Local.State.Focus) * 0.5f * Mathf.Deg2Rad;
            float len = Mathf.Min(w.Range, 7f);
            float px = Local.RenderX, pz = Local.RenderZ;
            Color32 edge = new Color32(255, 200, 120, 150);
            for (int k = -1; k <= 1; k += 2)
            {
                float a = aim + k * half;
                float sx = px + Mathf.Cos(a) * 0.5f, sz = pz + Mathf.Sin(a) * 0.5f;
                _batch.GroundLine(sx, sz, px + Mathf.Cos(a) * len, pz + Mathf.Sin(a) * len, 0.06f, 0.035f, edge, EffectBatch.Additive);
            }
            _aimXs.Clear();
            _aimZs.Clear();
            ProjectileSim.TracePath(World.Map, Local.State.X, Local.State.Z, aim, w.Range, w.Ricochet, _aimXs, _aimZs);
            Color32 line = new Color32(255, 90, 80, 130);
            for (int i = 0; i + 1 < _aimXs.Count; i++)
            {
                byte a = (byte)Mathf.Max(40, 140 - i * 30);
                line.a = a;
                _batch.GroundLine(_aimXs[i] + ox, _aimZs[i] + oz, _aimXs[i + 1] + ox, _aimZs[i + 1] + oz, 0.06f, 0.06f, line, EffectBatch.Additive);
                if (i > 0) _batch.Ground(_aimXs[i] + ox, _aimZs[i] + oz, 0.07f, 0.12f, 0.12f, 0f, EffectBatch.CellDot, new Color32(255, 220, 160, a), EffectBatch.Additive);
            }
        }

        public void Dispose()
        {
            _chunks.Dispose();
            _views.Dispose();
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
