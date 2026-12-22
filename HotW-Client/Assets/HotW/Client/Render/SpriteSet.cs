using System.Collections.Generic;
using UnityEngine;

namespace HotW.Client
{
    /// <summary>
    /// All the sprites and animation timings for one kind of entity. Drop a sprite sheet into
    /// Assets/HotW/Art/Sheets and one of these is created automatically (see SpriteSheetImporter), or make
    /// one by hand with Assets > Create > HotW > Sprite Set and place it in a Resources/HotW/SpriteSets folder.
    ///
    /// Every action has 2 sprites. Directional sets (players) hold 8 sprites per action in the order
    /// Down 1, Down 2, Up 1, Up 2, Left 1, Left 2, Right 1, Right 2 ("Down" faces the camera).
    /// Other sets hold 2 sprites per action.
    ///
    /// Player sets can have a clothing mask (a PNG with the same layout, "name_mask.png"): red pixels are
    /// clothing, which armour tints; one green pixel per cell sits just above the top centre of the head,
    /// where hats are drawn. Hat sets ("hat_melee_3" etc.) hold 4 Stand sprites: Down, Up, Left, Right.
    ///
    /// A player set with white clothing comes with a second set of the same layout, "name_unarmoured", drawn
    /// while no armour is worn (see SpriteLibrary.Unarmoured). Armour then dyes the white clothing instead of
    /// shifting its hue. Hats and the mask always come from the main set.
    /// </summary>
    [CreateAssetMenu(menuName = "HotW/Sprite Set", fileName = "NewSpriteSet")]
    public sealed class SpriteSet : ScriptableObject
    {
        public const int RowStand = 0, RowWalk = 1, RowFirearm = 2, RowMelee = 3, RowOrb = 4, RowDash = 5, RowCast = 6;
        public const int RowCount = 7;
        public const int DirDown = 0, DirUp = 1, DirLeft = 2, DirRight = 3;
        public static readonly string[] RowNames = { "Stand", "Walk", "Firearm", "Melee", "Orb", "Dash", "Cast" };

        [Tooltip("Entity sprite key (see EntityTypes), optionally followed by _<faction id>, e.g. player_2 or guard_1.")]
        public string Key = "";
        [Tooltip("Players have a sprite for each facing direction relative to the camera.")]
        public bool Directional;
        [Tooltip("Non-directional sets only: mirror the sprites when the entity faces the left side of the screen (draw them facing right).")]
        public bool FlipToFace = true;

        [Header("Size")]
        [Tooltip("Height in tiles of one frame (multiplied by the entity type's own scale).")]
        public float Scale = 1f;

        [Header("Standing")]
        [Tooltip("Seconds each standing sprite is shown. Halved (twice as fast) below 50% health.")]
        public float StandFrameTime = 0.55f;
        [Tooltip("How much faster standing alternates below 50% health (fast heart rate).")]
        public float LowHealthSpeedup = 2f;

        [Header("Walking")]
        [Tooltip("Tiles walked per walking sprite: faster movement alternates faster.")]
        public float WalkStride = 0.5f;

        [Header("Firearm")]
        [Tooltip("Seconds the shot sprite is shown after firing.")]
        public float ShotTime = 0.1f;
        [Tooltip("Seconds the aim sprite is shown after the shot before returning to idle (aiming with right click keeps it).")]
        public float AimAfterShotTime = 0.25f;

        [Header("Melee")]
        [Tooltip("Portion of the weapon cooldown spent on the ready sprite before the swing sprite.")]
        public float ReadyPortion = 0.15f;
        [Tooltip("Portion of the weapon cooldown the swing sprite is shown.")]
        public float SwingPortion = 0.55f;
        [Tooltip("Seconds the first sprite shows at the start of a dash (the second shows for the rest of it).")]
        public float DashStartTime = 0.06f;

        [Header("Orb")]
        [Tooltip("Seconds the ready sprite shows before the shoot sprite when firing a bolt.")]
        public float BoltReadyTime = 0.05f;
        [Tooltip("Seconds the shoot sprite shows after a bolt.")]
        public float BoltShootTime = 0.15f;
        [Tooltip("Seconds the shoot sprite shows after a charged cast is released.")]
        public float ReleaseTime = 0.3f;

        [Header("Sprites (2 per action, or 8 for directional sets)")]
        public Sprite[] Stand = new Sprite[0];
        public Sprite[] Walk = new Sprite[0];
        public Sprite[] Firearm = new Sprite[0];
        public Sprite[] Melee = new Sprite[0];
        public Sprite[] Orb = new Sprite[0];
        [Tooltip("Optional. Empty = the dash uses the melee sprites, as the design describes.")]
        public Sprite[] Dash = new Sprite[0];
        [Tooltip("Optional. Empty = charged casts use the orb sprites, as the design describes.")]
        public Sprite[] Cast = new Sprite[0];

        [Header("Equipment (players)")]
        [Tooltip("Clothing mask with the same layout as the sheet: red = clothing (armour shifts its hue), a green pixel above each head = where hats sit. Set by the importer from name_mask.png.")]
        public Texture2D Mask;
        [Tooltip("Top centre of the head in each cell, in tiles from the sprite pivot, in sheet order (top row first). Filled in from the mask's green pixels.")]
        public Vector2[] HeadAnchors = new Vector2[0];
        [Tooltip("Cells per row in HeadAnchors (8 for directional sheets, 2 otherwise).")]
        public int AnchorColumns;

