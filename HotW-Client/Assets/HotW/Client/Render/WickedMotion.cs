using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    // V15 atlas from Models/The Wicked/Player/motion.cjs. The six poses are sampled
    // from game time, so a slower display skips poses without delaying a hit.
    static class WickedMotion
    {
        const int Cell = 84, Across = 24, Rows = 14, Foot = 14;
        public const int Pistol = 3, Smg = 4, Rifle = 5;
        const int Walk = 0, Blade = 1, Axe = 2, Bolt = 6, Charge = 7, Release = 8, Dash = 9, Whip = 10, Idle = 11, Stand = 12, Channel = 13;
        static Sprite[] _poses;
        static byte[] _anchors, _palms;
        static bool _loaded;

        static void Load()
        {
            _loaded = true;
            TextAsset image = Resources.Load<TextAsset>("HotW/Motion/wicked");
            TextAsset anchors = Resources.Load<TextAsset>("HotW/Motion/anchors");
            if (image == null || anchors == null) return;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            _anchors = anchors.bytes;
            TextAsset palms = Resources.Load<TextAsset>("HotW/Motion/palms");
            if (palms != null) _palms = palms.bytes;
            if (!tex.LoadImage(image.bytes) || tex.width != Across * Cell || tex.height != Rows * Cell ||
                _anchors.Length != Rows * Across * 2)
            {
                Object.Destroy(tex);
                Debug.LogWarning("Bad Wicked motion atlas. Using base poses.");
                return;
            }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            _poses = new Sprite[Rows * Across];
            for (int i = 0; i < _poses.Length; i++)
            {
                Rect rect = new Rect((i % Across) * Cell, (Rows - 1 - i / Across) * Cell, Cell, Cell);
                _poses[i] = Sprite.Create(tex, rect, new Vector2(0.5f, (float)Foot / Cell), 64, 0, SpriteMeshType.FullRect);
            }
        }

        // Each quadrant holds the full action timeline at one phase of a stride.
        // Make sprites only when used. Hats follow the exact same combination.
        const int Height = 96, TravelFoot = 20, TravelRows = 12, Page = TravelRows * Across;
        static Texture2D _travel;
        static byte[] _travelHats;
        static Sprite[] _steps;
        static bool _triedTravel;

        static Sprite Moving(int index, int step, ref Vector2 head)
        {
            if (!_triedTravel)
            {
                _triedTravel = true;
                TextAsset map = Resources.Load<TextAsset>("HotW/Motion/travel");
                TextAsset hats = Resources.Load<TextAsset>("HotW/Motion/travel-hats");
                if (map == null || hats == null) return null;
                _travelHats = hats.bytes;
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (_travelHats.Length != Page * 8 || !tex.LoadImage(map.bytes)
                    || tex.width != 2 * Across * Cell || tex.height != 2 * TravelRows * Height)
                {
                    Object.Destroy(tex);
                    return null;
                }
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.Apply(false, true);
                _travel = tex;
                _steps = new Sprite[Page * 4];
            }
            if (_steps == null) return null;
            int id = step * Page + index;
            if (_steps[id] == null)
            {
                int x = (step % 2 * Across + index % Across) * Cell;
                int y = ((2 - step / 2) * TravelRows - 1 - index / Across) * Height;
                _steps[id] = Sprite.Create(_travel, new Rect(x, y, Cell, Height),
                    new Vector2(.5f, (float)TravelFoot / Height), 64, 0, SpriteMeshType.FullRect);
            }
            head = new Vector2((_travelHats[id * 2] + .5f - Cell / 2) / 64f,
                (Height - 1 - _travelHats[id * 2 + 1] - TravelFoot) / 64f);
            return _steps[id];
        }

        public static int Firearm(ushort id)
        {
            WeaponMotion motion = Items.MotionFor(id);
            return motion == WeaponMotion.Smg ? Smg : motion == WeaponMotion.Rifle ? Rifle : Pistol;
        }

        static int Key(double t, double a, double b, double c, double d, double e)
        {
            return t < a ? 0 : t < b ? 1 : t < c ? 2 : t < d ? 3 : t < e ? 4 : 5;
        }

        public static bool Palm(int pose, int hand, out Vector2 position)
        {
            int k = pose * 4 + hand * 2;
            position = Vector2.zero;
            if (_palms == null || k < 0 || k + 1 >= _palms.Length) return false;
            position = new Vector2(_palms[k] - Cell / 2f, Cell - Foot - _palms[k + 1]);
            return true;
        }

        static int WalkFrame(ClientEntity e, SpriteSet set)
        {
            return Mathf.FloorToInt(e.Walked * 3f / Mathf.Max(.05f, set.WalkStride)) % 6;
        }

        // Six poses per direction. Travel rows use the same foot pivot and stride
        // as the original Wicked atlas. Load each sheet only on first use.
        sealed class ActionSheet
        {
            readonly string _key;
            readonly int _rows;
            Texture2D _texture;
            Sprite[] _frames;

            public ActionSheet(string key, int rows) { _key = key; _rows = rows; }

            public Sprite Get(int row, int direction, int frame)
            {
                if (_frames == null)
                {
                    _frames = new Sprite[_rows * Across];
                    TextAsset data = Resources.Load<TextAsset>("HotW/Motion/" + _key);
                    if (data == null) return null;
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!tex.LoadImage(data.bytes) || tex.width != Across * Cell || tex.height != _rows * Height)
                    {
                        Object.Destroy(tex);
                        return null;
                    }
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.Apply(false, true);
                    _texture = tex;
                }
                if (_texture == null) return null;
                int col = direction * 6 + frame, index = row * Across + col;
                if (_frames[index] == null)
                    _frames[index] = Sprite.Create(_texture, new Rect(col * Cell, (_rows - 1 - row) * Height, Cell, Height),
                        new Vector2(.5f, (float)TravelFoot / Height), 64, 0, SpriteMeshType.FullRect);
                return _frames[index];
            }
        }

        static readonly ActionSheet Reloads = new ActionSheet("reload", 15);
        static readonly ActionSheet Swipes = new ActionSheet("swipes", 21);

        static int Gait(ClientEntity e, SpriteSet set)
        {
            if (!EntityAnim.Has(e.Anim, EntityAnim.Moving)) return 0;
            int step = WalkFrame(e, set);
            return 1 + (step > 3 ? 6 - step : step);
        }

        public static Sprite Sample(ClientEntity e, CharacterAnimator.Pose p, SpriteSet set, double now,
            double raisedAt, ref double nextIdle, ref Vector2 head, out int palmPose)
        {
            e.GlanceProgress = 0f;
            palmPose = -1;
            if (e.ReloadDuration > 0 && now < e.ReloadStart + e.ReloadDuration && !e.Stunned && !e.Dying)
            {
                nextIdle = 0;
                return Reloads.Get(Gait(e, set) * 3 + Firearm(e.WeaponId) - Pistol, p.Direction,
                    Key((now - e.ReloadStart) / e.ReloadDuration, .12, .28, .53, .69, .87));
            }
            int clip, frame;
            // Wait for an uninterrupted rest. Stagger nearby players without touching
            // gameplay randomness, and cancel the glance on the first active frame.
            if (p.Row != SpriteSet.RowStand || e.Stunned || e.Dying || EntityAnim.Has(e.Anim, EntityAnim.Moving))
                nextIdle = 0;
            switch (p.Row)
            {
                case SpriteSet.RowStand:
                    if (e.Stunned || e.Dying) return null;
                    if (nextIdle == 0) nextIdle = now + 7 + (e.Id % 6);
                    double rest = now - nextIdle;
                    const double glanceSeconds = 1.38;
                    if (rest >= 0 && rest < glanceSeconds)
                    {
                        e.GlanceProgress = (float)(rest / glanceSeconds);
                        clip = Idle;
                        frame = Key(rest, .24, .37, .53, .95, 1.14);
                    }
                    else
                    {
                        if (rest >= glanceSeconds) nextIdle = now + 12 + (e.Id + (int)now) % 9;
                        clip = Stand;
                        float period = set.StandFrameTime / (e.HpFraction < .5f ? Mathf.Max(1f, set.LowHealthSpeedup) : 1f);
                        frame = (int)((now + (e.Id % 7) * .13) * 3 / Mathf.Max(.05f, period)) % 6;
                    }
                    break;
                case SpriteSet.RowWalk:
                    clip = Walk;
                    frame = WalkFrame(e, set);
                    break;
                case SpriteSet.RowFirearm:
                    clip = Firearm(e.WeaponId);
                    double shot = (now - e.ShotAt) / (clip == Smg ? 0.115 : clip == Rifle ? 0.31 : 0.23);
                    frame = shot < .18 ? 1 : shot < .4 ? 2 : shot < .59 ? 3 : shot < .78 ? 4 : shot < 1 ? 5 : 0;
                    break;
                case SpriteSet.RowMelee:
                    if (now - e.WhipAt < 0.28)
                    {
                        clip = Whip;
                        frame = Key(now - e.WhipAt, .04, .09, .12, .16, .21);
                    }
                    else
                    {
                        clip = Items.MotionFor(e.WeaponId) == WeaponMotion.Axe ? Axe : Blade;
                        double sweep = (now - e.SwingAt) / MeleeSim.SwingDuration(e.Cooldown);
                        // Stay on the crossed side until the return cut. A released
                        // button restores the normal right-hand guard.
                        frame = sweep >= 1.55 ? (e.ReturnReady ? 5 : 0) : Key(sweep, .14, .36, .57, .85, 1.19);
                        // Plant the edge at the centre of the cut, hang, then wrench it back out.
                        if (clip == Axe && e.Chopping)
                        {
                            frame = Key(sweep,.14,.40,.62,.84,1.13);
                            return Swipes.Get(12 + 2 * Gait(e,set),p.Direction,frame);
                        }
                        if (e.Backhand && sweep < 1.55)
                            return Swipes.Get(2 * Gait(e, set) + (clip == Axe ? 1 : 0), p.Direction, frame);
                    }
                    break;
                case SpriteSet.RowOrb:
                    clip = Bolt;
                    double bolt = now - e.BoltAt;
                    frame = bolt >= set.BoltReadyTime + set.BoltShootTime ? 0 : Key(bolt, .026, .05, .097, .132, .17);
                    break;
                case SpriteSet.RowCast:
                    double elapsed = now - raisedAt;
                    if (p.Frame != 0)
                    {
                        clip = Release;
                        frame = Key(now - e.ReleaseAt, .032, .074, .13, .18, .23);
                    }
                    else
                    {
                        clip = elapsed < .40 ? Charge : Channel;
                        frame = clip == Charge ? Key(elapsed, .07, .15, .21, .27, .34)
                            : (int)((elapsed - .40) / .13) % 6;
                        if (clip == Channel || frame >= 3)
                            palmPose = (clip == Channel ? Across : 0) + p.Direction * 6 + frame;
                    }
                    break;
                case SpriteSet.RowDash:
                    return Swipes.Get(10, p.Direction, Key((now - e.DashAt) / Balance.DashDuration,
                        .12, .29, .46, .63, .79));
                default: return null;
            }
            if (!_loaded) Load();
            if (_poses == null) return null;
            int index = clip * Across + p.Direction * 6 + frame;
            if (clip < TravelRows && clip != Walk && clip != Dash && clip != Idle && EntityAnim.Has(e.Anim, EntityAnim.Moving))
            {
                int step = WalkFrame(e, set);
                if (step > 3) step = 6 - step;
                Sprite moving = Moving(index, step, ref head);
                if (moving != null) return moving;
            }
            head = new Vector2((_anchors[index * 2] + 0.5f - Cell / 2) / 64f,
                (Cell - 1 - _anchors[index * 2 + 1] - Foot) / 64f);
            return _poses[index];
        }
    }
}
