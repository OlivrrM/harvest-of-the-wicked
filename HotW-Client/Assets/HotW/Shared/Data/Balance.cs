using System;

namespace HotW.Shared
{
    /// <summary>Gameplay numbers shared by client prediction and the authoritative server.</summary>
    public static class Balance
    {
        // Cost per rank, starting at rank zero. Repeat the final price for later ranks.
        static readonly int[] TreeCosts = { 10, 15, 20, 30, 45, 60, 80, 100 };
        public static int ForestrySteps { get { return TreeCosts.Length; } }
        public static int ForestryToNext(int rank)
        {
            return TreeCosts[Math.Max(0, Math.Min(rank, TreeCosts.Length - 1))];
        }

        public static void TrainForestry(ref int rank, ref int xp, int reward)
        {
            xp += reward;
            while (xp >= ForestryToNext(rank))
            {
                xp -= ForestryToNext(rank);
                rank++;
            }
        }

        public static int ForestryRequired(int tier) { return 0; /* Profession gates suspended. */ }

        // ---- Character
        public const int BaseHp = 50;
        public const int HpPerLifeblood = 1;
        public const long BaseXpToLevel = 100;
        public const int MaxLevel = 60;
        public const float PlayerSpeed = 4.6f;
        /// <summary>Wading through water (TileMap.Wading) halves everyone's speed, dashes included.</summary>
        public const float WadeSpeedMultiplier = 0.5f;
        public const float PlayerRadius = 0.3f;
        /// <summary>Quickness: +1% movement speed per point (capped).</summary>
        public const float SpeedPerQuickness = 0.01f;
        public const float MaxQuicknessBonus = 0.75f;
        /// <summary>Hardiness reduces damage and knockback by 1% per point.</summary>
        public const float ReductionPerHardiness = 0.01f;
        public const float MaxHardinessReduction = 0.8f;

        // ---- Combat
        public const float LevelPulseRadius = 3.5f;
        public const float LevelPulsePush = 12.5f;
        public const float HitPushSpeed = 5.1f;
        public const float FollowUpPush = 1.25f;
        public const float SlowReductionPerQuickness = .01f;
        public const float MaxSlowReduction = .8f;

        public static float SlowTaken(int quickness)
        {
            return 1f - Math.Min(MaxSlowReduction, Math.Max(0,quickness) * SlowReductionPerQuickness);
        }

        public static float ProjectileSpeedFactor(int quickness)
        {
            return 1f - (1f - OrbSlowMultiplier) * SlowTaken(quickness);
        }
        public const float HitSlowDuration = 0.68f;
        public const float HitSlowFraction = 0.56f;
        /// <summary>Every weapon's damage is multiplied by this: combat is meant to be tactical and unforgiving.</summary>
        public const float DamageScale = 1.75f;
        /// <summary>Holding right click with a firearm slows you down by 66.66%.</summary>
        public const float ScopeSpeedMultiplier = 1f / 3f;
        public const float DashSpeed = 16f;
        public const float DashDuration = 0.2f;
        public const float DashDamageMultiplier = 1.5f;
        /// <summary>Orb left click: a weak bolt (5% of a cast) for slowing enemies and finishing off the nearly dead.</summary>
        public const float OrbBoltDamageFraction = 0.05f;
        public const float OrbSlowMultiplier = 0.55f;
        // Neck first. Cut thresholds are independent of the health lost when
        // shedding a section. They do not add HP to the creature.
        public static readonly int[] LarvaCutPercent = { 55, 32, 19, 11, 6 };
        static readonly int[] LarvaSectionPercent = { 38, 21, 12, 7, 3 };
        public static int LarvaCutDamage(int hp, int index)
        {
            return Math.Max(1, (hp * LarvaCutPercent[index] + 50) / 100);
        }
        public static int LarvaSectionHp(int hp, int index)
        {
            return Math.Max(1, (hp * LarvaSectionPercent[index] + 50) / 100);
        }
        public const float LarvaCounterStep = 2.35f, LarvaCounterWindup = .54f;
        public const float LarvaVolleyMin = 3.6f, LarvaVolleyMax = 4.4f;
        public const float LarvaBracePerLink = .09f;

