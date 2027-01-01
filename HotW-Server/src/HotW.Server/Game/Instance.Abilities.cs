using HotW.Server.Core;
using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>Active ability gear (Shift), stuns and healing.</summary>
public sealed partial class Instance
{
    // The landing point is fixed on release. Resolve targets only when the volley lands.
    readonly List<(PlayerEntity Caster, int Space, EntityActionMsg Flight)> _blindVolleys = new();

    public void UseAbility(PlayerEntity p, float x, float z)
    {
        if (!p.Alive || p.Removed || p.Sim.Stun > 0 || Time < p.AbilityReadyAt ||
            !float.IsFinite(x) || !float.IsFinite(z)) return;
        ItemDef gear = p.Equipped(InventoryLayout.Ability);
        if (gear == null || gear.Category != ItemCategory.Ability || gear.Ability == GearAbility.None)
        {
            p.Session.Notice(gear?.Category == ItemCategory.Ability ? "No active effect yet." : "Equip an ability item first.", NoticeKind.Warning);
            return;
        }
        switch (gear.Ability)
        {
            case GearAbility.Vanish:
                float seconds = Balance.VanishSeconds(gear.Tier);
                p.VanishUntil = Time + seconds;
                p.DetectionRadius = Balance.DetectionRadius(gear.Tier);
                SendNear(new EntityActionMsg { Id=p.Id, Action=EntityActionType.Vanished, Param=seconds },
                    p.Space, p.X, p.Z, ViewRadius + 4);
                foreach (NpcEntity n in _npcs)
                {
                    if (n.Space != p.Space || Detects(n, p)) continue;
                    n.Aggro.Remove(p.Id);
                    if (n.TargetId == p.Id) LoseTarget(n);
                }
                break;
            case GearAbility.Fear:
                float radius = Balance.FearRadius(gear.Tier);
                SendNear(new EntityActionMsg { Id=p.Id, Action=EntityActionType.FearWave, Param=radius },
                    p.Space, p.X, p.Z, ViewRadius + 4);
                AffectEnemies(p, p.X, p.Z, radius, true);
                break;
            case GearAbility.Blind:
                float dx=x-p.X, dz=z-p.Z;
                float distance=MathF.Sqrt(dx*dx+dz*dz);
                if (!float.IsFinite(distance)) return;
                if (distance > Balance.AbilityRange)
                {
                    x=p.X+dx/distance*Balance.AbilityRange;
                    z=p.Z+dz/distance*Balance.AbilityRange;
                }
                if (!LineOfSight(p.X,p.Z,x,z) || SpaceAt(x,z) != p.Space)
                {
                    p.Session.Notice("You can't see that spot.", NoticeKind.Warning);
                    return;
                }
                var flight = new EntityActionMsg { Id=p.Id, Action=EntityActionType.BlindVolley,
                    FromX=p.X, FromZ=p.Z, ToX=x, ToZ=z, Started=Time, Param=Balance.BlindRadius(gear.Tier) };
                _blindVolleys.Add((p,p.Space,flight));
                SendNear(flight,p.Space,p.X,p.Z,ViewRadius+Balance.AbilityRange);
                break;
            default: return;
        }
        p.LastAbility = gear.Ability;
        p.AbilityReadyAt = Time + Balance.AbilityCooldown(gear.Ability);
    }

    void TickBlindVolleys()
    {
        for (int i=_blindVolleys.Count-1; i>=0; i--)
        {
            var shot = _blindVolleys[i];
            EntityActionMsg m = shot.Flight;
            if (Time - m.Started < Balance.BlindFlight) continue;
            _blindVolleys.RemoveAt(i);
            if (!shot.Caster.Removed && shot.Caster.Space == shot.Space)
                AffectEnemies(shot.Caster, m.ToX, m.ToZ, m.Param, false);
        }
    }

    void AffectEnemies(PlayerEntity caster, float x, float z, float radius, bool fear)
    {
        QueryNear(x, z, radius, _query);
        foreach (ServerEntity e in _query)
        {
            if (e is not NpcEntity n || !n.Targetable || n.Invulnerable || n.Space != caster.Space ||
                !IsHostileTo(n, caster) || Dist(x,z,n.X,n.Z) > radius || !LineOfSight(x,z,n.X,n.Z)) continue;
            // Cancel the committed aim and its telegraph together. Already fired projectiles remain dangerous.
            if (n.Windup != null || n.Swing != null) Action(n, EntityActionType.Interrupt, 0, 0);
            n.Windup = null;
            n.Swing = null;
            n.Sim.CastProgress = 0;
            n.Sim.AttackCooldown = 0;
            n.WantsCast = n.Asleep = false;
            n.RecoveryUntil = n.RerollMoveAt = n.RerollAimAt = 0;
            n.ObservedTarget = 0;
            n.Path.Clear();
            n.NextThink = Time + Balance.ControlSeconds;
            if (fear) n.FearUntil = Time + Balance.ControlSeconds;
            else n.BlindUntil = Time + Balance.ControlSeconds;
            Action(n, fear ? EntityActionType.Feared : EntityActionType.Blinded, 0, Balance.ControlSeconds);
        }
    }

