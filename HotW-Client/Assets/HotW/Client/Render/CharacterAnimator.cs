using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Chooses the action and fallback pose. WickedMotion samples detailed clips within these windows.
    ///   Stand    alternates at a set speed, twice as fast below 50% health.
    ///   Walk     alternates with distance travelled, so faster movement animates faster.
    ///   Firearm  aim sprite while right click is held; after a shot the shot sprite, then briefly the aim sprite.
    ///   Melee    ready sprite then swing sprite, timed relative to the weapon cooldown.
    ///            Dash: first sprite at the start of the dash, second for the rest of it.
    ///   Orb      bolt: ready sprite then quickly the shoot sprite. Charged cast: first sprite while casting,
    ///            second when the big projectile is released.
    ///   Pistol whip (a firearm with no ammo): the melee ready and swing sprites.
    ///   Stunned  holds the first standing sprite.
    /// All timings live on the SpriteSet so they can be tuned per entity without touching code.
    /// </summary>
    public static class CharacterAnimator
    {
        /// <summary>Seconds of the ready and swing sprites of a pistol whip.</summary>
        const float WhipReadyTime = 0.06f, WhipSwingTime = 0.22f;

        public struct Pose
        {
            public int Row;
            public int Frame;
            public int Direction;
            public bool Flip;
        }

        /// <summary>Facing relative to the camera: Down = towards the viewer, Up = away.</summary>
        public static int DirectionFor(float facing, float yawDegrees)
        {
            float forward = (90f - yawDegrees) * Mathf.Deg2Rad;
            float rel = MathUtil.WrapAngle(facing - forward);
            float a = Mathf.Abs(rel);
            if (a <= Mathf.PI * 0.25f) return SpriteSet.DirUp;
            if (a >= Mathf.PI * 0.75f) return SpriteSet.DirDown;
            return rel > 0f ? SpriteSet.DirLeft : SpriteSet.DirRight;
        }

        /// <summary>True when the facing points to the left half of the screen.</summary>
        public static bool FacesScreenLeft(float facing, float yawDegrees)
        {
            float forward = (90f - yawDegrees) * Mathf.Deg2Rad;
            float rel = MathUtil.WrapAngle(facing - forward);
            return rel > 0.05f && rel < Mathf.PI - 0.05f;
        }

        /// <param name="attackHeld">Whether an attack button is held (known for the local player only).</param>
        public static Pose Pick(SpriteSet set, ClientEntity e, double now, float yawDegrees, bool attackHeld)
        {
            Pose p = new Pose();
            float facing = e.Warning != null && e.Warning.Action == EntityActionType.MeleeWindup
                ? MathUtil.DequantizeAngle(e.Warning.Angle) : e.Facing;
            p.Direction = DirectionFor(facing, yawDegrees);
            p.Flip = !set.Directional && set.FlipToFace && FacesScreenLeft(facing, yawDegrees);
            byte anim = e.Anim;
            WeaponType weapon = EntityAnim.Weapon(anim);

            if (EntityAnim.Has(anim, EntityAnim.Dashing) || (e.IsPlayer && !e.Stunned && now - e.DashAt < Balance.DashDuration))
            {
                p.Row = SpriteSet.RowDash;
                p.Frame = now - e.DashAt < set.DashStartTime ? 0 : 1;
                return p;
            }
            // Holding the button starts charging again immediately. Show the release first.
            bool releasing = now - e.ReleaseAt < set.ReleaseTime;
            if (releasing || EntityAnim.Has(anim, EntityAnim.Casting))
            {
                p.Row = SpriteSet.RowCast;
                p.Frame = releasing ? 1 : 0;
                return p;
            }
            double whip = now - e.WhipAt;
            if (whip < WhipReadyTime + WhipSwingTime)
            {
                p.Row = SpriteSet.RowMelee;
                p.Frame = whip < WhipReadyTime ? 0 : 1;
                return p;
            }
            if (e.Stunned)
            {
                p.Row = SpriteSet.RowStand;
                p.Frame = 0;
                return p;
            }

            if (e.Warning != null && e.Warning.Action == EntityActionType.MeleeWindup)
            {
                p.Row = SpriteSet.RowMelee;
                p.Frame = 0;
                return p;
            }

            switch (weapon)
            {
                case WeaponType.Firearm:
                {
                    double since = now - e.ShotAt;
                    if (since < set.ShotTime)
                    {
                        p.Row = SpriteSet.RowFirearm;
                        p.Frame = 1;
                        return p;
                    }
                    if (EntityAnim.Has(anim, EntityAnim.Aiming) || since < set.ShotTime + set.AimAfterShotTime)
                    {
                        p.Row = SpriteSet.RowFirearm;
                        p.Frame = 0;
                        return p;
                    }
                    break;
                }
                case WeaponType.Melee:
                {
                    double since = now - e.SwingAt;
                    if (e.IsWickedPlayer && since < MeleeSim.SwingDuration(e.Cooldown) * 1.55)
                    {
                        p.Row = SpriteSet.RowMelee;
                        p.Direction = DirectionFor(e.ActionAngle, yawDegrees);
                        return p;
                    }
                    ItemDef natural = !e.IsPlayer && e.Def != null ? Items.Get(e.Def.Weapon) : null;
                    if (natural != null && natural.Style != MeleeStyle.Swing)
                    {
                        double phase = since / MeleeSim.SwingDuration(e.Cooldown);
                        if (phase >= 1.34) break;
                        float strike = natural.Style == MeleeStyle.Rake ? MeleeSim.RakeContact :
                            natural.Style == MeleeStyle.Bite ? MeleeSim.BiteContact : .35f;
                        p.Row = SpriteSet.RowMelee;
                        p.Frame = phase < strike ? 0 : 1;
                        return p;
                    }
                    float cd = Mathf.Max(0.2f, e.Cooldown);
                    float ready = set.ReadyPortion * cd, swing = set.SwingPortion * cd;
                    if (since < ready || (attackHeld && since >= ready + swing))
                    {
                        p.Row = SpriteSet.RowMelee;
                        p.Frame = 0;
                        return p;
                    }
                    if (since < ready + swing)
                    {
                        p.Row = SpriteSet.RowMelee;
                        p.Frame = 1;
                        return p;
                    }
                    break;
                }
                case WeaponType.Orb:
                {
                    double since = now - e.BoltAt;
                    if (since < set.BoltReadyTime || (attackHeld && since >= set.BoltReadyTime + set.BoltShootTime))
                    {
                        p.Row = SpriteSet.RowOrb;
                        p.Frame = 0;
                        return p;
                    }
                    if (since < set.BoltReadyTime + set.BoltShootTime)
                    {
                        p.Row = SpriteSet.RowOrb;
                        p.Frame = 1;
                        return p;
                    }
                    break;
                }
            }

            if (EntityAnim.Has(anim, EntityAnim.Moving))
            {
                p.Row = SpriteSet.RowWalk;
                p.Frame = Mathf.FloorToInt(e.Walked / Mathf.Max(0.05f, set.WalkStride)) & 1;
                return p;
            }

            float period = set.StandFrameTime;
            if (e.HpFraction < 0.5f) period /= Mathf.Max(1f, set.LowHealthSpeedup);
            p.Row = SpriteSet.RowStand;
            p.Frame = Mathf.FloorToInt((float)((now + (e.Id % 7) * 0.13) / Mathf.Max(0.05f, period))) & 1;
            return p;
        }
    }
}