        /// <summary>Head height used when a set has no anchors (the placeholder head top, in tiles).</summary>
        public const float DefaultHeadHeight = 0.84f;

        [System.NonSerialized] Dictionary<Sprite, int> _cellOf;

        void OnEnable()
        {
            _cellOf = null;
        }

        void OnValidate()
        {
            _cellOf = null;
        }

        /// <summary>Where a hat sits on this sprite (local units from the pivot).</summary>
        public Vector2 HeadAnchor(Sprite s)
        {
            return HeadAnchorAt(CellOf(s));
        }

        /// <summary>Where a hat sits on the sprite in a cell (see CellOf); the default head height if unknown.</summary>
        public Vector2 HeadAnchorAt(int cell)
        {
            if (cell >= 0 && HeadAnchors != null && cell < HeadAnchors.Length) return HeadAnchors[cell];
            return new Vector2(0f, DefaultHeadHeight);
        }

        /// <summary>
        /// The cell of the sheet a sprite of this set came from (row * columns + column, top row first), or -1.
        /// Sheets with the same layout share cell numbers, so an unarmoured sheet can use its main sheet's anchors.
        /// </summary>
        public int CellOf(Sprite s)
        {
            if (s == null) return -1;
            if (_cellOf == null) IndexCells();
            int cell;
            return _cellOf.TryGetValue(s, out cell) ? cell : -1;
        }

        /// <summary>
        /// Head anchors from a mask's green pixels (pixels bottom row first, as Texture2D gives them; cells are
        /// sliced evenly, rows top to bottom). Several green pixels in a cell are averaged, so a 6 pixel wide
        /// head can be marked with its 2 middle pixels. Units: tiles from the pivot (bottom centre, 1 pixel up).
        /// </summary>
        public static Vector2[] AnchorsFromMask(Color32[] px, int width, int height, int cols, int rows)
        {
            int cw = Mathf.Max(1, width / cols), ch = Mathf.Max(1, height / rows);
            Vector2[] anchors = new Vector2[cols * rows];
            for (int row = 0; row < rows; row++)
            {
                int y0 = height - (row + 1) * ch;
                for (int col = 0; col < cols; col++)
                {
                    float su = 0f, sv = 0f;
                    int n = 0;
                    for (int y = y0; y < y0 + ch; y++)
                    {
                        for (int x = col * cw; x < (col + 1) * cw; x++)
                        {
                            Color32 c = px[y * width + x];
                            if (c.g <= 127 || c.r >= 128) continue;
                            su += x - col * cw + 0.5f;
                            sv += y - y0;
                            n++;
                        }
                    }
                    anchors[row * cols + col] = n == 0
                        ? new Vector2(0f, DefaultHeadHeight)
                        : new Vector2((su / n - cw * 0.5f) / ch, (sv / n - 1f) / ch);
                }
            }
            return anchors;
        }

        void IndexCells()
        {
            _cellOf = new Dictionary<Sprite, int>();
            int cols = AnchorColumns > 0 ? AnchorColumns : (Directional ? 8 : 2);
            for (int row = 0; row < RowCount; row++)
            {
                Sprite[] a = GetRow(row);
                if (a == null) continue;
                for (int col = 0; col < a.Length && col < cols; col++)
                    if (a[col] != null && !_cellOf.ContainsKey(a[col])) _cellOf[a[col]] = row * cols + col;
            }
        }

        public Sprite[] GetRow(int row)
        {
            switch (row)
            {
                case RowStand: return Stand;
                case RowWalk: return Walk;
                case RowFirearm: return Firearm;
                case RowMelee: return Melee;
                case RowOrb: return Orb;
                case RowDash: return Dash;
                case RowCast: return Cast;
                default: return Stand;
            }
        }

        public void SetRow(int row, Sprite[] sprites)
        {
            switch (row)
            {
                case RowStand: Stand = sprites; break;
                case RowWalk: Walk = sprites; break;
                case RowFirearm: Firearm = sprites; break;
                case RowMelee: Melee = sprites; break;
                case RowOrb: Orb = sprites; break;
                case RowDash: Dash = sprites; break;
                case RowCast: Cast = sprites; break;
            }
        }

        static bool Usable(Sprite[] a)
        {
            if (a == null || a.Length == 0) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != null) return true;
            return false;
        }

        /// <summary>The sprite for an action row, facing direction (0..3) and frame (0 or 1), with fallbacks.</summary>
        public Sprite Get(int row, int dir, int frame)
        {
            Sprite[] a = GetRow(row);
            if (!Usable(a))
            {
                if (row == RowDash) a = Melee;
                else if (row == RowCast) a = Orb;
                if (!Usable(a)) a = row == RowWalk || row == RowStand ? Stand : Stand;
                if (!Usable(a)) a = Walk;
                if (!Usable(a)) return null;
            }
            int idx = frame & 1;
            if (Directional && a.Length >= 8) idx = dir * 2 + idx;
            if (idx >= a.Length) idx = a.Length - 1;
            Sprite s = a[idx];
            if (s == null)
            {
                // Missing frame: try the other frame of the same direction, then anything.
                int alt = idx ^ 1;
                if (alt < a.Length) s = a[alt];
                for (int i = 0; s == null && i < a.Length; i++) s = a[i];
            }
            return s;
        }
    }
}
