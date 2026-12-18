using HotW.Server.Core;
using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>Chain abilities (Space), stuns and healing.</summary>
public sealed partial class Instance
{
    /// <summary>Uses the ability of the equipped chain, aimed at a point in the world.</summary>
    public void UseAbility(PlayerEntity p, float x, float z)
    {
        if (!p.Alive || p.Removed || !float.IsFinite(x) || !float.IsFinite(z)) return;
        if (p.Sim.Stun > 0f) return;
        ItemDef chain = p.Equipped(InventoryLayout.Chain);
        if (chain == null || chain.Ability == ChainAbility.None)
        {
            p.Session.Notice(chain == null
                ? "Wear a chain to use an ability."
                : $"The {chain.Name} has no ability. Chains of tier {Balance.AbilityMinTier} and above do.", NoticeKind.Warning);
            return;
        }
        if (Time < p.AbilityReadyAt) return;

        float dx = x - p.X, dz = z - p.Z;
        float d = MathF.Sqrt(dx * dx + dz * dz);
        if (d > Balance.AbilityRange)
        {
            x = p.X + dx / d * Balance.AbilityRange;
            z = p.Z + dz / d * Balance.AbilityRange;
            d = Balance.AbilityRange;
        }
        int tier = chain.Tier;
        switch (chain.Ability)
        {
            case ChainAbility.HealBurst:
            {
                int amount = Balance.HealAmount(tier);
                QueryNear(p.X, p.Z, Balance.HealRadius + 1f, _query);
                List<ServerEntity> healed = new(_query);
                foreach (ServerEntity t in healed)
                {
                    if (!t.Alive || t.Removed || t.Space != p.Space || t.Kind == EntityKind.LootBag) continue;
                    if (Dist(p, t) > Balance.HealRadius + t.Radius || !IsFriendlyTo(t, p.Faction)) continue;
                    Heal(t, p, amount);
                }
                break;
            }
            case ChainAbility.Blast:
            {
                if (!LineOfSight(p.X, p.Z, x, z))
                {
                    p.Session.Notice("You can't see that spot.", NoticeKind.Warning);
                    return;
                }
                int damage = Balance.BlastDamage(tier);
                QueryNear(x, z, Balance.BlastRadius + 1.5f, _query);
                List<ServerEntity> hits = new();
                foreach (ServerEntity t in _query)
                    if (CanHit(p, t) && Dist(x, z, t.X, t.Z) <= Balance.BlastRadius + t.Radius) hits.Add(t);
                foreach (ServerEntity t in hits)
                {
                    if (!p.Alive || p.Removed) break;
                    Damage(t, p, damage, 0, WeaponType.None);
                }
                break;
            }
            case ChainAbility.Haste:
            {
                QueryNear(p.X, p.Z, Balance.HasteRadius + 1f, _query);
                foreach (ServerEntity t in _query)
                {
                    if (t is not PlayerEntity o || !o.Alive || o.Space != p.Space || Dist(p, o) > Balance.HasteRadius) continue;
                    if (!IsFriendlyTo(o, p.Faction)) continue;
                    o.HasteUntil = Time + Balance.HasteSeconds;
                    o.StatsDirty = true;
                    if (o != p) o.Session.Notice($"{p.Name} hastens you.");
                }
                break;
            }
            default:
                return;
        }
        p.AbilityReadyAt = Time + Balance.AbilityCooldown(chain.Ability);
        // Param: ability id * 100 + distance to the target point (the client draws the effect there).
        EntityActionMsg m = new()
        {
            Id = p.Id,
            Action = EntityActionType.Ability,
            Angle = MathUtil.QuantizeAngle(MathF.Atan2(z - p.Z, x - p.X)),
            Param = chain.Ability * 100 + MathF.Min(d, 99f)
        };
        SendNear(m, p.Space, p.X, p.Z, ViewRadius + 4);
    }

    /// <summary>Same faction, or a playable faction that regards this one at least tolerably.</summary>
    bool IsFriendlyTo(ServerEntity t, int faction)
    {
        if (t.Faction == faction) return true;
        if (!Factions.IsPlayable(t.Faction) || !Factions.IsPlayable(faction)) return false;
        return Rep.Level(t.Faction, faction) >= RepLevel.Tolerated;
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
        SendNear(new EntityActionMsg { Id = t.Id, Action = EntityActionType.Stunned, Param = duration }, t.Space, t.X, t.Z, ViewRadius + 4);
    }

    /// <summary>The biome whose loot an NPC carries: its faction's, or for pests and the Hollow, where it lives.</summary>
    int LootBiome(NpcEntity n)
    {
        if (Factions.IsPlayable(n.Faction)) return n.Faction;
        if (n.Def.Biome != 0) return n.Def.Biome;
        float x = n.HomeX, z = n.HomeZ;
        if (n.Space >= 0)
        {
            BuildingInfo b = Layout.BuildingById(n.Space);
            if (b == null) return 0;
            x = b.OutX;
            z = b.OutZ;
        }
        int tx = (int)x, tz = (int)z;
        if (tx < 0 || tz < 0 || tx >= Layout.MainWidth || tz >= Map.Height) return 0;
        return Layout.BiomeAt(tx, tz);
    }

    /// <summary>A loot bag's contents changed: refresh it for anyone looking into it.</summary>
    void BagChanged(LootBagEntity bag)
    {
        foreach (PlayerEntity p in Players)
            if (p.Dialog != null && p.Dialog.EntityId == bag.Id) OpenBag(p, bag);
    }
}
