using HotW.Shared;
using static HotW.Shared.EntityActionType;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    // Observe movement in the world, never the player's queued inputs. Discard gaps
    // (including a previous wind-up) and jumps such as a dash or a teleport.
    void Observe(NpcEntity n, ServerEntity t)
    {
        float dt = (float)(Time - n.ObservedAt);
        if (n.ObservedTarget != t.Id || dt > 2.5f) n.ChaseStarted = Time;
        if (n.ObservedTarget == t.Id && dt < .085f) return;
        if (n.ObservedTarget != t.Id || dt > .2f || Dist(n.ObservedX, n.ObservedZ, t.X, t.Z) > dt * 8f)
        {
            n.ObservedTarget = t.Id;
            n.TrackingSince = Time;
            n.LeadX = n.LeadZ = 0;
        }
        else
        {
            float blend = 1 - MathF.Exp(-dt * 15);
            n.LeadX += ((t.X - n.ObservedX) / dt - n.LeadX) * blend;
            n.LeadZ += ((t.Z - n.ObservedZ) / dt - n.LeadZ) * blend;
        }
        n.ObservedX = t.X; n.ObservedZ = t.Z; n.ObservedAt = Time;
    }

    void PrepareMelee(NpcEntity n, float angle, float x, float z, float delay)
    {
        float cooldown = Balance.AttackCooldown(n.Ctx.Weapon, n.Ctx.Haste);
        if (n.TypeId == EntityTypes.DitchHeron && n.Ctx.Weapon.Id == Items.HeronBill)
        {
            n.DoublePeck = n.FollowUntil > Time;
            n.FollowUntil = 0;
            if (n.DoublePeck) delay = .29f;
            n.Airborne = true;
        }
        n.Sim.AttackCooldown = MeleeSim.NpcInterval(cooldown, delay);
        n.Sim.Facing = angle;
        n.Input = default;
        n.Windup = new EntityActionMsg {
            Id = n.Id, Action = MeleeWindup, Started = Time, Param = delay,
            Angle = MathUtil.QuantizeAngle(angle), FromX = n.X, FromZ = n.Z, ToX = x, ToZ = z
        };
        SendNear(n.Windup, n.Space, n.X, n.Z, ViewRadius + 4);
    }

    // Pick one footfall, then freeze both the origin and the aim in the warning.
    bool TryHeronStep(NpcEntity n, ServerEntity t, ItemDef w, float distance)
    {
        if (distance > w.Range + .88f || distance < .05f || n.IsStatic || n.Def.Speed <= 0 ||
            n.Sim.Stun > 0 || n.SlowTimer > 0 || n.Sim.HitSlow > 0 || n.Sim.AttackCooldown > 0 ||
            n.Swing != null || !n.Ctx.CanAttack || !CanHit(n,t)) return false;

        float dx = (t.X-n.X)/distance, dz = (t.Z-n.Z)/distance;
        float forward = Math.Clamp(distance - w.Range * .72f, 0, 1.15f);
        // Reuse the direction of the first impact. Sidestepping on hit beats the combo,
        // while retreating along the knockback line stays dangerous.
        if (n.FollowUntil > Time)
        {
            float endX = n.X, endZ = n.Z;
            float step = Math.Min(forward,.94f);
            if (!Collision.Move(Map,ref endX,ref endZ,MathF.Cos(n.FollowAim)*step,MathF.Sin(n.FollowAim)*step,n.Radius,n.Faction)
                && SpaceAt(endX,endZ)==n.Space)
            {
                PrepareMelee(n,n.FollowAim,endX,endZ,.29f);
                return true;
            }
            n.FollowUntil = 0;
        }
        float side = Math.Min(.78f, distance * .64f) * (n.StepLeft ? -1 : 1);
        for (int i = 0; i < 2; i++, side = -side)
        {
            float x = n.X, z = n.Z;
            if (Collision.Move(Map, ref x, ref z, dx*forward - dz*side, dz*forward + dx*side, n.Radius, n.Faction)
                || SpaceAt(x,z) != n.Space || !LineOfSight(x,z,t.X,t.Z)) continue;
            float aim = MathF.Atan2(t.Z-z + n.LeadZ*.21f, t.X-x + n.LeadX*.21f);
            n.StepLeft = side > 0;
            PrepareMelee(n, aim, x, z, MeleeSim.NpcWindup(Balance.AttackCooldown(w,n.Ctx.Haste)));
            return true;
        }
        return false; // In tight quarters the normal standing strike still works.
    }

    // Commit a short step into striking distance if the target hovers beyond reach
    // or backs away. The path deals no damage. A sidestep leaves the attacker exposed.
    bool TryAdvance(NpcEntity n, ServerEntity t, ItemDef w, float distance)
    {
        if (n.TypeId == EntityTypes.DitchHeron && w.Id == Items.HeronBill) return TryHeronStep(n,t,w,distance);
        if (n.TypeId == EntityTypes.StrayDog || n.IsStatic || n.Def.Speed <= 0 || n.SlowTimer > 0 ||
            n.Sim.Stun > 0 || n.Sim.HitSlow > 0 || n.Sim.AttackCooldown > 0 || n.Swing != null ||
            !n.Ctx.CanAttack || Time < n.AdvanceReadyAt || Time - n.TrackingSince < .23 ||
            distance > w.Range + 1.38f || distance < .6f || !CanHit(n, t)) return false;
        float dx = t.X - n.X, dz = t.Z - n.Z;
        float retreat = (n.LeadX * dx + n.LeadZ * dz) / distance;
        if (distance <= w.Range + t.Radius && retreat < 1f) return false;
        float lead = retreat > 1f ? .43f : .24f;
        dx += n.LeadX * lead; dz += n.LeadZ * lead;
        float reach = MathF.Sqrt(dx * dx + dz * dz);
        float step = Math.Min(MeleeSim.AdvanceLimit, reach - w.Range * .76f);
        if (step < .28f || reach - step > w.Range + t.Radius + .42f) return false;
        float x = n.X, z = n.Z;
        if (Collision.Move(Map, ref x, ref z, dx * step / reach, dz * step / reach, n.Radius, n.Faction)
            || SpaceAt(x,z) != n.Space) return false;
        n.AdvanceReadyAt = Time + MeleeSim.AdvanceCooldown;
        PrepareMelee(n, MathF.Atan2(dz, dx), x, z, MeleeSim.AdvanceWindup);
        return true;
    }

    void ResolveMelee(NpcEntity n, EntityActionMsg a, float dt)
    {
        float progress = (float)(Time - a.Started) / a.Param;
        if (a.FromX != a.ToX || a.FromZ != a.ToZ)
        {
            // Brief anticipation, then a planted foot before the weapon makes contact.
            float p = Math.Clamp((progress - .14f) / .76f, 0, 1);
            p = p * p * (3 - 2 * p);
            float x = a.FromX + (a.ToX - a.FromX) * p, z = a.FromZ + (a.ToZ - a.FromZ) * p;
            float dx = x - n.X, dz = z - n.Z;
            float portion = Math.Min(1, 8f * dt / Math.Max(.001f, Dist(n.X,n.Z,x,z)));
            if (Collision.Move(Map, ref n.Sim.X, ref n.Sim.Z, dx * portion, dz * portion, n.Radius, n.Faction))
            {
                n.Windup = null;
                Action(n, Interrupt, 0, 0);
                return;
            }
            if (p > 0 && p < 1) n.Sim.Flags |= PlayerSimState.FlagMoving;
        }
        if (progress < 1) return;
        n.Windup = null;
        if (Dist(n.X,n.Z,a.ToX,a.ToZ) > .32f || !LineOfSight(n.X,n.Z,a.ToX,a.ToZ))
        {
            Action(n, Interrupt, 0, 0);
            return;
        }
        float cooldown = Balance.AttackCooldown(n.Ctx.Weapon, n.Ctx.Haste);
        StartSwing(n, MathUtil.DequantizeAngle(a.Angle), cooldown, a.ToX, a.ToZ);
        // Skitter takes its recovery step on the move, after the entire hit arc.
        // The next windup still waits for the normal attack cooldown.
        n.RecoveryUntil = Time + n.Swing.Duration + (n.Def.MovementPattern == CombatMovement.Skitter ? 0 : .18);
    }

    // Commit once. Neither the path nor the landing sites track a dodging target.
    bool TrySpecial(NpcEntity n, ServerEntity target, ItemDef weapon, float angle, float distance)
    {
        if (n.IsStatic || !n.Ctx.CanAttack || n.Sim.Stun > 0 || n.Swing != null || n.Sim.AttackCooldown > 0 ||
            n.Sim.CastProgress > 0 || Time < n.SpecialReadyAt || !CanHit(n, target)) return false;
        bool dog = n.TypeId == EntityTypes.StrayDog;
        byte kind;
        float delay;
        if (n.Def.Special != EnemySpecial.Automatic)
        {
            switch (n.Def.Special)
            {
                case EnemySpecial.ToxicSpit when distance >= 1.65f && distance <= Balance.SpitRange:
                    kind = Spit; delay = Balance.SpitWindup + Balance.SpitFlight; break;
                case EnemySpecial.Lunge when distance >= 1.55f && distance <= 4.9f: kind = Lunge; delay = .65f; break;
                case EnemySpecial.Shove when distance < 1.55f: kind = Shove; delay = .74f; break;
                case EnemySpecial.Pulse when distance <= 3.7f: kind = Pulse; delay = 1.04f; break;
                case EnemySpecial.Throw when distance <= 8.5f: kind = Throw; delay = 1.05f; break;
                case EnemySpecial.Volley when distance <= 8.5f: kind = Volley; delay = 1.26f; break;
                default: return false;
            }
        }
        else if (weapon.Weapon == WeaponType.Melee)
        {
            if (distance >= 1.55f && distance <= (dog ? 3.35f : 4.9f))
            {
                kind = Lunge;
                delay = dog ? .82f : .65f;
            }
            else if (!dog && distance < 1.5f) { kind = Shove; delay = .72f; }
            else return false;
        }
        else if (distance < 1.55f) { kind = Shove; delay = .74f; }
        else if (weapon.Weapon == WeaponType.Orb || (n.Def.ResidentVariant == EntityTypes.Neighbour && n.SpecialCount % 2 == 1))
        {
            if (distance > 3.7f) return false;
            kind = Pulse;
            delay = 1.04f;
        }
        else
        {
            if (distance > Math.Min(8.5f, weapon.Range)) return false;
            kind = n.Def.ResidentVariant == EntityTypes.Watcher || n.Kind == EntityKind.Boss || n.SpecialCount % 3 == 2
                ? Volley : Throw;
            delay = kind == Volley ? 1.26f : 1.05f;
        }
        // Interrupt predictable circles and straight retreats. Wait for a short movement
        // sample and lead the landing once. Turning after the tell always beats the read.
        float tx = target.X, tz = target.Z;
        if (!dog && kind is (Spit or Throw or Volley or Lunge))
        {
            if (Time - n.TrackingSince < .20) return false;
            if (kind == Lunge && n.Def.MovementPattern == CombatMovement.Flank && Time - n.ChaseStarted < .8)
                return false;
            float travel = kind == Lunge ? delay * .69f : delay;
            float maxRange = kind == Spit ? Balance.SpitRange : kind == Lunge ? 4.9f :
                n.Def.Special == EnemySpecial.Automatic ? Math.Min(weapon.Range,8.5f) : 8.5f;
            // Only lead along ground the target can actually walk. At a wall or
            // at the edge of casting range, cover the last reachable point.
            float vx = n.LeadX * travel, vz = n.LeadZ * travel;
            int samples = (int)MathF.Ceiling(MathF.Sqrt(vx*vx+vz*vz) / .32f);
            for (int i=1; i<=samples; ++i)
            {
                float x = target.X + vx*i/samples, z = target.Z + vz*i/samples;
                float length = Dist(n.X,n.Z,x,z);
                if (length > maxRange || length < (kind == Spit ? 1.65f : 1f) ||
                    Collision.Overlaps(Map,x,z,target.Radius,target.Faction) || SpaceAt(x,z)!=n.Space) break;
                if (!LineOfSight(n.X,n.Z,x,z)) continue;
                tx=x; tz=z; distance=length;
            }
            angle = MathF.Atan2(tz-n.Z,tx-n.X);
        }
        EntityActionMsg a = new()
        {
            Id = n.Id, Action = kind, Angle = MathUtil.QuantizeAngle(angle), Param = delay, Started = Time,
            FromX = n.X, FromZ = n.Z, ToX = tx, ToZ = tz
        };
        if (kind==Spit && n.Body!=null)
        {
            a.TripleSpit=true;
            for (int i=1;i<3;i++)
            {
                a.Centre(i,out float x,out float z);
                if (!LineOfSight(n.X,n.Z,x,z)) return false;
            }
        }
        if (kind is Shove or Pulse) { a.ToX = n.X; a.ToZ = n.Z; }
        if (kind == Lunge)
        {
            // Require a clear full-body route rather than sliding round a corner during the pounce.
            float x = n.X, z = n.Z;
            float dx = MathF.Cos(angle), dz = MathF.Sin(angle);
            if (Collision.Move(Map, ref x, ref z, dx * distance, dz * distance, n.Radius, n.Faction)) return false;
            for (int i = 0; i < 4; i++)
            {
                float nx = x, nz = z;
                if (Collision.Move(Map, ref nx, ref nz, dx * .15f, dz * .15f, n.Radius, n.Faction)) break;
                x = nx; z = nz;
            }
            a.ToX = x; a.ToZ = z;
            n.DashHits.Clear();
        }
        if (kind == Volley)
        {
            for (int i = 1; i < 3; i++)
            {
                a.Centre(i, out float x, out float z);
                if (!LineOfSight(n.X, n.Z, x, z)) { a.Action = Throw; break; }
            }
        }
        n.Sim.Facing = angle;
        // A volley reduced to one mark by cover still uses its original damage range.
        n.WindupAttack = kind;
        n.Windup = a;
        n.SpecialCount++;
        n.SpecialReadyAt = Time + (a.TripleSpit
            ? Balance.LarvaVolleyMin + _rng.NextDouble() * (Balance.LarvaVolleyMax - Balance.LarvaVolleyMin)
            : (dog ? 6.5 : 5.4) + _rng.NextDouble() * 1.8);
        SendNear(a, n.Space, n.X, n.Z, ViewRadius + 4);
        return true;
    }

    // A configured roll replaces the entire weapon formula, before world and defence modifiers.
    int RollSpecial(NpcEntity n, byte action)
    {
        var d = n.Def;
        var (low, high) = action switch
        {
            Lunge => (d.LungeDamage, d.LungeDamageTo),
            Shove => (d.ShoveDamage, d.ShoveDamageTo),
            Throw => (d.ThrowDamage, d.ThrowDamageTo),
            Volley => (d.VolleyDamage, d.VolleyDamageTo),
            Pulse => (d.PulseDamage, d.PulseDamageTo),
            Spit => (d.ToxicSpitDamage, d.ToxicSpitDamageTo),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        if (low > 0) return high > low ? _rng.Next(low, high + 1) : low;
        int roll = Roll(n.Ctx.Weapon);
        return action switch
        {
            Lunge => (int)MathF.Round(roll * Balance.DashDamageMultiplier),
            Shove => Math.Max(1, roll / 2),
            Spit => Balance.SpitDamage(roll),
            _ => roll
        };
    }

    void ResolveSpecial(NpcEntity n, float dt)
    {
        EntityActionMsg a = n.Windup;
        if ((n.Sim.Flags & PlayerSimState.FlagStunned) != 0 || n.Sim.Stun > 0)
        {
            n.Windup = null;
            Action(n, Interrupt, 0, 0);
            return;
        }
        if (a.Action == MeleeWindup) { ResolveMelee(n, a, dt); return; }
        if (Time < a.Started + a.Param) return;
        if (a.Action == Lunge)
        {
            float dx = a.ToX - n.X, dz = a.ToZ - n.Z;
            float d = MathF.Sqrt(dx * dx + dz * dz);
            float portion = Math.Min(1f, dt * 14f / Math.Max(.001f, d));
            float x = n.X, z = n.Z;
            bool blocked = Collision.Move(Map, ref n.Sim.X, ref n.Sim.Z, dx * portion, dz * portion, n.Radius, n.Faction);
            n.Sim.Flags |= PlayerSimState.FlagMoving;
            DashHitTest(n, n.Ctx.Weapon, x, z, lunge: true);
            if (!blocked && portion < 1 && Time < a.Started + a.Param + .5) return;
        }
        else
        {
            // Snapshot eligible victims before Damage can reuse the spatial query buffer.
            List<ServerEntity> hits = new();
            QueryNear(a.ToX, a.ToZ, a.Radius + 3, _query);
            foreach (ServerEntity t in _query)
            {
                if (!CanHit(n, t) || t.Invulnerable) continue;
                for (int i = 0; i < a.Marks; i++)
                {
                    a.Centre(i, out float x, out float z);
                    float d = Dist(x, z, t.X, t.Z);
                    if (d > a.Radius || (a.Action == Pulse && d < EntityActionMsg.SafeRadius)) continue;
                    if (!LineOfSight(x, z, t.X, t.Z)) continue;
                    hits.Add(t);
                    break;
                }
            }
            foreach (ServerEntity t in hits)
            {
                int power = RollSpecial(n, n.WindupAttack);
                bool shove = a.Action == Shove;
                Damage(t, n, power, shove ? DamageFlags.Stun : (byte)0, WeaponType.None);
                if (!t.Alive || t.Removed) continue;
                if (shove)
                {
                    Push(t, t.X - a.FromX, t.Z - a.FromZ, 10f);
                    Stun(t);
                }
                else if (a.Action == Spit) t.SlowTimer = Math.Max(t.SlowTimer, Balance.OrbSlowDuration);
                else if (a.Action == Pulse) t.SlowTimer = Math.Max(t.SlowTimer, .85f);
            }
        }
        n.LastAttackAt = Time;
        n.Windup = null;
        n.RecoveryUntil = Time + (a.Action == Lunge ? .55 : .38);
    }
}
