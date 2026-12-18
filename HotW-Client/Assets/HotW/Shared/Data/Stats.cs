using System;
using System.Text;

namespace HotW.Shared
{
    /// <summary>
    /// The six character stats. Every level adds one point to each. Weapon stats also grow by dealing damage
    /// with their weapon type, Lifeblood by special rewards, and equipment adds bonuses on top.
    /// </summary>
    public static class StatId
    {
        public const int Lifeblood = 0;
        /// <summary>Orbs: tier requirement and mana (spent by bolts and casts).</summary>
        public const int Invocation = 1;
        /// <summary>Melee: tier requirement and the energy spent by dashing.</summary>
        public const int Finesse = 2;
        /// <summary>Firearms: tier requirement and how quickly and how far aiming narrows the shot arc.</summary>
        public const int Deadeye = 3;
        /// <summary>+0.5% movement speed per point.</summary>
        public const int Quickness = 4;
        /// <summary>-0.5% incoming damage per point.</summary>
        public const int Hardiness = 5;
        public const int Count = 6;

        static readonly string[] Names = { "Lifeblood", "Invocation", "Finesse", "Deadeye", "Quickness", "Hardiness" };

        public static string Name(int stat)
        {
            return stat >= 0 && stat < Count ? Names[stat] : "-";
        }

        /// <summary>The stat that governs a weapon type, or -1 for none.</summary>
        public static int ForWeapon(WeaponType t)
        {
            switch (t)
            {
                case WeaponType.Melee: return Finesse;
                case WeaponType.Firearm: return Deadeye;
                case WeaponType.Orb: return Invocation;
                default: return -1;
            }
        }

        /// <summary>The weapon type a stat governs (None for Lifeblood, Quickness and Hardiness).</summary>
        public static WeaponType WeaponFor(int stat)
        {
            switch (stat)
            {
                case Finesse: return WeaponType.Melee;
                case Deadeye: return WeaponType.Firearm;
                case Invocation: return WeaponType.Orb;
                default: return WeaponType.None;
            }
        }
    }

    /// <summary>Stat bonuses granted by a piece of equipment.</summary>
    public sealed class StatBlock
    {
        public readonly int[] Values = new int[StatId.Count];

        public int this[int stat]
        {
            get { return stat >= 0 && stat < StatId.Count ? Values[stat] : 0; }
            set { if (stat >= 0 && stat < StatId.Count) Values[stat] = value; }
        }

        public StatBlock With(int stat, int value)
        {
            this[stat] = value;
            return this;
        }

        public bool IsEmpty
        {
            get
            {
                for (int i = 0; i < Values.Length; i++) if (Values[i] != 0) return false;
                return true;
            }
        }

        public void AddTo(int[] totals)
        {
            for (int i = 0; i < Values.Length && i < totals.Length; i++) totals[i] += Values[i];
        }

        /// <summary>"+3 Finesse, +2 Quickness" style text.</summary>
        public string Describe(string separator)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Values.Length; i++)
            {
                if (Values[i] == 0) continue;
                if (sb.Length > 0) sb.Append(separator);
                sb.Append(Values[i] > 0 ? "+" : "").Append(Values[i]).Append(" ").Append(StatId.Name(i));
            }
            return sb.ToString();
        }
    }
}
