using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Projectile visuals. Shots fired by the local player appear instantly (predicted) and are matched to
    /// the server's projectile by shot number when it arrives; everyone else's appear when the server
    /// announces them. All of them fly through the shared ricochet simulation, so bounces look exactly
    /// like the server's. The server decides hits; the client only stops a projectile early when it
    /// visibly reaches a hostile entity.
    /// </summary>
    public sealed class ProjectileManager
    {
        sealed class Shot
        {
            public int Id;          // server id, 0 while only predicted
            public int OwnerId;
            public ushort ShotSeq;
            public byte Kind;
            public int Faction;
            public ProjectileState State;
            public float Radius;
            public Color Color;
            public float Age, NextTrailAt;
            public bool Predicted;
            public bool Dead;
            public float TrailX, TrailZ;
        }

        readonly ClientWorld _world;
        readonly EffectsManager _fx;
        readonly List<Shot> _shots = new List<Shot>();
        readonly List<PathSegment> _segments = new List<PathSegment>(8);
        readonly List<WallImpact> _impacts = new List<WallImpact>(4);

        public int Count { get { return _shots.Count; } }

        public ProjectileManager(ClientWorld world, EffectsManager fx)
        {
            _world = world;
            _fx = fx;
        }

        public static Color ColorFor(byte kind, ItemDef weapon, int faction)
        {
            switch (kind)
            {
                case ProjectileKind.BulletLight: return new Color(1f, 0.92f, 0.55f);
                case ProjectileKind.BulletMedium: return new Color(1f, 0.75f, 0.35f);
                case ProjectileKind.BulletHeavy: return new Color(1f, 0.5f, 0.25f);
                case ProjectileKind.EnemyBullet: return new Color(1f, 0.45f, 0.35f);
                case ProjectileKind.EnemyBolt:
                case ProjectileKind.EnemyBig:
                    return weapon != null ? TilePalette.FromHex(weapon.Color) : Color.Lerp(TilePalette.Faction(faction), new Color(0.8f, 0.3f, 0.9f), 0.5f);
                default:
                    return weapon != null ? TilePalette.FromHex(weapon.Color) : new Color(0.7f, 0.5f, 1f);
            }
        }

        static bool IsBullet(byte kind)
        {
            return kind == ProjectileKind.BulletLight || kind == ProjectileKind.BulletMedium || kind == ProjectileKind.BulletHeavy || kind == ProjectileKind.EnemyBullet;
        }

        static bool IsBig(byte kind)
        {
            return kind == ProjectileKind.OrbBig || kind == ProjectileKind.EnemyBig;
        }

        /// <summary>Local prediction: called when the local simulation fires.</summary>
        public void Predict(int ownerId, ushort shotSeq, byte kind, int faction, float x, float z, float angle, float speed, float range, float ricochet, float radius, ItemDef weapon)
        {
            Shot s = new Shot();
            s.OwnerId = ownerId;
            s.ShotSeq = shotSeq;
            s.Kind = kind;
            s.Faction = faction;
            s.State = ProjectileState.Create(x, z, angle, speed, range, ricochet);
            s.Radius = radius;
            s.Color = ColorFor(kind, weapon, faction);
            s.Predicted = true;
            s.TrailX = x;
            s.TrailZ = z;
            _shots.Add(s);
        }

        public void OnSpawn(ProjectileSpawnMsg m)
        {
            // Our own predicted shot? Adopt the server id instead of spawning a duplicate.
            for (int i = 0; i < _shots.Count; i++)
            {
                Shot p = _shots[i];
                if (p.Predicted && p.Id == 0 && p.OwnerId == m.OwnerId && p.ShotSeq == m.ShotSeq)
                {
                    p.Id = m.Id;
                    return;
                }
            }
            if (m.OwnerId == _world.MyId)
            {
                // The prediction already ended (or never happened): don't show the shot twice.
                for (int i = 0; i < _recentlyEnded.Count; i++)
                    if (_recentlyEnded[i] == m.ShotSeq) return;
            }
            ClientEntity owner = _world.Find(m.OwnerId);
            ItemDef weapon = owner != null && owner.Def != null ? Items.Get(owner.Def.Weapon) : null;
            if (owner != null && owner.IsLocal) weapon = _world.UsableWeapon();
            Shot s = new Shot();
            s.Id = m.Id;
            s.OwnerId = m.OwnerId;
            s.ShotSeq = m.ShotSeq;
            s.Kind = m.Kind;
            s.Faction = m.Faction;
            s.State = ProjectileState.Create(m.X, m.Z, MathUtil.DequantizeAngle(m.Angle), m.Speed, m.Range, m.Ricochet);
            s.Radius = m.Radius;
            s.Color = ColorFor(m.Kind, weapon, m.Faction);
            s.TrailX = m.X;
            s.TrailZ = m.Z;
            _shots.Add(s);
        }

        readonly List<ushort> _recentlyEnded = new List<ushort>();

        public void OnEnd(ProjectileEndMsg m)
        {
            for (int i = 0; i < _shots.Count; i++)
            {
                Shot s = _shots[i];
                bool match = (s.Id != 0 && s.Id == m.Id) || (s.Id == 0 && s.Predicted && s.OwnerId == m.OwnerId && s.ShotSeq == m.ShotSeq);
                if (!match) continue;
                if (!s.Dead) Impact(s, m.X, m.Z, m.Reason);
                _shots.RemoveAt(i);
                return;
            }
        }

        void Impact(Shot s, float x, float z, byte reason)
        {
            s.Dead = true;
            if (reason == ProjectileEndReason.HitWall) _fx.WallImpact(x, z, false, s.Color);
            else if (reason == ProjectileEndReason.HitEntity) return; // Damage events drive all hit effects.
            else if (!IsBullet(s.Kind)) _fx.Puff(x, z, s.Color);
        }

        public void Update(float dt)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                Shot s = _shots[i];
                s.Age += dt;
                if (s.Dead)
                {
                    // Keep dead predicted shots around briefly so a late server spawn is recognised.
                    if (s.Age > 3f) _shots.RemoveAt(i);
                    continue;
                }
                s.TrailX = s.State.X;
                s.TrailZ = s.State.Z;
                _segments.Clear();
                _impacts.Clear();
                ProjectileSim.Step(_world.Map, ref s.State, dt, _segments, _impacts);
                for (int k = 0; k < _impacts.Count; k++)
                    if (_impacts[k].Bounced) _fx.WallImpact(_impacts[k].X, _impacts[k].Z, true, s.Color);
                float hx, hz;
                if (HitsHostile(s, out hx, out hz))
                {
                    s.State.X = hx;
                    s.State.Z = hz;
                    s.State.Dead = true;
                }
                if (s.State.Dead)
                {
                    s.Dead = true;
                    s.Age = 0f;
                    if (s.Predicted)
                    {
                        _recentlyEnded.Add(s.ShotSeq);
                        if (_recentlyEnded.Count > 32) _recentlyEnded.RemoveAt(0);
                    }
                    if (_impacts.Count > 0 && !_impacts[_impacts.Count - 1].Bounced)
                        _fx.WallImpact(s.State.X, s.State.Z, false, s.Color);
                    else if (!IsBullet(s.Kind))
                        _fx.Puff(s.State.X, s.State.Z, s.Color);
                }
            }
        }

        bool HitsHostile(Shot s, out float hx, out float hz)
        {
            hx = hz = 0f;
            for (int k = 0; k < _segments.Count; k++)
            {
                PathSegment seg = _segments[k];
                float best = 2f;
                foreach (ClientEntity e in _world.Entities.Values)
                {
                    if (e.Id == s.OwnerId || e.Dying || e.IsLootBag) continue;
                    if (!Factions.CanDamage(s.Faction, e.Faction)) continue;
                    if (e.Def != null && e.Def.Invulnerable) continue;
                    float t = MathUtil.SegmentCircle(seg.X0, seg.Z0, seg.X1, seg.Z1, e.X, e.Z, e.Radius + s.Radius);
                    if (t >= 0f && t < best) best = t;
                }
                if (best <= 1f)
                {
                    hx = seg.X0 + (seg.X1 - seg.X0) * best;
                    hz = seg.Z0 + (seg.Z1 - seg.Z0) * best;
                    return true;
                }
            }
            return false;
        }

        public void Draw(EffectBatch batch, LightField light)
        {
            for (int i = 0; i < _shots.Count; i++)
            {
                Shot s = _shots[i];
                if (s.Dead) continue;
                Vector3 p = new Vector3(s.State.X, 0.55f, s.State.Z);
                Color c = s.Color;
                if (IsBullet(s.Kind))
                {
                    Vector3 dir = new Vector3(s.State.DirX, 0f, s.State.DirZ);
                    float len = s.Kind == ProjectileKind.BulletHeavy ? 0.7f : 0.5f;
                    Vector3 side = Vector3.Cross(dir,batch.CameraForward).normalized;
                    batch.Tracer(p-dir*len,p,side*.105f,new Color32(34,17,15,183));
                    batch.Tracer(p-dir*len*.93f,p,side*.061f,new Color32(255,240,216,230));
                    batch.Streak(p - dir * len, p, s.Kind == ProjectileKind.BulletHeavy ? 0.16f : 0.11f, EffectBatch.CellGlow,
                        new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), 255), EffectBatch.Additive);
                    batch.Fleck(p, .17f, 0, EffectBatch.Flash, new Color32(255, 241, 205, 243), EffectBatch.Sparks);
                }
                else
                {
                    bool big = IsBig(s.Kind);
                    float size = Mathf.Max(0.35f, s.Radius * 2.6f) * (1f + Mathf.Sin(s.Age * 30f) * 0.08f);
                    bool wicked = s.Faction == FactionId.Wicked && (s.Kind == ProjectileKind.OrbBolt || s.Kind == ProjectileKind.OrbBig);
                    if (wicked)
                    {
                        // Let the hand flash show through before the travelling spell reaches full brightness.
                        float launch = Mathf.Clamp01(s.Age / 0.09f);
                        size *= Mathf.Lerp(0.35f, 1f, launch);
                        c = Color.Lerp(new Color(1f,.05f,.09f), new Color(.74f,.08f,.045f), launch);
                    }
                    Color32 glow = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), 230);
                    Vector3 tail = new Vector3(s.State.DirX,0,s.State.DirZ);
                    batch.EnergyShot(p,tail,size,s.Age,glow,new Color32(255,242,222,230),big);
                    // Emitting every render frame piles up additive light over the casting pose.
                    if (wicked)
                    {
                        if (s.Age >= 0.09f && s.Age >= s.NextTrailAt)
                        {
                            _fx.DashTrail(s.State.X, s.State.Z, c);
                            s.NextTrailAt = s.Age + (big ? 1f / 60f : 1f / 30f);
                        }
                    }
                    else if (big || Random.value < 0.5f)
                        _fx.DashTrail(s.State.X, s.State.Z, c);
                    light.AddLight(s.State.X, s.State.Z, big ? 4f : 2.2f, c, big ? 0.7f : 0.35f);
                }
            }
        }

        public void Clear()
        {
            _shots.Clear();
        }
    }
}
