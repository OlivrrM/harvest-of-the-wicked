using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Generates simple 24x24 pixel-art sprite sheets for every entity so the game is playable before real
    /// art exists. Sheets use exactly the layout real art should use (see SpriteSet): rows top to bottom
    /// are Stand, Walk, Firearm, Melee, Orb; columns are 2 frames, or 8 for directional sets
    /// (Down, Up, Left, Right x 2 frames). HotW > Export Placeholder Sprite Sheets writes them out as PNG
    /// templates to paint over.
    /// </summary>
    public static class PlaceholderArt
    {
        public const int Cell = 24;
        public const int Rows = 5;

        sealed class Look
        {
            public Color32 Skin = C(0.93f, 0.78f, 0.62f);
            public Color32 Body = C(0.5f, 0.5f, 0.5f);
            public Color32 BodyDark = C(0.35f, 0.35f, 0.35f);
            public Color32 Legs = C(0.25f, 0.2f, 0.17f);
            public Color32 Hair = C(0.35f, 0.24f, 0.15f);
            public Color32 Eye = C(0.1f, 0.08f, 0.08f);
            public Color32 Accent = C(0.85f, 0.75f, 0.3f);
            public Color32 WeaponColor = C(0.75f, 0.75f, 0.78f);
            public int Hat; // 0 none, 1 hood, 2 pointed hat, 3 crown, 4 helmet, 5 brimmed hat, 6 cap
            public bool Beard, Hunched, Snout, Robe, Apron, GlowEyes;
            public MeleeStyle Claws;
        }

        const int HatNone = 0, HatHood = 1, HatPointed = 2, HatCrown = 3, HatHelmet = 4, HatBrim = 5, HatCap = 6;

        static readonly Dictionary<string, SpriteSet> Cache = new Dictionary<string, SpriteSet>();

        static Color32 C(float r, float g, float b)
        {
            return new Color32((byte)(r * 255f), (byte)(g * 255f), (byte)(b * 255f), 255);
        }

        static Color32 C(uint hex)
        {
            return new Color32((byte)((hex >> 16) & 255), (byte)((hex >> 8) & 255), (byte)(hex & 255), 255);
        }

        static Color32 Shade(Color32 c, float k)
        {
            return new Color32((byte)Mathf.Clamp(c.r * k, 0f, 255f), (byte)Mathf.Clamp(c.g * k, 0f, 255f), (byte)Mathf.Clamp(c.b * k, 0f, 255f), c.a);
        }

        public static SpriteSet Get(string key, int faction, bool directional, int gun = 0)
        {
            string id = key + "_" + faction + (directional ? "_d" : "") + (gun == 0 ? "" : "_gun" + gun);
            SpriteSet set;
            if (Cache.TryGetValue(id, out set) && set != null) return set;
            int cols = directional ? 8 : 2;
            Painter p = PaintSheet(key, faction, directional, gun);
            Texture2D tex = ToTexture(p.Pixels, cols * Cell, Rows * Cell, "Placeholder " + key);
            set = ScriptableObject.CreateInstance<SpriteSet>();
            set.name = "Placeholder " + id;
            set.hideFlags = HideFlags.DontSave;
            set.Key = id;
            set.Directional = directional;
            for (int row = 0; row < Rows; row++)
            {
                Sprite[] sprites = new Sprite[cols];
                for (int col = 0; col < cols; col++)
                {
                    Rect r = new Rect(col * Cell, (Rows - 1 - row) * Cell, Cell, Cell);
                    sprites[col] = Sprite.Create(tex, r, new Vector2(0.5f, 1f / Cell), Cell, 0, SpriteMeshType.FullRect);
                    sprites[col].name = key + " " + SpriteSet.RowNames[row] + " " + col;
                }
                set.SetRow(row, sprites);
            }
            if (directional)
            {
                // Players wear armour (tints the clothing) and hats (drawn at the head anchor).
                set.Mask = ToTexture(p.Mask, cols * Cell, Rows * Cell, "Placeholder mask " + key);
                set.HeadAnchors = SpriteSet.AnchorsFromMask(p.Mask, cols * Cell, Rows * Cell, cols, Rows);
                set.AnchorColumns = cols;
            }
            Cache[id] = set;
            return set;
        }

        static Painter PaintSheet(string key, int faction, bool directional, int gun = 0)
        {
            int cols = directional ? 8 : 2;
            Painter p = new Painter(cols * Cell, Rows * Cell);
            p.Gun = gun;
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int dir = directional ? col / 2 : SpriteSet.DirDown;
                    int frame = col & 1;
                    p.Begin(col * Cell, (Rows - 1 - row) * Cell);
                    PaintCell(p, key ?? "", faction, row, dir, frame);
                    p.Outline();
                }
            }
            return p;
        }

        static Texture2D ToTexture(Color32[] pixels, int w, int h, string name)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            tex.name = name;
            return tex;
        }

        /// <summary>Paints a whole sheet. Also used by the editor to export templates.</summary>
        public static Texture2D BuildSheet(string key, int faction, bool directional)
        {
            int cols = directional ? 8 : 2;
            return ToTexture(PaintSheet(key, faction, directional).Pixels, cols * Cell, Rows * Cell, "Placeholder " + key);
        }

        /// <summary>
        /// The clothing mask matching BuildSheet: red = clothing that armour tints, green pixels just above the
        /// top centre of each head = where hats sit. Exported next to player templates.
        /// </summary>
        public static Texture2D BuildMask(string key, int faction, bool directional)
        {
            int cols = directional ? 8 : 2;
            return ToTexture(PaintSheet(key, faction, directional).Mask, cols * Cell, Rows * Cell, "Placeholder mask " + key);
        }

        // ------------------------------------------------------------------ hats

        /// <summary>Hat cells are as big as a character cell; the point that sits on the head is here.</summary>
        public const float HatPivotX = 0.5f, HatPivotY = 0.25f;

        /// <summary>The four sprites (Down, Up, Left, Right) of a hat item.</summary>
        public static Sprite[] Hat(ItemDef d)
        {
            Texture2D tex = BuildHatSheet(d);
            Sprite[] sprites = new Sprite[4];
            for (int dir = 0; dir < 4; dir++)
            {
                sprites[dir] = Sprite.Create(tex, new Rect(dir * Cell, 0, Cell, Cell), new Vector2(HatPivotX, HatPivotY), Cell, 0, SpriteMeshType.FullRect);
                sprites[dir].name = d.Name + " " + dir;
            }
            return sprites;
        }

        /// <summary>A hat sheet: one row of 4 cells, Down, Up, Left, Right. Also exported as a template.</summary>
        public static Texture2D BuildHatSheet(ItemDef d)
        {
            Painter p = new Painter(4 * Cell, Cell);
            for (int dir = 0; dir < 4; dir++)
            {
                p.Begin(dir * Cell, 0);
                PaintHat(p, d, dir);
                p.Outline();
            }
            return ToTexture(p.Pixels, 4 * Cell, Cell, "Placeholder " + d.ArtKey);
        }

        /// <summary>
        /// Hat shapes by the weapon type they boost: melee helmets, firearm brimmed hats, orb pointed hats.
        /// Higher tiers get trims, crests, feathers and gold. The head lies under the anchor: pixels 9-14
        /// wide, rows 0-5 high, its top at row 6.
        /// </summary>
        static void PaintHat(Painter p, ItemDef d, int dir)
        {
            bool side = dir == SpriteSet.DirLeft || dir == SpriteSet.DirRight;
            bool back = dir == SpriteSet.DirUp;
            p.Mirror = dir == SpriteSet.DirRight;
            int tier = Mathf.Max(1, (int)d.Tier);
            Color32 main = C(d.Color);
            Color32 dark = Shade(main, 0.68f);
            Color32 light = Shade(main, 1.3f);
            Color32 gold = C(0.96f, 0.8f, 0.3f);
            Color32 trim = tier >= 7 ? gold : (tier >= 4 ? C(0.82f, 0.84f, 0.9f) : dark);
            switch (d.HatType)
            {
                case WeaponType.Melee:
                    // Helmet.
                    p.Rect(8, 3, 8, 5, main);
                    p.Rect(9, 8, 6, 1, main);
                    p.Rect(10, 7, 3, 1, light);
                    p.Rect(8, 3, 8, 1, trim);
                    if (side) p.Rect(8, 0, 2, 3, dark);
                    else if (!back) p.Rect(11, 0, 2, 3, dark);
                    if (tier >= 4)
                    {
                        if (side) p.Rect(11, 9, 5, 2, trim);
                        else p.Rect(11, 9, 2, 3, trim);
                    }
                    if (tier >= 7)
                    {
                        p.Px(7, 7, light);
                        p.Px(6, 8, light);
                        p.Px(6, 9, light);
                        if (!side)
                        {
                            p.Px(16, 7, light);
                            p.Px(17, 8, light);
                            p.Px(17, 9, light);
                        }
                    }
                    break;
                case WeaponType.Firearm:
                    // Brimmed hat.
                    if (side) p.Rect(5, 5, 14, 1, dark);
                    else p.Rect(6, 5, 12, 1, dark);
                    p.Rect(9, 6, 6, 3, main);
                    p.Rect(10, 9, 4, 1, main);
                    p.Rect(9, 6, 6, 1, trim);
                    if (tier >= 4)
                    {
                        p.Line(14, 7, 17, 11, light);
                        p.Px(16, 11, light);
                    }
                    if (tier >= 7 && !back) p.Px(side ? 9 : 11, 6, C(1f, 0.95f, 0.7f));
                    break;
                case WeaponType.Orb:
                    // Pointed hat, the tip bending backwards.
                    p.Rect(6, 5, 12, 1, dark);
                    p.Rect(9, 6, 6, 2, main);
                    p.Rect(10, 8, 4, 2, main);
                    p.Rect(11, 10, 2, 2, main);
                    p.Px(side ? 13 : 12, 12, main);
                    p.Px(side ? 14 : 12, 13, main);
                    p.Rect(9, 6, 6, 1, trim);
                    if (tier >= 4 && !back) p.Px(side ? 10 : 12, 8, gold);
                    if (tier >= 7) p.Px(side ? 15 : 12, 14, C(1f, 0.95f, 0.6f));
                    break;
                default:
                    p.Rect(9, 5, 6, 2, main);
                    break;
            }
        }

        // ------------------------------------------------------------------ what each key looks like

        static void PaintCell(Painter p, string key, int faction, int row, int dir, int frame)
        {
            switch (key)
            {
                case "rat": Rat(p, row, frame); return;
                case "bat": Bat(p, row, frame); return;
                case "wisp": Wisp(p, row, frame); return;
                case "lootbag": Sack(p, frame); return;
                case "corpse": Corpse(p, frame); return;
            }
            Look look = LookFor(key, faction);
            Humanoid(p, look, row, dir, frame);
        }

        static Look LookFor(string key, int faction)
        {
            Look l = new Look();
            Color32 fc = C(Factions.Get(faction).Color);
            l.Body = fc;
            l.BodyDark = Shade(fc, 0.7f);
            switch (faction)
            {
                case FactionId.Wicked: l.Skin = C(0.78f, 0.86f, 0.62f); l.Hair = C(0.2f, 0.38f, 0.16f); break;
                case FactionId.Ashborn: l.Skin = C(0.42f, 0.36f, 0.35f); l.Hair = C(0.95f, 0.45f, 0.15f); break;
                case FactionId.Frostbound: l.Skin = C(0.82f, 0.89f, 0.96f); l.Hair = C(0.95f, 0.97f, 1f); break;
                case FactionId.Mirefolk: l.Skin = C(0.5f, 0.66f, 0.56f); l.Hair = C(0.16f, 0.24f, 0.2f); break;
                case FactionId.Dunewalkers: l.Skin = C(0.82f, 0.64f, 0.44f); l.Hair = C(0.12f, 0.1f, 0.08f); l.Hat = HatHood; break;
            }
            switch (key)
            {
                case "player":
                    l.Legs = Shade(fc, 0.45f);
                    break;
                case "guard":
                    l.Hat = HatHelmet;
                    l.Accent = C(0.62f, 0.64f, 0.68f);
                    l.WeaponColor = C(0.7f, 0.7f, 0.72f);
                    break;
                case "rifleman":
                    l.Hat = HatBrim;
                    l.Accent = Shade(fc, 0.5f);
                    break;
                case "mystic":
                    l.Hat = HatHood;
                    l.Robe = true;
                    l.WeaponColor = C(0.5f, 0.65f, 0.95f);
                    break;
                case "sawyer":
                    l.Apron = true;
                    l.Accent = C(0.45f, 0.32f, 0.2f);
                    l.Hat = HatCap;
                    break;
                case "carpenter":
                    l.Apron = true;
                    l.Accent = C(0.62f, 0.5f, 0.3f);
                    break;
                case "quartermaster":
                    l.Body = C(0.3f, 0.42f, 0.25f);
                    l.BodyDark = C(0.2f, 0.3f, 0.17f);
                    l.Hat = HatBrim;
                    l.Accent = fc;
                    break;
                case "elder":
                    l.Robe = true;
                    l.Body = C(0.82f, 0.8f, 0.74f);
                    l.BodyDark = Shade(fc, 0.8f);
                    l.Beard = true;
                    l.Hair = C(0.92f, 0.92f, 0.9f);
                    l.Hat = HatHood;
                    break;
                case "boss":
                    l.Hat = HatCrown;
                    l.Robe = true;
                    l.GlowEyes = true;
                    l.Eye = Shade(fc, 1.4f);
                    l.Accent = C(0.95f, 0.8f, 0.25f);
                    break;
                case "hollowking":
                case "husk":
                case "hollowgunner":
                case "hollowseer":
                    l.Skin = C(0.62f, 0.56f, 0.66f);
                    l.Body = C(0.3f, 0.18f, 0.36f);
                    l.BodyDark = C(0.2f, 0.12f, 0.25f);
                    l.Legs = C(0.16f, 0.1f, 0.18f);
                    l.Hair = C(0.12f, 0.08f, 0.14f);
                    l.Eye = C(0.85f, 0.4f, 1f);
                    l.GlowEyes = true;
                    l.WeaponColor = C(0.6f, 0.3f, 0.75f);
                    if (key == "hollowking") { l.Hat = HatCrown; l.Robe = true; l.Accent = C(0.75f, 0.65f, 0.3f); l.Body = C(0.4f, 0.15f, 0.48f); }
                    else if (key == "husk") { l.Hunched = true; l.Claws = MeleeStyle.Rake; }
                    else if (key == "hollowgunner") l.Hat = HatBrim;
                    else { l.Hat = HatHood; l.Robe = true; }
                    break;
                case "ghoul":
                    l.Claws = MeleeStyle.Scratch;
                    l.Skin = C(0.55f, 0.62f, 0.5f);
                    l.Body = C(0.32f, 0.3f, 0.22f);
                    l.BodyDark = C(0.22f, 0.2f, 0.15f);
                    l.Legs = C(0.2f, 0.18f, 0.14f);
                    l.Hair = C(0.25f, 0.27f, 0.22f);
                    l.Eye = C(0.95f, 0.9f, 0.3f);
                    l.GlowEyes = true;
                    l.Hunched = true;
                    break;
                case "werewolf":
                    l.Claws = MeleeStyle.Scratch;
                    l.Skin = C(0.45f, 0.33f, 0.22f);
                    l.Body = C(0.4f, 0.29f, 0.19f);
                    l.BodyDark = C(0.3f, 0.21f, 0.14f);
                    l.Legs = C(0.32f, 0.23f, 0.15f);
                    l.Hair = C(0.3f, 0.21f, 0.13f);
                    l.Eye = C(1f, 0.85f, 0.2f);
                    l.GlowEyes = true;
                    l.Snout = true;
                    l.Hunched = true;
                    l.Hat = 7; // ears
                    break;
                case "moonwitch":
                    l.Skin = C(0.86f, 0.86f, 0.95f);
                    l.Body = C(0.35f, 0.22f, 0.5f);
                    l.BodyDark = C(0.24f, 0.15f, 0.36f);
                    l.Hair = C(0.85f, 0.85f, 0.95f);
                    l.Hat = HatPointed;
                    l.Robe = true;
                    l.WeaponColor = C(0.75f, 0.5f, 1f);
                    break;
            }
            return l;
        }

        // ------------------------------------------------------------------ humanoids

        static void Humanoid(Painter p, Look l, int row, int dir, int frame)
        {
            bool side = dir == SpriteSet.DirLeft || dir == SpriteSet.DirRight;
            p.Mirror = dir == SpriteSet.DirRight || dir == SpriteSet.DirUp;
            bool back = dir == SpriteSet.DirUp;

            int bob = row == SpriteSet.RowStand && frame == 1 ? -1 : 0;
            int hunch = l.Hunched ? -1 : 0;
            int yT = 7 + bob + hunch;    // torso bottom
            int yH = 15 + bob + hunch * 2; // head bottom

            // Clothing (legs, torso, sleeves, hoods) is marked in the mask so armour can tint it.
            p.Cloth = true;

            // Legs
            if (side)
            {
                if (row == SpriteSet.RowWalk && frame == 0)
                {
                    p.Rect(8, 1, 2, 6, l.Legs);
                    p.Rect(13, 1, 2, 6, Shade(l.Legs, 0.8f));
                }
                else if (row == SpriteSet.RowWalk)
                {
                    p.Rect(10, 1, 2, 6, l.Legs);
                    p.Rect(12, 2, 2, 5, Shade(l.Legs, 0.8f));
                }
                else
                {
                    p.Rect(10, 1, 3, 6, l.Legs);
                }
            }
            else
            {
                int lUp = row == SpriteSet.RowWalk && frame == 0 ? 1 : 0;
                int rUp = row == SpriteSet.RowWalk && frame == 1 ? 1 : 0;
                p.Rect(9, 1 + lUp, 2, 6 - lUp, l.Legs);
                p.Rect(13, 1 + rUp, 2, 6 - rUp, l.Legs);
                p.Rect(9, 1 + lUp, 2, 1, Shade(l.Legs, 0.6f));
                p.Rect(13, 1 + rUp, 2, 1, Shade(l.Legs, 0.6f));
            }

            // Torso (robes reach the ground)
            int tx = side ? 9 : 8, tw = side ? 6 : 8;
            if (l.Robe)
            {
                p.Rect(tx - 1, 1, tw + 2, yT - 1 + 8 - 1, l.BodyDark);
                p.Rect(tx, yT, tw, 8, l.Body);
            }
            else
            {
                p.Rect(tx, yT, tw, 8, l.Body);
                p.Rect(tx, yT, tw, 1, Shade(l.Body, 0.6f)); // belt
                p.Rect(side ? tx + tw - 2 : tx + tw - 2, yT + 1, 2, 7, l.BodyDark);
            }
            p.Cloth = false;
            if (l.Apron && !back) p.Rect(side ? tx : tx + 2, yT, side ? 3 : 4, 6, l.Accent);

            // Head
            int hx = side ? 8 : 9;
            if (l.Hunched && side) hx -= 1;
            p.Rect(hx, yH, 6, 6, l.Skin);
            if (l.Snout)
            {
                if (side) p.Rect(hx - 2, yH + 1, 3, 2, Shade(l.Skin, 0.85f));
                else if (!back) p.Rect(hx + 2, yH, 2, 2, Shade(l.Skin, 0.85f));
            }
            // Hair
            if (back)
            {
                p.Rect(hx, yH + 1, 6, 5, l.Hair);
            }
            else if (side)
            {
                p.Rect(hx + 3, yH + 2, 3, 4, l.Hair);
                p.Rect(hx, yH + 5, 6, 1, l.Hair);
            }
            else
            {
                p.Rect(hx, yH + 5, 6, 1, l.Hair);
                p.Rect(hx, yH + 3, 1, 2, l.Hair);
                p.Rect(hx + 5, yH + 3, 1, 2, l.Hair);
            }
            // Face
            if (!back)
            {
                Color32 eye = l.Eye;
                if (side) p.Px(hx + 1, yH + 3, eye);
                else
                {
                    p.Px(hx + 1, yH + 3, eye);
                    p.Px(hx + 4, yH + 3, eye);
                }
                if (l.GlowEyes)
                {
                    if (side) p.Px(hx + 1, yH + 2, Shade(eye, 0.7f));
                    else { p.Px(hx + 1, yH + 2, Shade(eye, 0.7f)); p.Px(hx + 4, yH + 2, Shade(eye, 0.7f)); }
                }
                if (l.Beard)
                {
                    if (side) p.Rect(hx, yH - 1, 3, 2, l.Hair);
                    else p.Rect(hx + 1, yH - 2, 4, 3, l.Hair);
                }
            }
            Hat(p, l, hx, yH, side, back);

            // Arms and weapon pose
            Arms(p, l, row, frame, side, back, tx, tw, yT);

            // Hats sit on the top centre of the head (two pixels mark it: the head is 6 pixels wide).
            p.Anchor(hx + 2, yH + 6);
            p.Anchor(hx + 3, yH + 6);
        }

        static void Hat(Painter p, Look l, int hx, int yH, bool side, bool back)
        {
            switch (l.Hat)
            {
                case HatHood:
                    p.Cloth = true;
                    p.Rect(hx - 1, yH + 4, 8, 3, l.BodyDark);
                    p.Rect(hx - 1, yH, 1, 5, l.BodyDark);
                    p.Rect(hx + 6, yH, 1, 5, l.BodyDark);
                    if (back) p.Rect(hx, yH, 6, 5, l.BodyDark);
                    p.Cloth = false;
                    break;
                case HatPointed:
                    p.Rect(hx - 2, yH + 5, 10, 1, l.BodyDark);
                    p.Rect(hx, yH + 6, 6, 2, l.BodyDark);
                    p.Rect(hx + 1, yH + 8, 4, 1, l.BodyDark);
                    p.Rect(hx + 2, yH + 9, 2, 1, l.BodyDark);
                    p.Px(side ? hx + 4 : hx + 3, yH + 10, l.BodyDark);
                    break;
                case HatCrown:
                    p.Rect(hx, yH + 6, 6, 1, l.Accent);
                    p.Px(hx, yH + 7, l.Accent);
                    p.Px(hx + 2, yH + 7, l.Accent);
                    p.Px(hx + 3, yH + 7, l.Accent);
                    p.Px(hx + 5, yH + 7, l.Accent);
                    break;
                case HatHelmet:
                    p.Rect(hx - 1, yH + 4, 8, 3, l.Accent);
                    if (!back) p.Rect(hx + 2, yH + 1, side ? 1 : 2, 3, Shade(l.Accent, 0.8f));
                    break;
                case HatBrim:
                    p.Rect(hx - 2, yH + 5, 10, 1, l.Accent);
                    p.Rect(hx, yH + 6, 6, 2, l.Accent);
                    break;
                case HatCap:
                    p.Rect(hx, yH + 5, 6, 2, l.Accent);
                    if (!back) p.Rect(side ? hx - 2 : hx, yH + 5, side ? 3 : 6, 1, Shade(l.Accent, 0.8f));
                    break;
                case 7: // pointed ears
                    p.Px(hx, yH + 6, l.Hair);
                    p.Px(hx, yH + 7, l.Hair);
                    p.Px(hx + 5, yH + 6, l.Hair);
                    p.Px(hx + 5, yH + 7, l.Hair);
                    break;
            }
        }

        static void Arms(Painter p, Look l, int row, int frame, bool side, bool back, int tx, int tw, int yT)
        {
            Color32 sleeve = Shade(l.Body, 0.85f);
            Color32 hand = l.Skin;
            Color32 metal = l.WeaponColor;
            Color32 dark = C(0.16f, 0.15f, 0.16f);
            Color32 flash = C(1f, 0.92f, 0.5f);
            Color32 orb = l.WeaponColor;
            Color32 orbHot = Shade(l.WeaponColor, 1.35f);
            Color32 white = C(1f, 1f, 1f);

            if (side)
            {
                switch (row)
                {
                    case SpriteSet.RowFirearm:
                        p.ClothRect(8, yT + 4, 4, 2, sleeve);
                        if (p.Gun == WickedMotion.Rifle)
                        {
                            p.Rect(2, yT + 5, 10, 1, dark);
                            p.Rect(4, yT + 4, 3, 2, C(0x99502C));
                            p.Rect(7, yT + 4, 4, 2, dark);
                            p.Rect(11, yT + 3, 3, 2, C(0x773D23));
                            p.Line(8, yT + 4, 7, yT + 1, dark);
                            p.Px(6, yT + 1, dark);
                        }
                        else if (p.Gun == WickedMotion.Smg)
                        {
                            p.Rect(2, yT + 5, 2, 1, dark);
                            p.Rect(4, yT + 4, 6, 3, dark);
                            p.Line(4, yT + 6, 9, yT + 6, C(0x6D6766));
                            p.Line(7, yT + 4, 10, yT + 1, dark);
                        }
                        else p.Rect(2, yT + 4, 7, 2, dark);
                        p.Rect(8, yT + 3, 2, 1, dark);
                        p.Px(7, yT + 4, hand);
                        if (frame == 1)
                        {
                            p.Rect(0, yT + 3, 2, 4, flash);
                            p.Px(1, yT + 7, flash);
                            p.Px(1, yT + 2, flash);
                        }
                        return;
                    case SpriteSet.RowMelee:
                        if (frame == 0)
                        {
                            // Ready: blade raised over the shoulder.
                            p.ClothRect(12, yT + 4, 2, 4, sleeve);
                            p.Line(13, yT + 8, 17, yT + 15, metal);
                            p.Px(13, yT + 7, hand);
                        }
                        else
                        {
                            // Swing: blade thrust forward.
                            p.ClothRect(7, yT + 3, 5, 2, sleeve);
                            p.Rect(0, yT + 3, 7, 2, metal);
                            p.Px(7, yT + 3, hand);
                        }
                        return;
                    case SpriteSet.RowOrb:
                        if (frame == 0)
                        {
                            p.ClothRect(9, yT + 3, 3, 2, sleeve);
                            p.Disc(8, yT + 6, 1.6f, orb);
                            p.Px(8, yT + 7, white);
                        }
                        else
                        {
                            p.ClothRect(5, yT + 4, 6, 2, sleeve);
                            p.Disc(3, yT + 6, 2.6f, orbHot);
                            p.Px(3, yT + 7, white);
                            p.Px(0, yT + 9, orbHot);
                            p.Px(1, yT + 3, orbHot);
                        }
                        return;
                    default:
                    {
                        int swing = row == SpriteSet.RowWalk ? (frame == 0 ? -1 : 1) : 0;
                        p.ClothRect(11 + swing, yT + 2, 2, 6, sleeve);
                        p.Px(11 + swing, yT + 1, hand);
                        return;
                    }
                }
            }

            // Front or back view: arms at both sides; the weapon is in the right hand
            // (the viewer's left from the front; mirrored from behind).
            int lx = tx - 2, rx = tx + tw;
            // Single-view claw users mirror the raised and extended paw with the rest of the body.
            if (row == SpriteSet.RowMelee && l.Claws != MeleeStyle.Swing)
            {
                bool down = l.Claws == MeleeStyle.Rake;
                int x = rx + (frame == 0 ? 1 : 3);
                int y = yT + (frame == 0 ? (down ? 11 : 7) : (down ? 1 : 4));
                p.ClothRect(lx, yT+2, 2, 5, sleeve);
                p.Rect(lx, yT+1, 2, 2, hand);
                p.Line(rx-1,yT+6,x,y,sleeve);
                p.Line(rx,yT+5,x,y-1,sleeve);
                p.Rect(x-1,y-1,3,3,hand);
                for (int i=-1; i<=1; i++) p.Px(x+2+(i==0?1:0),y+i,C(0xE2CA9A));
                return;
            }
            switch (row)
            {
                case SpriteSet.RowFirearm:
                    p.ClothRect(lx + 1, yT + 3, 2, 4, sleeve);
                    p.ClothRect(rx - 1, yT + 3, 2, 4, sleeve);
                    if (p.Gun == WickedMotion.Smg)
                    {
                        p.Line(6, yT + 1, 11, yT + 6, dark);
                        p.Line(7, yT + 1, 12, yT + 6, dark);
                        p.Line(9, yT + 2, 12, yT + 5, C(0x615B5E));
                    }
                    else if (p.Gun == WickedMotion.Rifle)
                    {
                        p.Rect(10, yT + 1, 3, 6, C(0x814527));
                        p.Rect(11, yT, 1, 8, dark);
                    }
                    else p.Rect(10, yT + 2, 4, 3, dark);
                    if (!back) p.Px(11, yT + 3, C(0.4f, 0.4f, 0.42f));
                    if (frame == 1 && !back)
                    {
                        p.Rect(10, yT - 3, 4, 4, flash);
                        p.Px(9, yT - 1, flash);
                        p.Px(14, yT - 1, flash);
                    }
                    else if (frame == 1)
                    {
                        p.Rect(10, yT + 9, 4, 2, flash);
                    }
                    return;
                case SpriteSet.RowMelee:
                    p.ClothRect(rx, yT + 1, 2, 6, sleeve);
                    if (frame == 0)
                    {
                        p.ClothRect(lx, yT + 3, 2, 5, sleeve);
                        p.Px(lx, yT + 2, hand);
                        p.Rect(lx - 1, yT + 3, 1, 10, metal);
                        p.Rect(lx - 2, yT + 3, 3, 1, C(0.45f, 0.3f, 0.15f));
                    }
                    else
                    {
                        p.ClothRect(lx + 1, yT + 1, 3, 2, sleeve);
                        p.Line(1, yT + 8, 19, yT - 2, metal);
                        p.Px(lx + 2, yT + 1, hand);
                    }
                    return;
                case SpriteSet.RowOrb:
                    p.ClothRect(rx, yT + 1, 2, 6, sleeve);
                    if (frame == 0)
                    {
                        p.ClothRect(lx, yT + 2, 2, 6, sleeve);
                        p.Disc(lx + 1, yT + 1, 1.6f, orb);
                        p.Px(lx + 1, yT + 2, white);
                    }
                    else
                    {
                        p.ClothRect(lx + 1, yT + 3, 3, 2, sleeve);
                        p.Disc(11.5f, yT + 3, 2.8f, orbHot);
                        p.Px(11, yT + 4, white);
                        p.Px(6, yT + 8, orbHot);
                        p.Px(17, yT + 7, orbHot);
                        p.Px(12, yT - 2, orbHot);
                    }
                    return;
                default:
                {
                    int sw = row == SpriteSet.RowWalk ? (frame == 0 ? 1 : -1) : 0;
                    p.ClothRect(lx, yT + 2 + sw, 2, 6, sleeve);
                    p.ClothRect(rx, yT + 2 - sw, 2, 6, sleeve);
                    p.Px(lx, yT + 1 + sw, hand);
                    p.Px(rx + 1, yT + 1 - sw, hand);
                    return;
                }
            }
        }

        // ------------------------------------------------------------------ creatures

        static void Rat(Painter p, int row, int frame)
        {
            Color32 fur = C(0.45f, 0.4f, 0.36f), dark = C(0.32f, 0.28f, 0.25f), pink = C(0.85f, 0.6f, 0.6f);
            bool attack = row == SpriteSet.RowMelee || row == SpriteSet.RowFirearm || row == SpriteSet.RowOrb;
            int lunge = attack && frame == 1 ? 2 : 0;
            int legs = row == SpriteSet.RowWalk ? frame : 0;
            p.Line(1, 5, 6, 4, pink);
            p.Ellipse(11 + lunge * 0.5f, 5, 6, 3, fur);
            p.Ellipse(11 + lunge * 0.5f, 4, 5, 1.5f, dark);
            p.Disc(17 + lunge, 6, 2.6f, fur);
            p.Px(18 + lunge, 9, pink);
            p.Px(19 + lunge, 7, C(0.9f, 0.15f, 0.15f));
            p.Px(20 + lunge, 5, pink);
            if (attack && frame == 1) p.Rect(19 + lunge, 3, 2, 1, C(0.8f, 0.2f, 0.2f));
            p.Px(8 + legs, 1, dark);
            p.Px(14 - legs, 1, dark);
            p.Px(9 + legs, 1, dark);
            p.Px(15 - legs, 1, dark);
            if (row == SpriteSet.RowStand && frame == 1) p.Px(13, 9, fur);
        }

        static void Bat(Painter p, int row, int frame)
        {
            Color32 body = C(0.3f, 0.24f, 0.28f), wing = C(0.22f, 0.17f, 0.21f), eye = C(1f, 0.25f, 0.2f);
            bool up = frame == 0;
            int y = 9;
            p.Disc(12, y + 4, 2.6f, body);
            p.Px(10, y + 7, body);
            p.Px(14, y + 7, body);
            p.Px(11, y + 5, eye);
            p.Px(13, y + 5, eye);
            if (up)
            {
                p.Tri(10, y + 4, 2, y + 11, 4, y + 3, wing);
                p.Tri(14, y + 4, 22, y + 11, 20, y + 3, wing);
            }
            else
            {
                p.Tri(10, y + 4, 2, y - 3, 5, y + 5, wing);
                p.Tri(14, y + 4, 22, y - 3, 19, y + 5, wing);
            }
            if (row == SpriteSet.RowMelee && frame == 1) p.Rect(11, y + 1, 3, 1, C(0.95f, 0.95f, 0.9f));
        }

        static void Wisp(Painter p, int row, int frame)
        {
            Color32 outer = C(0.35f, 0.85f, 0.9f), core = C(0.85f, 1f, 1f);
            bool attack = row == SpriteSet.RowOrb || row == SpriteSet.RowFirearm || row == SpriteSet.RowMelee;
            float r = frame == 0 ? 4.6f : 5.4f;
            if (attack && frame == 1) r = 6.2f;
            p.Px(12, 3, Shade(outer, 0.6f));
            p.Px(11, 5, Shade(outer, 0.75f));
            p.Px(13, 6, Shade(outer, 0.85f));
            p.Disc(12, 12, r, outer);
            p.Disc(12, 12.5f, r * 0.45f, core);
            if (attack && frame == 1)
            {
                p.Px(4, 16, core);
                p.Px(20, 15, core);
                p.Px(12, 21, core);
            }
        }

        static void Sack(Painter p, int frame)
        {
            Color32 cloth = C(0.55f, 0.4f, 0.24f), dark = C(0.42f, 0.3f, 0.18f), tie = C(0.9f, 0.75f, 0.3f);
            int b = frame;
            p.Disc(12, 7 + b * 0.5f, 6f, cloth);
            p.Rect(9, 3, 6, 3, dark);
            p.Rect(10, 12 + b, 4, 3, cloth);
            p.Rect(10, 12 + b, 4, 1, tie);
            p.Px(9, 15 + b, cloth);
            p.Px(14, 15 + b, cloth);
        }

        /// <summary>Placeholder remains: a pool of blood under a heap of flesh with a few bones (ribs, a long bone, a skull).</summary>
        static void Corpse(Painter p, int frame)
        {
            Color32 blood = C(0.4f, 0.04f, 0.05f), bloodLight = C(0.58f, 0.08f, 0.08f);
            Color32 flesh = C(0.62f, 0.26f, 0.22f), fleshDark = C(0.44f, 0.16f, 0.15f);
            Color32 bone = C(0.9f, 0.86f, 0.76f), boneDark = C(0.68f, 0.64f, 0.55f), hole = C(0.15f, 0.08f, 0.07f);
            // Blood spreading over the ground.
            p.Ellipse(12f, 2.5f, 10.5f, 2.6f, blood);
            p.Ellipse(8.5f, 2.6f, 3.6f, 1.1f, bloodLight);
            // The heap of flesh.
            p.Ellipse(12.5f, 4.6f, 6.4f, 3.3f, fleshDark);
            p.Ellipse(12f, 5.1f, 5.1f, 2.6f, flesh);
            // Ribs curving out of the heap, joined by the spine.
            for (int i = 0; i < 3; i++)
            {
                int x = 10 + i * 2;
                p.Line(x, 6, x + 1, 9, bone);
            }
            p.Line(10, 9, 15, 9, boneDark);
            // A long bone across the front, knobbly at both ends.
            p.Line(4, 3, 9, 5, bone);
            p.Px(3, 3, bone);
            p.Px(4, 2, bone);
            p.Px(9, 6, bone);
            p.Px(10, 5, bone);
            // A skull at one side of the heap.
            p.Disc(17.5f, 6.6f, 2.5f, bone);
            p.Rect(16, 3, 3, 2, boneDark);
            p.Px(16, 6, hole);
            p.Px(18, 6, hole);
            // Fresh blood glistens every other frame.
            if (frame == 1) p.Px(7, 3, C(0.85f, 0.25f, 0.22f));
        }

        // ------------------------------------------------------------------ pixel painter

        sealed class Painter
        {
            public readonly Color32[] Pixels;
            /// <summary>Clothing mask: red = clothing, green = head anchor. Opaque black elsewhere.</summary>
            public readonly Color32[] Mask;
            readonly int _w;
            int _ox, _oy;
            public bool Mirror;
            public int Gun;
            /// <summary>Pixels painted while set are clothing.</summary>
            public bool Cloth;

            public Painter(int w, int h)
            {
                _w = w;
                Pixels = new Color32[w * h];
                Mask = new Color32[w * h];
                for (int i = 0; i < Mask.Length; i++) Mask[i] = new Color32(0, 0, 0, 255);
            }

            public void Begin(int ox, int oy)
            {
                _ox = ox;
                _oy = oy;
                Mirror = false;
                Cloth = false;
            }

            public void Px(int x, int y, Color32 c)
            {
                if (x < 0 || y < 0 || x >= Cell || y >= Cell) return;
                if (Mirror) x = Cell - 1 - x;
                int i = (_oy + y) * _w + _ox + x;
                Pixels[i] = c;
                if (Mask[i].g == 0) Mask[i].r = (byte)(Cloth ? 255 : 0);
            }

            public void ClothRect(int x, int y, int w, int h, Color32 c)
            {
                bool was = Cloth;
                Cloth = true;
                Rect(x, y, w, h, c);
                Cloth = was;
            }

            /// <summary>Marks a head anchor pixel (green) in the mask.</summary>
            public void Anchor(int x, int y)
            {
                if (x < 0 || y < 0 || x >= Cell || y >= Cell) return;
                if (Mirror) x = Cell - 1 - x;
                Mask[(_oy + y) * _w + _ox + x] = new Color32(0, 255, 0, 255);
            }

            public void Rect(int x, int y, int w, int h, Color32 c)
            {
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                        Px(x + i, y + j, c);
            }

            public void Disc(float cx, float cy, float r, Color32 c)
            {
                Ellipse(cx, cy, r, r, c);
            }

            public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
            {
                int x0 = Mathf.FloorToInt(cx - rx), x1 = Mathf.CeilToInt(cx + rx);
                int y0 = Mathf.FloorToInt(cy - ry), y1 = Mathf.CeilToInt(cy + ry);
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f) Px(x, y, c);
                    }
                }
            }

            public void Line(int x0, int y0, int x1, int y1, Color32 c)
            {
                int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
                int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
                int err = dx + dy;
                for (int guard = 0; guard < 64; guard++)
                {
                    Px(x0, y0, c);
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err;
                    if (e2 >= dy) { err += dy; x0 += sx; }
                    if (e2 <= dx) { err += dx; y0 += sy; }
                }
            }

            public void Tri(int ax, int ay, int bx, int by, int cx, int cy, Color32 c)
            {
                int x0 = Mathf.Min(ax, Mathf.Min(bx, cx)), x1 = Mathf.Max(ax, Mathf.Max(bx, cx));
                int y0 = Mathf.Min(ay, Mathf.Min(by, cy)), y1 = Mathf.Max(ay, Mathf.Max(by, cy));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by);
                        float d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy);
                        float d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
                        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                        if (!(neg && pos)) Px(x, y, c);
                    }
                }
            }

            /// <summary>Dark one pixel outline around the painted shape, for readability on any ground.</summary>
            public void Outline()
            {
                Color32 ink = new Color32(20, 16, 18, 255);
                bool[] solid = new bool[Cell * Cell];
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                        solid[y * Cell + x] = Pixels[(_oy + y) * _w + _ox + x].a > 0;
                for (int y = 0; y < Cell; y++)
                {
                    for (int x = 0; x < Cell; x++)
                    {
                        if (solid[y * Cell + x]) continue;
                        bool edge = (x > 0 && solid[y * Cell + x - 1]) || (x < Cell - 1 && solid[y * Cell + x + 1]) ||
                                    (y > 0 && solid[(y - 1) * Cell + x]) || (y < Cell - 1 && solid[(y + 1) * Cell + x]);
                        if (edge) Pixels[(_oy + y) * _w + _ox + x] = ink;
                    }
                }
            }
        }
    }
}
