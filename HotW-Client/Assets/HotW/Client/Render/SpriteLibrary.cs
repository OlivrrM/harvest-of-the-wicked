using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Finds the sprite set for an entity. Real art lives in Resources/HotW/SpriteSets as SpriteSet assets
    /// keyed "spriteKey_faction" (for faction variants, e.g. "player_3") or just "spriteKey" (e.g. "rat").
    /// Anything without art gets a generated placeholder, so art can be added one entity at a time.
    /// Biome pests without their own art borrow their template creature's art ("rat" for "rat_b2"), tinted
    /// with the biome colour. Hats are sets keyed by the item's art key ("hat_orb_3") with 4 Stand sprites.
    /// A player set can have a partner "name_unarmoured" set, shown while no armour is worn (see Unarmoured).
    /// </summary>
    public static class SpriteLibrary
    {
        public const string ResourcePath = "HotW/SpriteSets";
        /// <summary>How strongly a biome tint colours borrowed template art.</summary>
        const float TemplateTintStrength = 0.65f;

        static Dictionary<string, SpriteSet> _sets;
        static readonly Dictionary<string, SpriteSet> _resolved = new Dictionary<string, SpriteSet>();
        static readonly Dictionary<ushort, Sprite[]> _hats = new Dictionary<ushort, Sprite[]>();

        public static int CustomCount { get { Load(); return _sets.Count; } }

        static void Load()
        {
            if (_sets != null) return;
            _sets = new Dictionary<string, SpriteSet>();
            SpriteSet[] all = Resources.LoadAll<SpriteSet>(ResourcePath);
            for (int i = 0; i < all.Length; i++)
            {
                SpriteSet s = all[i];
                string key = string.IsNullOrEmpty(s.Key) ? s.name : s.Key;
                _sets[key.ToLowerInvariant()] = s;
            }
            if (all.Length > 0) Debug.Log("HotW: loaded " + all.Length + " sprite set(s) from Resources/" + ResourcePath);
        }

        public static SpriteSet For(EntityTypeDef def, int faction)
        {
            Color tint;
            return For(def, faction, out tint);
        }

        /// <param name="tint">Colour to multiply the sprites by (white unless the set is borrowed template art).</param>
        public static SpriteSet For(EntityTypeDef def, int faction, out Color tint)
        {
            Load();
            tint = Color.white;
            string key = def != null && !string.IsNullOrEmpty(def.SpriteKey) ? def.SpriteKey.ToLowerInvariant() : "unknown";
            bool variant = def != null && def.FactionVariant;
            string id = variant ? key + "_" + faction : key;
            string template = def != null && !string.IsNullOrEmpty(def.ArtTemplate) ? def.ArtTemplate.ToLowerInvariant() : null;

            SpriteSet set;
            bool borrowed = false;
            if (!_resolved.TryGetValue(id, out set) || set == null)
            {
                if (variant && _sets.TryGetValue(id, out set)) { }
                else if (_sets.TryGetValue(key, out set)) { }
                else if (template != null)
                {
                    // Biome pest without its own art: the template creature's art (real or placeholder).
                    if (!_sets.TryGetValue(template, out set)) set = PlaceholderArt.Get(template, def.Faction, false);
                }
                else
                {
                    bool directional = def != null && def.Kind == EntityKind.Player;
                    set = PlaceholderArt.Get(key, variant ? faction : (def != null ? def.Faction : 0), directional);
                }
                _resolved[id] = set;
            }
            borrowed = template != null && !_sets.ContainsKey(key) && !(variant && _sets.ContainsKey(id));
            if (borrowed && def.Tint != 0)
            {
                Color c = new Color(((def.Tint >> 16) & 255) / 255f, ((def.Tint >> 8) & 255) / 255f, (def.Tint & 255) / 255f);
                tint = Color.Lerp(Color.white, c, TemplateTintStrength);
            }
            return set;
        }

        /// <summary>Suffix of a player sheet drawn while no armour is worn ("player_1_unarmoured").</summary>
        public const string UnarmouredSuffix = "_unarmoured";

        /// <summary>
        /// The set shown while a character wears no armour, or null. Player art can come as two sheets with the
        /// same layout: the main one with white clothing, which armour dyes, and "name_unarmoured" with the
        /// clothing's own colour (black for The Wicked).
        /// </summary>
        public static SpriteSet Unarmoured(SpriteSet set)
        {
            if (set == null || string.IsNullOrEmpty(set.Key)) return null;
            Load();
            SpriteSet u;
            return _sets.TryGetValue(set.Key.ToLowerInvariant() + UnarmouredSuffix, out u) ? u : null;
        }

        /// <summary>The four hat sprites (Down, Up, Left, Right) for a hat item, or null when it has none.</summary>
        public static Sprite[] Hat(ushort itemId)
        {
            if (itemId == 0) return null;
            Sprite[] sprites;
            if (_hats.TryGetValue(itemId, out sprites)) return sprites;
            ItemDef d = Items.Get(itemId);
            if (d == null || d.Category != ItemCategory.Hat)
            {
                _hats[itemId] = null;
                return null;
            }
            Load();
            string key = (string.IsNullOrEmpty(d.ArtKey) ? "hat_" + itemId : d.ArtKey).ToLowerInvariant();
            SpriteSet set;
            if (_sets.TryGetValue(key, out set) && set.Stand != null && set.Stand.Length >= 4)
                sprites = new Sprite[] { set.Stand[0], set.Stand[1], set.Stand[2], set.Stand[3] };
            else
                sprites = PlaceholderArt.Hat(d);
            _hats[itemId] = sprites;
            return sprites;
        }
    }
}