        public const float SpitRange = 7.5f, SpitWindup = .35f, SpitFlight = .65f, SpitRadius = .60f;
        public static int SpitDamage(int roll) { return Math.Max(1, (roll * 4 + 2) / 5); }
        public const float OrbSlowDuration = 1.6f;
        /// <summary>Releasing right click drains the cast bar this many times faster than it fills.</summary>
        public const float CastDrainMultiplier = 3f;
        /// <summary>Each ricochet removes 10% of a bullet's damage (and resets its range bonus).</summary>
        public const float RicochetDamageLoss = 0.1f;
        public const float MeleeArcDegrees = 120f;

        // ---- Weapon stats as resources (the bar under the health bar)
        /// <summary>Every resource bar holds this much on top of its stat, so a fresh character can use tier 1 weapons.</summary>
        public const int ResourceBase = 10;
        /// <summary>Invocation starts coming back this long after the last orb shot.</summary>
        public const float ManaRegenDelay = 1f;
        /// <summary>Fraction of the Invocation bar regained per second.</summary>
        public const float ManaRegenFraction = 0.25f;
        /// <summary>Fraction of the Finesse bar regained per second.</summary>
        public const float FinesseRegenFraction = 0.12f;
        /// <summary>Finesse comes back this much slower while swiping.</summary>
        public const float FinesseRegenWhileSwinging = 0.35f;
        /// <summary>Seconds after a dash starts during which Finesse comes back slowly.</summary>
        public const float FinesseDashRecovery = 3f;
        /// <summary>Finesse regenerates this much slower during the recovery after a dash.</summary>
        public const float FinesseRegenAfterDash = 0.2f;

        // ---- Precision: aiming narrows the arc shots fly within
        /// <summary>Seconds to lose all aim once right click is released.</summary>
        public const float FocusLossTime = 0.35f;
        /// <summary>Aiming while standing still narrows the arc this many times faster.</summary>
        public const float StillFocusMultiplier = 1.5f;
        /// <summary>Walking leaves this fraction of the focusing range available.</summary>
        public const float WalkingFocusLimit = 0.78f;

        // ---- Pistol whip and stuns
        public const float WhipCooldown = 0.75f;
        public const float WhipRange = 1.35f;
        public const float WhipSwingTime = 0.14f;
        public const float StunDuration = 1f;
        /// <summary>Repeated stuns on one target are halved each time; the halving resets after this long without a stun.</summary>
        public const float StunResetSeconds = 15f;

        // ---- Ability gear and passive chains
        public const int PassiveMinTier = 3;
        public const int ActiveAbilityTiers = 2;
        public const float AbilityRange = 10f;
        public const float ControlSeconds = 5f;
        public const float BlindFlight = .48f;
        public const float BlindSight = 3f;
        public const float FearSpeed = 1.6f;
        public static float VanishSeconds(int tier) { return tier >= 2 ? 5f : 4f; }
        public static float DetectionRadius(int tier) { return tier >= 2 ? 1.25f : 1.5f; }
        public static float FearRadius(int tier) { return tier >= 2 ? 5f : 4f; }
        public static float BlindRadius(int tier) { return tier >= 2 ? 2.8f : 2.2f; }
        public static int PassivePercent(int tier) { return 5 * tier; }
        public static int ReapHeal(int tier) { return 2 * tier; }

        // ---- NPCs
        /// <summary>An NPC that is away from home and has not been hurt for this long gives up and runs back.</summary>
        public const float NpcDisengageSeconds = 8f;
        /// <summary>Fraction of max health an NPC regains per second while running back home.</summary>
        public const float NpcReturnRegenFraction = 0.15f;

        // ---- Regeneration
        public const float CombatRegenDelay = 5f;
        public const float RegenPerSecond = 1f;
        public const double RegenPerRevitalization = 0.1;