    // Visibility affects acquisition and pursuit only. A committed strike can still connect.
    bool Detects(NpcEntity n, ServerEntity t)
    {
        if (t is not PlayerEntity p || p.VanishUntil <= Time) return true;
        return Dist(n,p) <= p.DetectionRadius && LineOfSight(n.X,n.Z,p.X,p.Z);
    }

    void LoseTarget(NpcEntity n)
    {
        n.TargetId = n.ObservedTarget = 0;
        n.WantsCast = false;
        n.Path.Clear();
        n.NextThink = Time;
        if (n.State == AiState.Chase) n.State = AiState.Idle;
    }

    // Keep headings stable between decisions. Use normal player simulation for collisions,
    // magazine use, attack timing and telegraphs. Fear takes priority while both are active.
    void DisorientedInput(NpcEntity n, bool afraid)
    {
        if (Time >= n.RerollMoveAt)
        {
            n.RerollMoveAt = Time + .4 + _rng.NextDouble() * .48;
            n.PanicX = n.PanicZ = 0;
            if (!n.IsStatic)
            {
                float start = (float)_rng.NextDouble() * MathF.Tau;
                for (int k=0; k<8; k++)
                {
                    float heading = start + k * 2.4f;
                    float mx = MathF.Cos(heading), mz = MathF.Sin(heading);
                    float x=n.X+mx, z=n.Z+mz;
                    if (SpaceAt(x,z) != n.Space || !WalkLineClear(n,x,z)) continue;
                    n.PanicX=mx; n.PanicZ=mz;
                    break;
                }
            }
        }
        float aim = MathF.Atan2(n.PanicZ,n.PanicX);
        byte buttons=0;
        if (!afraid)
        {
            if (Time >= n.RerollAimAt)
            {
                n.RerollAimAt = Time + .3 + .35 * _rng.NextDouble();
                n.BlindAim = (float)_rng.NextDouble() * MathF.Tau;
            }
            aim = n.BlindAim;
            if (n.Ctx.Weapon != null && n.Sim.AttackCooldown <= 0 && n.Swing == null)
            {
                QueryNear(n.X,n.Z,Balance.BlindSight,_query);
                foreach (var t in _query)
                {
                    if (t.Space != n.Space || t.Invulnerable || !IsHostileTo(n,t) || !Detects(n,t) ||
                        Dist(n,t) > Balance.BlindSight || !LineOfSight(n.X,n.Z,t.X,t.Z)) continue;
                    buttons = PlayerInput.Primary;
                    break;
                }
            }
        }
        n.Input = new PlayerInput { MoveX=MathUtil.QuantizeAxis(n.PanicX), MoveZ=MathUtil.QuantizeAxis(n.PanicZ),
            Aim=MathUtil.QuantizeAngle(aim), Buttons=buttons };
    }

    void Heal(ServerEntity t, ServerEntity source, int amount)
    {
        int before = t.Hp;
        t.Hp = Math.Min(t.MaxHp, t.Hp + amount);
        int healed = t.Hp - before;
        if (healed <= 0) return;
        DamageMsg m = new() { TargetId = t.Id, Amount = healed, Flags = DamageFlags.Heal, SourceId = source != null ? source.Id : 0, TargetHp = t.Hp };
        SendNear(m, t.Space, t.X, t.Z, ViewRadius + 2);
    }

    /// <summary>Stuns for a second, halved for every stun the target took in the last StunResetSeconds.</summary>
    void Stun(ServerEntity t)
    {
        if (!t.Alive || t.Removed || t.Invulnerable) return;
        if (Time - t.LastStunAt > Balance.StunResetSeconds) t.StunCount = 0;
        float duration = Balance.StunFor(t.StunCount);
        t.StunCount++;
        t.LastStunAt = Time;
        if (duration < 0.05f) return;
        t.Sim.Stun = MathF.Max(t.Sim.Stun, duration);
        t.Swing = null;
        if (t is PlayerEntity player) CancelReload(player);
        else if (t.Sim.ReloadLeft > 0)
        {
            t.Sim.ReloadLeft = t.Sim.ReloadTotal = 0;
            Action(t, EntityActionType.Reload, t.Sim.Facing, 0);
        }
        SendNear(new EntityActionMsg { Id = t.Id, Action = EntityActionType.Stunned, Param = duration }, t.Space, t.X, t.Z, ViewRadius + 4);
    }

    /// <summary>A loot bag's contents changed: refresh it for anyone looking into it.</summary>
    void BagChanged(LootBagEntity bag)
    {
        foreach (PlayerEntity p in Players)
            if (p.Dialog != null && p.Dialog.EntityId == bag.Id) OpenBag(p, bag);
    }
}
