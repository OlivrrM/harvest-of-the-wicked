using HotW.Server.Core;
using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    // ------------------------------------------------------------------ sim events

    void HandleSimEvents(ServerEntity e, float oldX, float oldZ)
    {
        ItemDef w = e.Ctx.Weapon;
        foreach (SimEvent ev in e.Events)
        {
            if (w == null) break;
            switch (ev.Type)
            {
                case SimEventType.Backhand:
                case SimEventType.MeleeSwing:
                {
                    float cooldown = Balance.AttackCooldown(w, e.Ctx.Haste);
                    if (e is NpcEntity mob)
                        PrepareMelee(mob, ev.Angle, mob.X, mob.Z, MeleeSim.NpcWindup(cooldown));
                    else StartSwing(e, ev.Angle, cooldown, e.X, e.Z, ev.Type == SimEventType.Backhand);
                    break;
                }
                case SimEventType.PistolWhip:
                {
                    // Out of ammo (or on purpose): club them with the gun. Barely hurts, but stuns.
                    e.Swing = new MeleeSwing
                    {
                        Aim = ev.Angle,
                        Duration = Balance.WhipSwingTime,
                        Range = Balance.WhipRange,
                        Weapon = w,
                        Lethality = AttackBonus(e),
                        Whip = true
                    };
                    e.LastAttackAt = Time;
                    Action(e, EntityActionType.PistolWhip, ev.Angle, Balance.WhipSwingTime);
                    break;
                }
                case SimEventType.DashStart:
                    e.DashHits.Clear();
                    e.Swing = null;
                    e.LastAttackAt = Time;
                    Action(e, EntityActionType.DashStart, ev.Angle, Balance.DashDuration);
                    break;
                case SimEventType.DashEnd:
                    Action(e, EntityActionType.DashEnd, ev.Angle, 0f);
                    break;
                case SimEventType.Fire:
                    if (e is NpcEntity shooter) shooter.Magazine--;
                    if (e is PlayerEntity p && w.Ammo != AmmoType.None)
                    {
                        if (p.WeaponStack.Ammo == 0) break;
                        p.WeaponStack.Ammo--;
                        p.InventoryDirty = true;
                    }
                    SpawnProjectile(e, ev, w, w.ProjectileKind, w.ProjectileSpeed, w.ProjectileRadius, w.Range, w.Ricochet, Roll(w), false);
                    e.LastAttackAt = Time;
                    Action(e, EntityActionType.Fire, ev.Angle, 0f);
                    break;
                case SimEventType.OrbBolt:
                {
                    int dmg = Balance.OrbBoltDamage(Roll(w));
                    SpawnProjectile(e, ev, w, w.ProjectileKind, w.ProjectileSpeed, w.ProjectileRadius, w.Range, 0f, dmg, true);
                    e.LastAttackAt = Time;
                    Action(e, EntityActionType.OrbBolt, ev.Angle, 0f);
                    break;
                }
                case SimEventType.CastRelease:
                    SpawnProjectile(e, ev, w, w.BigProjectileKind, w.BigProjectileSpeed, w.BigProjectileRadius, w.Range, 0f, Roll(w), false);
                    e.LastAttackAt = Time;
                    Action(e, EntityActionType.CastRelease, ev.Angle, 0f);
                    break;
            }
        }
        if ((e.Sim.Flags & PlayerSimState.FlagDashing) != 0 && w != null) DashHitTest(e, w, oldX, oldZ);
    }

    void StartSwing(ServerEntity e, float aim, float cooldown, float x, float z, bool backhand = false)
    {
        ItemDef w = e.Ctx.Weapon;
        e.Swing = new MeleeSwing
        {
            Aim = aim, Duration = MeleeSim.SwingDuration(cooldown), Range = w.Range,
            Weapon = w, Lethality = AttackBonus(e), Style = w.Style, Backhand = backhand, OriginX = x, OriginZ = z
        };
        e.LastAttackAt = Time;
        Action(e, backhand ? EntityActionType.Backhand : EntityActionType.MeleeSwing, aim, cooldown);
    }

    // Snapshot the flat bonus when the attack starts. A gear swap cannot change a shot in flight.
    static int AttackBonus(ServerEntity e) => e is PlayerEntity p ? p.Stats[StatId.Lethality] : 0;

    int Roll(ItemDef w) => w.DamageMax > w.DamageMin ? _rng.Next(w.DamageMin, w.DamageMax + 1) : w.DamageMin;

    /// <summary>Tells everyone nearby (except a player who already predicted it locally) that e attacked.</summary>
    void Action(ServerEntity e, byte action, float angle, float param)
    {
        EntityActionMsg m = new() { Id = e.Id, Action = action, Angle = MathUtil.QuantizeAngle(angle), Param = param };
        SendNear(m, e.Space, e.X, e.Z, ViewRadius + 4, e.IsPlayer ? e : null);
    }

    // A hit replaces the previous impulse instead of stacking automatic fire into a launch.
    static void Push(ServerEntity target, float x, float z, float speed)
    {
        if (target is not (PlayerEntity or NpcEntity) || target is NpcEntity { IsStatic: true }) return;
        float length = MathF.Sqrt(x * x + z * z);
        target.Sim.HitSlow = Balance.HitSlowDuration;
        if (length < .001f)
        {
            target.Sim.PushX = target.Sim.PushZ = 0;
            return;
        }
        if (target is PlayerEntity player) speed *= Balance.HardinessMultiplier(player.Stats[StatId.Hardiness]);
        target.Sim.PushX = x * speed / length;
        target.Sim.PushZ = z * speed / length;
    }

    // ------------------------------------------------------------------ who may hurt whom

    /// <summary>Players may attack anyone outside their faction. NPCs only hurt what they are actually fighting.</summary>
    bool CanHit(ServerEntity attacker, ServerEntity target)
    {
        if (target == attacker || target.InFlight || !target.Targetable || target.Space != attacker.Space) return false;
        if (target is LostCube) return attacker is NpcEntity && !target.Invulnerable;
        if (HuntsGrub(attacker,target)) return true;
        if (!Factions.CanDamage(attacker.Faction, target.Faction)) return false;
        if (attacker is NpcEntity n) return IsHostileTo(n, target);
        return true;
    }

    public bool IsHostileTo(NpcEntity n, ServerEntity target)
    {
        if (target is LostCube) return target.Targetable;
        if (!target.Targetable) return false;
        if (HuntsGrub(n,target)) return true;
        if (target.Faction == n.Faction) return false;
        if (n.Aggro.ContainsKey(target.Id)) return true;
        // A stray retaliates only against its own attackers, including during the bite sweep.
        if (n.Def.RetaliateOnly || target.Def?.RetaliateOnly == true) return false;
        if (EntityTypes.IsResident(n.TypeId) && Factions.IsPlayable(target.Faction))
            return Rep.Level(n.Faction, target.Faction) == RepLevel.Hated;
        if (n.Faction == FactionId.Pests || n.Faction == FactionId.Hollow) return true;
        if (target.Faction == FactionId.Pests || target.Faction == FactionId.Hollow) return true;
        if (target is PlayerEntity p && p.IsCivilian)
            return Rep.Level(n.Faction, target.Faction) == RepLevel.Hated;
        return Factions.IsHostile(n.Faction, target.Faction, Rep);
    }

    // ------------------------------------------------------------------ melee

    void TickSwings(float dt)
    {
        _iter.Clear();
        foreach (ServerEntity e in Entities.Values)
            if (e.Swing != null) _iter.Add(e);
        foreach (ServerEntity e in _iter)
        {
            MeleeSwing sw = e.Swing;
            if (sw == null || e.Removed || !e.Alive) continue;
            float previous = sw.Elapsed / sw.Duration;
            sw.Elapsed += dt;
            float t = Math.Min(1f, sw.Elapsed / sw.Duration);
            if (sw.Trunk >= 0)
            {
                if (previous < .48f && t >= .48f && Map.Block[sw.Trunk] == BlockType.Tree)
                {
                    int x = sw.Trunk % Map.Width, z = sw.Trunk / Map.Width;
                    if (MeleeSim.TreeTarget(Map,e.X,e.Z,sw.Aim,sw.Range) == sw.Trunk)
                        DamageTile(x,z,e,Roll(sw.Weapon) + sw.Lethality,true);
                }
            }
            else if (MeleeSim.Active(sw.Style, previous, t))
            {
                bool playerSwipe = e.IsPlayer && !sw.Whip && !sw.Backhand;
                float a0 = MeleeSim.AttackAngle(sw.Style, sw.Aim, previous, playerSwipe);
                float a1 = MeleeSim.AttackAngle(sw.Style, sw.Aim, t, playerSwipe);
                SweepEntities(e, sw, a0, a1);
                if (e.TypeId != EntityTypes.StrayDog && !EntityTypes.IsResident(e.TypeId)) SweepTiles(e, sw, a0, a1);
            }
            if (t >= 1f && e.Swing == sw)
            {
                if (e is NpcEntity bird && bird.TypeId == EntityTypes.DitchHeron &&
                    sw.Weapon.Id == Items.HeronBill)
                {
                    if (sw.Hit.Count == 0)
                        bird.RecoveryUntil = Math.Max(bird.RecoveryUntil, Time + .92);
                    else if (!bird.DoublePeck)
                    {
                        // A single rapid follow-up. Still needs a valid target and a new painted line.
                        bird.Sim.AttackCooldown = 0;
                        bird.RecoveryUntil = Time + .025;
                        bird.FollowUntil = Time + .42;
                        bird.FollowAim = sw.Aim;
                    }
                }
                e.Swing = null;
            }
        }
    }

    void SweepEntities(ServerEntity e, MeleeSwing sw, float a0, float a1)
    {
        // NPCs commit to the painted area. Player swipes still follow their owner.
        float x = e.IsPlayer ? e.X : sw.OriginX, z = e.IsPlayer ? e.Z : sw.OriginZ;
        QueryNear(x, z, sw.Range + 1.5f + BodyReach, _query);
        List<(ServerEntity,byte)> hits = null;
        for (int i = 0; i < _query.Count; i++)
        {
            ServerEntity t = _query[i];
            if (sw.Hit.Contains(t.Id) || !CanHit(e, t)) continue;
            int best=-1;
            float nearest=float.MaxValue;
            for (int k=0;k<=LastPart(t);k++)
            {
                HitCircle(t,k,out float px,out float pz,out float r);
                if (!MeleeSim.Hits(sw.Style,x,z,sw.Range,a0,a1,px,pz,r)) continue;
                float d=Dist(x,z,px,pz);
                if (d>=nearest || !LineOfSight(x,z,px,pz)) continue;
                best=k; nearest=d;
            }
            if (best<0) continue;
            sw.Hit.Add(t.Id);
            (hits ??= new()).Add((t,(byte)best));
        }
        if (hits == null) return;
        foreach (var (t,part) in hits)
        {
            if (e.Removed || !e.Alive) return;
            if (sw.Whip)
            {
                Damage(t, e, Balance.WhipDamage(sw.Weapon) + sw.Lethality, DamageFlags.Stun, WeaponType.None, part:part);
                Stun(t);
            }
            else
            {
                Damage(t, e, HuntsGrub(e,t) ? t.Hp : Roll(sw.Weapon) + sw.Lethality, 0, WeaponType.Melee, part:part);
            }
        }
    }

    void SweepTiles(ServerEntity e, MeleeSwing sw, float a0, float a1)
    {
        if (sw.Whip) return;
        int r = (int)MathF.Ceiling(sw.Range) + 1;
        float originX = e.IsPlayer ? e.X : sw.OriginX, originZ = e.IsPlayer ? e.Z : sw.OriginZ;
        int cx = (int)MathF.Floor(originX), cz = (int)MathF.Floor(originZ);
        for (int z = cz - r; z <= cz + r; z++)
        {
            for (int x = cx - r; x <= cx + r; x++)
            {
                byte block = Map.BlockAt(x, z);
                if (block == BlockType.None || block == BlockType.Tree) continue;
                BlockDef def = TileDefs.Block(block);
                if (!def.Has(BlockFlags.Destructible)) continue;
                int idx = Map.Index(x, z);
                if (sw.HitTiles.Contains(idx)) continue;
                bool hit = block == BlockType.LumberWall
                    ? MeleeSim.HitsBoards(Map.HitShape(x,z,false), sw.Style, originX, originZ, sw.Range, a0, a1)
                    : MeleeSim.Hits(sw.Style, originX, originZ, sw.Range, a0, a1, x + .5f, z + .5f, .5f);
                if (!hit) continue;
                sw.HitTiles.Add(idx);
                if ((block == BlockType.BuildingWall || block == BlockType.BuildingDoor) &&
                    Layout.TileToBuilding.TryGetValue(idx, out BuildingInfo struck) && !sw.HitBuildings.Add(struck.Id))
                    continue;
                DamageTile(x, z, e, Roll(sw.Weapon) + sw.Lethality, sw.Weapon.IsTool);
            }
        }
    }

    void DashHitTest(ServerEntity e, ItemDef w, float x0, float z0, bool lunge = false)
    {
        float x1 = e.X, z1 = e.Z;
        float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
        float half = Dist(x0, z0, x1, z1) * 0.5f;
        QueryNear(mx, mz, half + 2f + BodyReach, _query);
        List<(ServerEntity,byte)> hits = null;
        for (int i = 0; i < _query.Count; i++)
        {
            ServerEntity t = _query[i];
            if (e.DashHits.Contains(t.Id) || !CanHit(e, t)) continue;
            float first=float.MaxValue;
            int best=-1;
            for(int k=0;k<=LastPart(t);k++)
            {
                HitCircle(t,k,out float px,out float pz,out float r);
                float rr=r+e.Radius;
                if(MathUtil.DistancePointSegmentSq(px,pz,x0,z0,x1,z1)>rr*rr) continue;
                float d=Dist(px,pz,x0,z0);
                if(d<first) { best=k; first=d; }
            }
            if(best<0) continue;
            e.DashHits.Add(t.Id);
            (hits ??= new()).Add((t,(byte)best));
        }
        if (hits == null) return;
        foreach (var (t,part) in hits)
        {
            if (e.Removed || !e.Alive) return;
            t.LastDashedBy = e.Id;
            t.LastDashedAt = Time;
            int dmg = lunge && e is NpcEntity npc ? RollSpecial(npc, EntityActionType.Lunge)
                : (int)MathF.Round(Roll(w) * Balance.DashDamageMultiplier) + AttackBonus(e);
            Damage(t, e, dmg, DamageFlags.Dash, WeaponType.Melee, part:part);
        }
    }

    // ------------------------------------------------------------------ projectiles

    void SpawnProjectile(ServerEntity owner, SimEvent ev, ItemDef w, byte kind, float speed, float radius, float range, float ricochet, int damage, bool slows)
    {
        ServerProjectile pr = new()
        {
            Id = _nextProjectileId++,
            OwnerId = owner.Id,
            OwnerFaction = owner.Faction,
            OwnerIsPlayer = owner.IsPlayer,
            Kind = kind,
            ShotSeq = ev.ShotSeq,
            State = ProjectileState.Create(ev.X, ev.Z, ev.Angle, speed, range, ricochet),
            Radius = radius,
            BaseDamage = damage,
            Lethality = AttackBonus(owner),
            Slows = slows,
            Weapon = w.Weapon,
            GunClass = w.GunClass,
            Space = owner.Space
        };
        _projectiles.Add(pr);
        ProjectileSpawnMsg m = new()
        {
            Id = pr.Id,
            OwnerId = owner.Id,
            ShotSeq = ev.ShotSeq,
            Kind = kind,
            Faction = (byte)owner.Faction,
            X = ev.X,
            Z = ev.Z,
            Angle = MathUtil.QuantizeAngle(ev.Angle),
            Speed = speed,
            Range = range,
            Ricochet = ricochet,
            Radius = radius
        };
        SendNear(m, owner.Space, ev.X, ev.Z, ViewRadius + range);
    }

    void TickProjectiles(float dt)
    {
        for (int i = _projectiles.Count - 1; i >= 0; i--)
        {
            ServerProjectile pr = _projectiles[i];
            pr.Segments.Clear();
            pr.Impacts.Clear();
            ProjectileSim.Step(Map, ref pr.State, dt, pr.Segments, pr.Impacts);
            bool ended = false;
            for (int k = 0; k < pr.Segments.Count && !ended; k++)
            {
                PathSegment seg = pr.Segments[k];
                ServerEntity hit = FirstHit(pr, seg, out float hx, out float hz, out float ht, out byte part);
                if (hit != null)
                {
                    Entities.TryGetValue(pr.OwnerId, out ServerEntity owner);
                    int dmg = ProjectileDamage(pr, seg, ht);
                    byte flags = seg.Bounces > 0 ? DamageFlags.Ricochet : (byte)0;
                    if (pr.Slows) hit.SlowTimer = Balance.OrbSlowDuration;
                    Damage(hit, owner, dmg, flags, pr.Weapon, pr.OwnerFaction, seg.X1 - seg.X0, seg.Z1 - seg.Z0, part);
                    EndProjectile(i, pr, hx, hz, ProjectileEndReason.HitEntity);
                    ended = true;
                    break;
                }
                if (k < pr.Impacts.Count)
                {
                    WallImpact im = pr.Impacts[k];
                    if (Entities.TryGetValue(pr.OwnerId, out ServerEntity owner) && !EntityTypes.IsResident(owner.TypeId))
                        DamageTile(im.TileX, im.TileZ, owner, ProjectileDamage(pr, seg, 1f), false);
                }
            }
            if (!ended && pr.State.Dead)
            {
                bool wall = pr.Impacts.Count > 0 && !pr.Impacts[^1].Bounced;
                EndProjectile(i, pr, pr.State.X, pr.State.Z, wall ? ProjectileEndReason.HitWall : ProjectileEndReason.Expired);
            }
        }
    }

    /// <summary>
    /// Bullets hit harder the further they fly, lose some damage on every ricochet and start the distance over;
    /// orb spells do the same damage wherever they land.
    /// </summary>
    static int ProjectileDamage(ServerProjectile pr, PathSegment seg, float t)
    {
        int damage = pr.Weapon == WeaponType.Firearm
            ? Balance.FirearmDamage(pr.BaseDamage, seg.Bounces, seg.DistAt(t), pr.GunClass)
            : pr.BaseDamage;
        return damage > 0 ? damage + pr.Lethality : 0;
    }

    ServerEntity FirstHit(ServerProjectile pr, PathSegment seg, out float hx, out float hz, out float ht, out byte part)
    {
        part=0;
        hx = seg.X1;
        hz = seg.Z1;
        ht = 1f;
        float mx = (seg.X0 + seg.X1) * 0.5f, mz = (seg.Z0 + seg.Z1) * 0.5f;
        float half = Dist(seg.X0, seg.Z0, seg.X1, seg.Z1) * 0.5f;
        QueryNear(mx, mz, half + 1.5f + BodyReach, _query);
        Entities.TryGetValue(pr.OwnerId, out ServerEntity owner);
        ServerEntity best = null;
        float bestT = float.MaxValue;
        for (int i = 0; i < _query.Count; i++)
        {
            ServerEntity t = _query[i];
            if (t.Id == pr.OwnerId || t.InFlight || !t.Targetable || t.Space != pr.Space) continue;
            if (t is LostCube ? owner is not NpcEntity : !Factions.CanDamage(pr.OwnerFaction, t.Faction)) continue;
            if (owner is NpcEntity n && !IsHostileTo(n, t)) continue;
            for(int k=0;k<=LastPart(t);k++)
            {
                HitCircle(t,k,out float px,out float pz,out float r);
                float tt=MathUtil.SegmentCircle(seg.X0,seg.Z0,seg.X1,seg.Z1,px,pz,r+pr.Radius);
                if(tt<0f || tt>=bestT) continue;
                bestT=tt;
                best=t;
                part=(byte)k;
            }
        }
        if (best != null)
        {
            hx = seg.X0 + (seg.X1 - seg.X0) * bestT;
            hz = seg.Z0 + (seg.Z1 - seg.Z0) * bestT;
            ht = bestT;
        }
        return best;
    }

    void EndProjectile(int index, ServerProjectile pr, float x, float z, byte reason)
    {
        _projectiles.RemoveAt(index);
        ProjectileEndMsg m = new() { Id = pr.Id, OwnerId = pr.OwnerId, ShotSeq = pr.ShotSeq, X = x, Z = z, Reason = reason };
        SendNear(m, pr.Space, x, z, ViewRadius + 30f);
    }

    // ------------------------------------------------------------------ damage and death

    /// <summary>Applies damage. attacker may be null (fire, admin). attackerFaction covers dead projectile owners.</summary>
    public void Damage(ServerEntity target, ServerEntity attacker, int amount, byte flags, WeaponType weapon, int attackerFaction = -1, float impactX = 0, float impactZ = 0, byte part = 0)
    {
        if (amount <= 0 || !target.Alive || target.Removed || target.Invulnerable) return;
        PlayerEntity wielder = weapon == WeaponType.None ? null : attacker as PlayerEntity;
        ItemDef chain = wielder?.Equipped(InventoryLayout.Chain);
        if (chain?.Passive == ChainPassive.Executioner && target.Hp * 2 <= target.MaxHp)
            amount += (int)MathF.Round(amount * Balance.PassivePercent(chain.Tier) / 100f);
        if (attacker != null && attacker.DamageMult != 1f)
            amount = Math.Max(1, (int)MathF.Round(amount * attacker.DamageMult));
        if (target is PlayerEntity armoured)
        {
            ItemDef guard = armoured.Equipped(InventoryLayout.Chain);
            if (guard?.Passive == ChainPassive.LastStand && target.Hp * 2 <= target.MaxHp)
                amount = Math.Max(1, amount - (int)MathF.Round(amount * Balance.PassivePercent(guard.Tier) / 100f));
            amount = Balance.ApplyHardiness(amount, armoured.Stats[StatId.Hardiness]);
        }
        // Civilians stay civilians until they hurt one of the factions' own people.
        if (attacker is PlayerEntity aggressor && attacker != target && Factions.IsPlayable(target.Faction) && target.Faction != aggressor.Faction)
            OnHostileAct(aggressor);
        if (part!=0 && target is NpcEntity larva && larva.Body!=null)
            amount=Sever(larva,part,amount);
        int dealt = Math.Min(amount, target.Hp);
        if (dealt > 0)
        {
            if (target is PlayerEntity hidden && hidden.VanishUntil > Time)
            {
                hidden.VanishUntil = 0;
                hidden.Session.Send(new EntityActionMsg { Id=hidden.Id, Action=EntityActionType.Vanished });
            }
            if (target is NpcEntity frightened && frightened.FearUntil > Time && (flags & DamageFlags.Periodic) == 0)
            {
                frightened.FearUntil = 0;
                frightened.NextThink = frightened.RerollMoveAt = Time;
                Action(frightened, EntityActionType.Feared, 0, 0);
            }
        }
        target.Hp -= amount;
        target.LastDamagedAt = Time;
        if (target.Alive && (attacker != null || impactX != 0 || impactZ != 0) && attacker != target)
        {
            if (impactX == 0 && impactZ == 0 && attacker != null)
            {
                impactX = target.X - attacker.X;
                impactZ = target.Z - attacker.Z;
            }
            // One follow-up bonus inside the stagger window. A fresh impulse
            // replaces the old one, so rapid hits cannot multiply it indefinitely.
            float push = Balance.HitPushSpeed * (target.Sim.HitSlow > 0 ? Balance.FollowUpPush : 1f);
            // The intact abdomen braces against ordinary hits. Each lost section
            // makes the survivor easier to stagger. Ability pushes stay full strength.
            float brace = 1f - LastPart(target) * Balance.LarvaBracePerLink;
            Push(target, impactX, impactZ, push * brace);
            target.Sim.HitSlow *= brace;
        }
        if (attacker is PlayerEntity && attacker != target) attacker.LastAttackAt = Time;
        if (target is PlayerEntity gamer && gamer.Dialog?.EntityId == Arcade.Target) CloseDialog(gamer);
        // A faction is "in combat" while players of other factions hurt its people (population then regrows slowly).
        if (attacker is PlayerEntity && target is NpcEntity && Factions.IsPlayable(target.Faction) && attacker.Faction != target.Faction)
            _factions[target.Faction].LastAttackedAt = Time;
        if (target is NpcEntity n && attacker != null && attacker != target)
        {
            n.Aggro[attacker.Id] = Time;
            if (attacker is PlayerEntity) n.Taggers.Add(attacker.Id);
            if (n.TargetId == 0 || !n.IsPest) n.NextThink = Math.Min(n.NextThink, Time);
            AlertAllies(n, attacker);
        }
        if (attacker is PlayerEntity ap && weapon != WeaponType.None && dealt > 0) GainProficiency(ap, weapon, dealt);
        bool killed = target.Hp <= 0;
        if (killed) target.Hp = 0;
        DamageMsg m = new()
        {
            TargetId = target.Id, Part = part,
            Amount = amount,
            Flags = (byte)(flags | (killed ? DamageFlags.Killed : 0)),
            SourceId = attacker != null ? attacker.Id : 0,
            TargetHp = target.Hp
        };
        SendNear(m, target.Space, target.X, target.Z, ViewRadius + 2);
        if (killed && chain?.Passive == ChainPassive.Reap && wielder != target && wielder.Alive && !wielder.Removed)
            Heal(wielder, wielder, Balance.ReapHeal(chain.Tier));
        if (killed) Kill(target, attacker, attackerFaction >= 0 ? attackerFaction : attacker != null ? attacker.Faction : FactionId.None, flags);
    }

    void AlertAllies(NpcEntity victim, ServerEntity attacker)
    {
        if (victim.IsPest || victim.Def.RetaliateOnly) return;
        QueryNear(victim.X, victim.Z, 10f, _query);
        for (int i = 0; i < _query.Count; i++)
        {
            if (_query[i] is NpcEntity ally && ally != victim && !ally.Def.RetaliateOnly && ally.Faction == victim.Faction && ally.Space == victim.Space && !ally.Aggro.ContainsKey(attacker.Id))
            {
                ally.Aggro[attacker.Id] = Time;
                ally.NextThink = Math.Min(ally.NextThink, Time + 0.1);
            }
        }
    }

    void Kill(ServerEntity victim, ServerEntity killer, int killerFaction, byte cause = 0)
    {
        victim.Alive = false;
        victim.Swing = null;
        // Killing something you dashed through resets your dash.
        if (victim.LastDashedBy != 0 && Time - victim.LastDashedAt < 5 &&
            Entities.TryGetValue(victim.LastDashedBy, out ServerEntity dasher) && dasher.Alive)
            dasher.Sim.DashCooldown = 0f;
        if (victim is LostCube cube) { FinishCube(cube); return; }
        if (killer is PlayerEntity kp) KillReputation(kp, victim);
        switch (victim)
        {
            case PlayerEntity p:
                PlayerDied(p, killer, cause);
                break;
            case NpcEntity n:
                NpcDied(n, killer, killerFaction);
                break;
            default:
                RemoveEntity(victim, DespawnReason.Died);
                break;
        }
    }

    void KillReputation(PlayerEntity killer, ServerEntity victim)
    {
        int a = killer.Faction, v = victim.Faction;
        bool boss = victim.Kind == EntityKind.Boss;
        if (Factions.IsPlayable(v) && v != a)
        {
            Rep.Add(v, a, -(boss ? _gp.RepLossPerBossKill : _gp.RepLossPerKill));
            _repDirty = true;
        }
        if (v == FactionId.Pests) return;
        // Killing someone a faction hates earns that faction's favour.
        for (int b = FactionId.FirstPlayable; b <= FactionId.LastPlayable; b++)
        {
            if (b == a || b == v) continue;
            bool hates = v == FactionId.Hollow || (Factions.IsPlayable(v) && ReputationTable.AttacksOnSight(Rep.Level(b, v)));
            if (!hates) continue;
            int gain = v == FactionId.Hollow ? (boss ? 60 : 4) : _gp.RepGainForKillingEnemiesOfEnemy;
            if (Rep.Level(b, a) == RepLevel.Hated) gain = Math.Max(1, gain / 4);
            Rep.Add(b, a, gain);
            _repDirty = true;
        }
    }

    void PlayerDied(PlayerEntity p, ServerEntity killer, byte cause)
    {
        string killerName = killer != null ? killer.Name : (cause & DamageFlags.Electric)!=0 ? "a live wire" : "the flames";
        if (killer is PlayerEntity kp)
        {
            kp.Character.Kills++;
            AddXp(kp, 25L * Math.Max(1, p.Level));
        }
        if (_gp.DeathDropsInventory)
        {
            List<ItemStack> drop = new(), starters = new();
            for (int i = 0; i < p.Inv.Length; i++)
            {
                if (i != InventoryLayout.Bag1 && !p.Inv[i].IsEmpty)
                    (p.Inv[i].Def?.StarterOnly == true ? starters : drop).Add(p.Inv[i]);
                p.Inv[i] = new ItemStack();
            }
            while (p.PendingDollars > 0)
            {
                ItemStack cash = ItemStack.Of(Items.Dollars, p.PendingDollars);
                drop.Add(cash);
                p.PendingDollars -= cash.Count;
            }
            if (drop.Count > 0) DropBag(p.X, p.Z, p.Space, drop, 0, null, true);
            if (starters.Count > 0) DropBag(p.X, p.Z, p.Space, starters, 0, fresh: true).ReservedFor = p.Session.Name;
        }
        p.Hp = 0;
        StoreCharacter(p);
        p.Character.HasPosition = false;
        string text = $"{p.Name} of {Factions.NameOf(p.Faction)} was slain by {killerName}.";
        BroadcastChat(ChatChannel.System, "", 0, text);
        Log.Info($"Instance {Id}: {text}");
        RemoveEntity(p, DespawnReason.Died);
        CloseDialog(p);
        Server.OnPlayerDied(p.Session, this, p, killerName);
    }

    // Bespoke encounters may add conditional rewards in a separate Instance partial file.
    partial void AddUniqueDrops(NpcEntity victim, ServerEntity killer, int killerFaction, List<ItemStack> items);

    void NpcDied(NpcEntity n, ServerEntity killer, int killerFaction)
    {
        long xp = n.Def.Xp;
        foreach (int id in n.Taggers)
            if (Entities.TryGetValue(id, out ServerEntity e) && e is PlayerEntity tp && tp.Alive) AddXp(tp, xp);
        if (killer is PlayerEntity kp)
        {
            kp.Character.Kills++;
            kp.StatsDirty = true;
            if (!n.Taggers.Contains(kp.Id)) AddXp(kp, xp);
        }
        // An unclaimed Maggot gets swallowed whole. Preserve rewards if a player also fought it.
        bool eaten = killer!=null && HuntsGrub(killer,n) && n.Taggers.Count==0;
        var items = eaten ? new List<ItemStack>() : Loot.Roll(_rng, LootTables.Get(n.Def.LootTable), n.Def.Drops);
        AddUniqueDrops(n, killer, killerFaction, items);
        // One roll per pest. Only an existing single-dollar drop can double.
        if (n.IsPest || n.TypeId == EntityTypes.StrayDog)
            for (int i=0;i<items.Count;i++)
                if (items[i].Id == Items.Dollars && items[i].Count == 1 && _rng.Next(12)==0)
                    items[i] = ItemStack.Of(Items.Dollars,2);
        if (items.Count > 0)
            DropBag(n.X, n.Z, n.Space, items, n.Kind == EntityKind.Boss ? n.Faction : 0, corpse: true, corpseName: n.Name);
        if (n.Spawn != null)
        {
            n.Spawn.EntityId = 0;
            n.Spawn.RespawnAt = Time + RespawnDelay(n.Spawn);
        }
        if (n.Kind == EntityKind.Boss)
        {
            string by = killer != null ? $"{killer.Name} of {Factions.NameOf(killer.Faction)}" : "unknown forces";
            string text = $"{n.Name} has been slain by {by}!";
            BroadcastNotice(text, NoticeKind.Broadcast);
            BroadcastChat(ChatChannel.System, "", 0, text);
            Log.Info($"Instance {Id}: {text}");
        }
        RemoveEntity(n, DespawnReason.Died);
        if (Factions.IsPlayable(n.Faction))
        {
            _eliminationCheck = true;
            _factionDirty = true;
        }
    }

    // ------------------------------------------------------------------ loot bags

    /// <summary>Items in one loot bag before a new drop starts its own bag.</summary>
    const int MaxBagItems = 24;

    /// <summary>
    /// Drops items on the ground. Items dropped on top of an existing bag (within a tile, same owner rules) go into
    /// that bag. fresh = always make a new bag (a dead player's belongings). corpse = an enemy's remains rather than a
    /// bag (remains only merge with remains, bags with bags); corpseName names them ("Thicket Rat remains").
    /// </summary>
    public LootBagEntity DropBag(float x, float z, int space, List<ItemStack> items, int forbiddenFaction, SpawnPoint cache = null,
        bool fresh = false, bool corpse = false, string corpseName = null, bool timber = false)
    {
        if (cache == null && !fresh)
        {
            LootBagEntity near = NearbyBag(x, z, space, forbiddenFaction, items.Count, corpse);
            if (near != null)
            {
                foreach (ItemStack s in items) if (!s.IsEmpty) MergeInto(near.Items, s);
                near.ExpireAt = Math.Max(near.ExpireAt, Time + _gp.LootBagLifetimeSeconds);
                BagChanged(near);
                return near;
            }
        }
        ushort type = timber ? EntityTypes.Timber : corpse ? EntityTypes.Corpse : EntityTypes.LootBag;
        LootBagEntity bag = new()
        {
            TypeId = type,
            Def = EntityTypes.Get(type),
            Kind = EntityKind.LootBag,
            Faction = FactionId.None,
            Name = timber ? "Felled wood" : corpse ? (string.IsNullOrEmpty(corpseName) ? "Remains" : corpseName + " remains") : "Loot Bag",
            MaxHp = 1,
            Hp = 1,
            Radius = corpse ? 0.35f : 0.3f,
            Space = space,
            ExpireAt = cache != null ? double.MaxValue : Time + _gp.LootBagLifetimeSeconds,
            ForbiddenFaction = forbiddenFaction,
            Spawn = cache,
            SpawnFlags = SpawnFlags.Interactable
        };
        bag.Sim.X = x;
        bag.Sim.Z = z;
        foreach (ItemStack s in items) if (!s.IsEmpty) MergeInto(bag.Items,s);
        AddEntity(bag);
        return bag;
    }

    LootBagEntity NearbyBag(float x, float z, int space, int forbiddenFaction, int adding, bool corpse)
    {
        LootBagEntity best = null;
        float bestD = 1.01f;
        foreach (LootBagEntity b in _bags)
        {
            if (b.ReservedFor != null || b.Removed || b.Spawn != null || b.Space != space || b.ForbiddenFaction != forbiddenFaction) continue;
            if (b.TypeId == EntityTypes.Timber || (b.TypeId == EntityTypes.Corpse) != corpse) continue;
            if (b.Items.Count + adding > MaxBagItems) continue;
            float d = Dist(b.X, b.Z, x, z);
            if (d >= bestD) continue;
            best = b;
            bestD = d;
        }
        return best;
    }

    /// <summary>Adds a stack to a bag's item list, topping up stacks of the same item first.</summary>
    static void MergeInto(List<ItemStack> list, ItemStack s)
    {
        ItemDef d = s.Def;
        if (d != null && d.Stackable)
        {
            for (int i = 0; i < list.Count && s.Count > 0; i++)
            {
                ItemStack t = list[i];
                if (t.Id != s.Id || t.Count >= d.MaxStack) continue;
                int n = Math.Min(d.MaxStack - t.Count, s.Count);
                t.Count += (ushort)n;
                s.Count -= (ushort)n;
                list[i] = t;
            }
        }
        while(s.Count>0)
        {
            ushort n=(ushort)Math.Min(s.Count,d?.MaxStack ?? 1);
            list.Add(new ItemStack(s.Id,n,s.Ammo));
            s.Count-=n;
        }
    }

    void TickBags()
    {
        for (int i = _bags.Count - 1; i >= 0; i--)
        {
            LootBagEntity b = _bags[i];
            if (b.Items.Count == 0 || Time >= b.ExpireAt)
            {
                if (b.Spawn != null)
                {
                    b.Spawn.EntityId = 0;
                    b.Spawn.RespawnAt = Time + RespawnDelay(b.Spawn);
                }
                RemoveEntity(b, DespawnReason.Removed);
            }
        }
    }

    // ------------------------------------------------------------------ tiles and buildings

    /// <summary>Damages a destructible tile. tool = the attack came from a tool (only tools fell trees).</summary>
    void DamageTile(int x, int z, ServerEntity attacker, int amount, bool tool)
    {
        if (amount <= 0 || attacker == null) return;
        byte block = Map.BlockAt(x, z);
        if (block == BlockType.None) return;
        int idx = Map.Index(x, z);
        if (block == BlockType.BuildingWall || block == BlockType.BuildingDoor)
        {
            if (Layout.TileToBuilding.TryGetValue(idx, out BuildingInfo b)) DamageBuilding(b, attacker, amount);
            return;
        }
        BlockDef def = TileDefs.Block(block);
        if (!def.Has(BlockFlags.Destructible) || def.MaxHp <= 0) return;
        byte data = Map.DataAt(x, z);
        if (def.Has(BlockFlags.Choppable))
        {
            if (!tool || !(attacker is PlayerEntity)) return;
        }
        else if (def.Has(BlockFlags.PlayerPlaced))
        {
            int owner = TileMap.OwnerFaction(data);
            if (attacker is PlayerEntity)
            {
                if (owner == attacker.Faction) return; // your own faction's buildings are safe from you
            }
            else if (!(attacker is NpcEntity npc && npc.IsPest && block == BlockType.Door))
            {
                return; // pests break doors to reach whoever hides inside; nothing else wrecks player builds
            }
        }
        else if (!(attacker is PlayerEntity))
        {
            return;
        }
        int hp = _tileHp.TryGetValue(idx, out int h) ? h : def.MaxHp;
        if (block == BlockType.Tree && attacker.Swing is { } stroke && stroke.Trunk == idx)
        {
            MeleeSim.Mark(x,z,hp,out float mx,out float mz);
            bool precise = hp != def.MaxHp && MeleeSim.OnMark(stroke.OriginX,stroke.OriginZ,stroke.Aim,stroke.PointerRange,mx,mz);
            if (precise) amount *= 2;
            int left = Math.Max(0,hp-amount);
            SendNear(new EntityActionMsg { Id=attacker.Id, Action=EntityActionType.Harvest, Started=Time,
                FromX=x, FromZ=z, Param=left, Angle=(ushort)(precise ? 1 : 0) },attacker.Space,x+.5f,z+.5f,ViewRadius);
        }
        hp -= amount;
        if (hp > 0)
        {
            _tileHp[idx] = hp;
            return;
        }
        _tileHp.Remove(idx);
        byte ground = Map.GroundAt(x, z);
        if (block == BlockType.Tree)
        {
            SetTile(x, z, ground, BlockType.Stump, (byte)TileMap.NaturalBiome(block, data)); // the stump keeps the tree's biome
            _regrow[idx] = Time + _gp.TreeRegrowSeconds;
            if (attacker is PlayerEntity p)
            {
                DropBag(x+.5f,z+.5f,p.Space,new List<ItemStack> { ItemStack.Of(Items.Log, _rng.Next(3, 6)) },
                    0, fresh:true, timber:true);
            }
        }
        else if (block == BlockType.CrackedWall)
        {
            SetTile(x, z, ground, BlockType.Rubble, 0);
        }
        else
        {
            SetTile(x, z, ground, BlockType.None, 0);
        }
    }

    void DamageBuilding(BuildingInfo b, ServerEntity attacker, int amount)
    {
        if (b.Destroyed || b.MaxHp <= 0) return;
        if (b.Faction != FactionId.None && attacker.Faction == b.Faction) return;
        if (attacker is NpcEntity) return; // only players siege buildings
        bool wasOnFire = b.OnFire;
        b.Hp = Math.Max(0, b.Hp - amount);
        _buildingLastHit[b.Id] = Time;
        _buildingDirty.Add(b.Id);
        if (attacker is PlayerEntity ap && Factions.IsPlayable(b.Faction)) DefendBuilding(b, ap);
        if (!wasOnFire && b.OnFire)
        {
            // Faction names already start with "The": "The Wicked House is burning!"
            string text = b.Faction == FactionId.None ? $"The {b.Name} is burning!" : $"{Factions.NameOf(b.Faction)} {b.Name} is burning!";
            BroadcastNotice(text, NoticeKind.Warning);
        }
        if (b.Hp == 0) DestroyBuilding(b, attacker);
    }

    /// <summary>
    /// Sieging a faction's building is an act of war: the attacker stops being a civilian, the faction's guards
    /// nearby turn on them, and the faction's players hear about it (once a minute per building).
    /// </summary>
    void DefendBuilding(BuildingInfo b, PlayerEntity attacker)
    {
        OnHostileAct(attacker);
        _factions[b.Faction].LastAttackedAt = Time;
        for (int pass = 0; pass < 2; pass++)
        {
            if (pass == 0) QueryNear(attacker.X, attacker.Z, 20f, _query);
            else QueryNear(b.DoorX + 0.5f, b.DoorZ + 0.5f, 16f, _query);
            foreach (ServerEntity e in _query)
            {
                if (e is not NpcEntity guard || guard.Faction != b.Faction || guard.Space != attacker.Space || !guard.Alive) continue;
                if (guard.Def.Role != NpcRole.None) continue; // vendors and quest givers keep out of it
                guard.Aggro[attacker.Id] = Time;
                guard.NextThink = Math.Min(guard.NextThink, Time + 0.1);
            }
        }
        if (_buildingWarnedAt.TryGetValue(b.Id, out double warned) && Time - warned < 60) return;
        _buildingWarnedAt[b.Id] = Time;
        foreach (PlayerEntity p in Players)
            if (p.Faction == b.Faction && p != attacker)
                p.Session.Notice($"Our {b.Name} is under attack by {attacker.Name} of {Factions.NameOf(attacker.Faction)}!", NoticeKind.Warning);
    }

    void DestroyBuilding(BuildingInfo b, ServerEntity attacker)
    {
        b.Destroyed = true;
        b.Hp = 0;
        _buildingDestroyedAt[b.Id] = Time;
        _buildingDirty.Add(b.Id);
        for (int z = b.Z; z < b.Z + b.H; z++)
            for (int x = b.X; x < b.X + b.W; x++)
                if (b.FootprintContains(x, z)) SetTile(x, z, Map.GroundAt(x, z), BlockType.Rubble, b.Faction);
        // Everyone inside is thrown out; NPCs perish in the collapse.
        List<ServerEntity> inside = Entities.Values.Where(e => e.Space == b.Id).ToList();
        foreach (ServerEntity e in inside)
        {
            if (e is PlayerEntity p)
            {
                Teleport(p, b.OutX + 0.5f, b.OutZ + 0.5f);
                p.Session.Notice("The building collapsed around you!", NoticeKind.Warning);
            }
            else if (e is NpcEntity n)
            {
                n.Alive = false;
                if (n.Spawn != null)
                {
                    n.Spawn.EntityId = 0;
                    n.Spawn.RespawnAt = Time + RespawnDelay(n.Spawn);
                }
                RemoveEntity(n, DespawnReason.Died);
            }
            else
            {
                RemoveEntity(e, DespawnReason.Removed);
            }
        }
        if (Factions.IsPlayable(b.Faction) && attacker != null && attacker.Faction != b.Faction && Factions.IsPlayable(attacker.Faction))
        {
            Rep.Add(b.Faction, attacker.Faction, -100);
            _repDirty = true;
        }
        if (Factions.IsPlayable(b.Faction))
        {
            _eliminationCheck = true;
            _factionDirty = true;
        }
        string by = attacker != null ? $" by {attacker.Name}" : "";
        string text = b.Faction == FactionId.None ? $"The {b.Name} was destroyed{by}." : $"{Factions.NameOf(b.Faction)} {b.Name} was destroyed{by}.";
        BroadcastNotice(text, NoticeKind.Broadcast);
        Log.Info($"Instance {Id}: {text}");
    }

    void RebuildBuilding(BuildingInfo b)
    {
        for (int z = b.Z; z < b.Z + b.H; z++)
            for (int x = b.X; x < b.X + b.W; x++)
                if (b.FootprintContains(x, z)) RestoreTile(Map.Index(x, z));
        b.Destroyed = false;
        b.Hp = b.MaxHp;
        _buildingDestroyedAt.Remove(b.Id);
        if (Factions.IsPlayable(b.Faction)) _factionDirty = true;
        _buildingDirty.Add(b.Id);
        foreach (SpawnPoint sp in Layout.Spawns)
            if (sp.BuildingId == b.Id && sp.EntityId == 0) sp.RespawnAt = Math.Min(sp.RespawnAt, Time + 5);
    }

    void TickBuildings()
    {
        foreach (BuildingInfo b in Layout.Buildings)
        {
            if (b.Destroyed)
            {
                double at = _buildingDestroyedAt.TryGetValue(b.Id, out double d) ? d : Time;
                if (Time - at < _gp.BuildingRebuildSeconds || IsEliminated(b.Faction)) continue;
                bool blocked = false;
                for (int z = b.Z; z < b.Z + b.H && !blocked; z++)
                    for (int x = b.X; x < b.X + b.W && !blocked; x++)
                        if (b.FootprintContains(x, z) && AnyEntityOnTile(x, z)) blocked = true;
                if (!blocked) RebuildBuilding(b);
                continue;
            }
            if (b.OnFire)
            {
                // Standing inside a burning building hurts.
                foreach (PlayerEntity p in Players.Where(p => p.Space == b.Id && p.Alive).ToList())
                    Damage(p, null, Math.Max(2, (int)(p.MaxHp * 0.04f)), DamageFlags.Environment | DamageFlags.Periodic, WeaponType.None);
            }
            if (b.Hp < b.MaxHp)
            {
                double last = _buildingLastHit.TryGetValue(b.Id, out double l) ? l : -1e9;
                if (Time - last >= _gp.BuildingRepairDelaySeconds)
                {
                    b.Hp = Math.Min(b.MaxHp, b.Hp + Math.Max(1, b.MaxHp / 50));
                    _buildingDirty.Add(b.Id);
                }
            }
        }
    }
}