        public static double HealthRegen(int revitalization)
        {
            return RegenPerSecond + Math.Max(0, revitalization) * RegenPerRevitalization;
        }

        // Linear duration reduction with a one-tick minimum.
        static float HastedTime(float seconds, int haste)
        {
            float fraction = Math.Max(0, 100 - Math.Max(0, haste)) / 100f;
            return Math.Max(Protocol.TickDt, seconds * fraction);
        }

        public static float ReloadDuration(ItemDef gun, int haste)
        {
            return HastedTime(gun.ReloadTime, haste);
        }

        public static float ReloadMoveScale(int precision)
        {
            return Math.Min(1f, .4f + .01f * Math.Max(0, precision));
        }

        public static float AttackCooldown(ItemDef weapon, int haste)
        {
            return weapon.Weapon == WeaponType.Melee || weapon.Weapon == WeaponType.Orb
                ? HastedTime(weapon.Cooldown, haste) : weapon.Cooldown;
        }

        public static float CastDuration(ItemDef orb, int haste)
        {
            return Math.Max(0.05f, HastedTime(orb.CastTime, haste));
        }

        public static int OrbBoltDamage(int damage)
        {
            return Math.Max(1, (int)Math.Round(damage * OrbBoltDamageFraction));
        }

        public const float InteractRange = 2.5f;

        /// <summary>XP needed to go from 'level' to level + 1: 100, then doubling every level.</summary>
        public static long XpToNext(int level)
        {
            if (level < 1) level = 1;
            int shift = Math.Min(level - 1, 40);
            return BaseXpToLevel << shift;
        }

        /// <summary>Invocation / Finesse / Precision needed to wield a weapon of the given tier: (tier - 1) * 10.</summary>
        public static int StatRequiredForTier(int tier)
        {
            return Math.Max(0, (tier - 1) * 10);
        }

        /// <summary>Damage that must be dealt with a weapon type to gain one point in its stat.</summary>
        public static int ProficiencyToNext(int stat)
        {
            return 20 + 10 * Math.Max(0, stat);
        }

        /// <summary>Melee dash cooldown: square root of (cooldown * 10).</summary>
        public static float DashCooldownFor(float cooldown)
        {
            return (float)Math.Sqrt(Math.Max(0f, cooldown) * 10f);
        }

        public static int MaxHpFor(int lifeblood)
        {
            return BaseHp + HpPerLifeblood * Math.Max(0, lifeblood);
        }

        public static float MoveSpeedFor(int quickness)
        {
            return PlayerSpeed * (1f + Math.Min(MaxQuicknessBonus, SpeedPerQuickness * Math.Max(0, quickness)));
        }

        public static float HardinessMultiplier(int hardiness)
        {
            return 1f - Math.Min(MaxHardinessReduction, ReductionPerHardiness * Math.Max(0, hardiness));
        }

        /// <summary>Incoming damage after Hardiness (never below 1).</summary>
        public static int ApplyHardiness(int damage, int hardiness)
        {
            if (damage <= 0 || hardiness <= 0) return damage;
            float keep = HardinessMultiplier(hardiness);
            return Math.Max(1, (int)Math.Round(damage * keep));
        }

        // ---- resources

        public static float ResourceMax(int stat)
        {
            return ResourceBase + Math.Max(0, stat);
        }

        /// <summary>Invocation spent by an orb bolt: tier 10 orbs cost ten times what tier 1 orbs do.</summary>
        public static float OrbBoltCost(int tier) { return Math.Max(1, tier); }

        public static float OrbCastCost(int tier) { return 5f * Math.Max(1, tier); }

        public static float DashCost(int tier) { return 3f + 2f * Math.Max(1, tier); }

        // ---- firearms

        /// <summary>Widest shot arc in degrees (full width), when not aiming at all.</summary>
        public static float GunMaxArc(AmmoType gunClass)
        {
            switch (gunClass)
            {
                case AmmoType.Light: return 34f;
                case AmmoType.Heavy: return 20f;
                default: return 26f;
            }
        }

        /// <summary>Narrowest arc in degrees after aiming fully. Precision above the gun's requirement narrows it further.</summary>
        public static float GunMinArc(AmmoType gunClass, int precisionSurplus)
        {
            float a;
            switch (gunClass)
            {
                case AmmoType.Light: a = 7f; break;
                case AmmoType.Heavy: a = 0.8f; break;
                default: a = 3.5f; break;
            }
            return a / (1f + 0.04f * Math.Max(0, precisionSurplus));
        }

        /// <summary>Base time for one unit of focus. Walking caps early. Standing still builds focus 50% faster.</summary>
        public static float GunFocusTime(AmmoType gunClass, int precisionSurplus)
        {
            float t;
            switch (gunClass)
            {
                case AmmoType.Light: t = 2.1f; break;
                case AmmoType.Heavy: t = 4.5f; break;
                default: t = 3f; break;
            }
            return t / (1f + 0.015f * Math.Max(0, precisionSurplus));
        }

        /// <summary>Aim lost (0..1) by firing a shot.</summary>
        public static float GunRecoil(AmmoType gunClass)
        {
            switch (gunClass)
            {
                case AmmoType.Light: return 0.12f;
                case AmmoType.Heavy: return 0.9f;
                default: return 0.32f;
            }
        }

        /// <summary>Current arc in degrees for an aim amount between 0 (none) and 1 (fully aimed).</summary>
        public static float GunArc(AmmoType gunClass, int precisionSurplus, float focus)
        {
            float max = GunMaxArc(gunClass), min = GunMinArc(gunClass, precisionSurplus);
            return max + (min - max) * MathUtil.Clamp01(focus);
        }

        public static int PrecisionSurplus(int precision, int tier)
        {
            return Math.Max(0, precision - StatRequiredForTier(tier));
        }

        /// <summary>
        /// Where in the arc a shot goes, from -0.5 to 0.5. Derived from the shooter and its shot number so
        /// the client's prediction and the server agree exactly; shots cluster towards the middle.
        /// </summary>
        public static float ShotSpread(int seed, ushort shotSeq)
        {
            float a = MathUtil.Hash01(0x5EEDu, seed, shotSeq), b = MathUtil.Hash01(0xA11Cu, seed, shotSeq);
            return (a + b) * 0.5f - 0.5f;
        }

        public static float RangeBonusPerTile(AmmoType gunClass)
        {
            switch (gunClass)
            {
                case AmmoType.Light: return 0.015f;
                case AmmoType.Heavy: return 0.05f;
                default: return 0.03f;
            }
        }

        public static float MaxRangeBonus(AmmoType gunClass)
        {
            switch (gunClass)
            {
                case AmmoType.Light: return 0.3f;
                case AmmoType.Heavy: return 1f;
                default: return 0.6f;
            }
        }

        /// <summary>
        /// Bullet damage: grows with the distance flown since the last bounce, and every ricochet costs 10%
        /// (the distance bonus starts again from zero after each bounce).
        /// </summary>
        public static int FirearmDamage(int baseDamage, int bounces, float sinceBounce, AmmoType gunClass)
        {
            float f = 1f - RicochetDamageLoss * Math.Max(0, bounces);
            if (f <= 0f) return 0;
            f *= 1f + Math.Min(MaxRangeBonus(gunClass), RangeBonusPerTile(gunClass) * Math.Max(0f, sinceBounce));
            return Math.Max(1, (int)Math.Round(baseDamage * f));
        }

        /// <summary>Orb projectiles never ricochet; kept for anything else that might.</summary>
        public static int RicochetDamage(int baseDamage, int bounces)
        {
            if (bounces <= 0) return baseDamage;
            float f = 1f - RicochetDamageLoss * bounces;
            if (f <= 0f) return 0;
            return Math.Max(1, (int)Math.Round(baseDamage * f));
        }

        public static int WhipDamage(ItemDef gun)
        {
            return gun == null ? 1 : Math.Max(1, (int)Math.Round(gun.DamageMin * 0.12f));
        }

        /// <summary>A stun lasts a second, halved for every stun the target already took recently.</summary>
        public static float StunFor(int previousStuns)
        {
            return StunDuration / (1 << Math.Min(Math.Max(0, previousStuns), 10));
        }

        // ---- gear abilities

        public static float AbilityCooldown(byte ability)
        {
            switch (ability)
            {
                case GearAbility.Vanish: return 24f;
                case GearAbility.Fear: return 30f;
                case GearAbility.Blind: return 22f;
                default: return 0f;
            }
        }

        // ---- looks

        static readonly float[] FactionHueOffset = { 0f, 0f, 9f, -9f, 15f, -15f, 0f, 0f };

        /// <summary>
        /// Hue rotation in degrees applied to the clothing of a character wearing armour of a tier. Each tier
        /// has its own small shift, and each faction wears the same tier with a slightly different hue.
        /// </summary>
        public static float ArmourHue(int faction, int tier)
        {
            if (tier <= 0) return 0f;
            float h = (tier % 2 == 1 ? 1f : -1f) * (6f + 3.5f * tier);
            if (faction >= 0 && faction < FactionHueOffset.Length) h += FactionHueOffset[faction];
            return Math.Max(-45f, Math.Min(45f, h));
        }

        /// <summary>Saturation and brightness of the colour armour dyes white clothing with (see ArmourDye).</summary>
        public const float ArmourDyeSaturation = 0.75f, ArmourDyeBrightness = 0.55f;

        /// <summary>
        /// The colour armour of a tier dyes a character's clothing when the player art has white clothing (art
        /// with an unarmoured sheet, such as The Wicked), as 0xRRGGBB. It is the faction's colour turned by the
        /// tier's hue shift (ArmourHue), at ArmourDyeSaturation and ArmourDyeBrightness. The clothing's shading
        /// comes from the art, which is multiplied by this colour. No armour (tier 0) gives white.
        /// </summary>
        public static uint ArmourDye(int faction, int tier)
        {
            if (tier <= 0) return 0xFFFFFF;
            float hue = MathUtil.HueOf(Factions.Get(faction).Color) + ArmourHue(faction, tier);
            return MathUtil.FromHsv(hue, ArmourDyeSaturation, ArmourDyeBrightness);
        }

        public static string StatName(WeaponType t)
        {
            switch (t)
            {
                case WeaponType.Melee: return "Finesse";
                case WeaponType.Firearm: return "Precision";
                case WeaponType.Orb: return "Invocation";
                default: return "-";
            }
        }
    }

    /// <summary>Character stat maths. Stats come from levels (+1 each per level), proficiency and equipment.</summary>
    public static class CharacterMath
    {
        public static int Lifeblood(int level, int bonus) { return Math.Max(0, level - 1) + bonus; }
        public static int WeaponStat(int level, int proficiencyPoints) { return Math.Max(0, level - 1) + proficiencyPoints; }

        /// <summary>Stats before equipment, indexed by StatId. profPoints is indexed by (int)WeaponType.</summary>
        public static void BaseStats(int level, int[] profPoints, int lifebloodBonus, int[] into)
        {
            int lv = Math.Max(0, level - 1);
            for (int i = 0; i < StatId.Count; i++) into[i] = lv;
            into[StatId.Lifeblood] += lifebloodBonus;
            if (profPoints != null)
            {
                for (int t = 1; t <= 3 && t < profPoints.Length; t++)
                {
                    int s = StatId.ForWeapon((WeaponType)t);
                    if (s >= 0) into[s] += profPoints[t];
                }
            }
        }

        public static bool CanWield(ItemDef weapon, int stat, int forestry)
        {
            return weapon != null && weapon.IsWeapon && stat >= Balance.StatRequiredForTier(weapon.Tier)
                && (!weapon.IsTool || forestry >= Balance.ForestryRequired(weapon.Tier));
        }
    }
}
