using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// IMGUI helpers: resolution independent scaling, a dark skin, bars and item icons. The design says
    /// the UI is not decided yet, so it is plain, functional and easy to replace.
    /// Item icons can be supplied as textures in Resources/HotW/ItemIcons named by item id (e.g. "12").
    /// </summary>
    public static class UI
    {
        public static float Scale = 1f;
        public static float Width, Height;
        public static GUIStyle Label, LabelSmall, LabelCenter, LabelCenterSmall, LabelBold, Title, Box, Button, Field, Window, Shadowed;

        static bool _ready;
        static Texture2D _white;
        static readonly Dictionary<ushort, Texture2D> _icons = new Dictionary<ushort, Texture2D>();
        static Texture2D _sun, _moon, _fullMoon;

        public static void Begin(float uiScale)
        {
            float auto = Mathf.Max(0.75f, Mathf.Min(UnityEngine.Screen.width / 1280f, UnityEngine.Screen.height / 720f));
            Scale = Mathf.Clamp(auto * uiScale, 0.5f, 4f);
            Width = UnityEngine.Screen.width / Scale;
            Height = UnityEngine.Screen.height / Scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Scale, Scale, 1f));
            if (!_ready) Build();
        }

        static Texture2D Solid(Color c)
        {
            Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            t.hideFlags = HideFlags.DontSave;
            return t;
        }

        static void Build()
        {
            _ready = true;
            _white = Solid(Color.white);
            Texture2D panel = Solid(new Color(0.08f, 0.075f, 0.085f, 0.92f));
            Texture2D button = Solid(new Color(0.22f, 0.2f, 0.24f, 1f));
            Texture2D buttonHover = Solid(new Color(0.32f, 0.28f, 0.34f, 1f));
            Texture2D buttonDown = Solid(new Color(0.42f, 0.32f, 0.2f, 1f));
            Texture2D field = Solid(new Color(0.03f, 0.03f, 0.04f, 1f));

            Label = new GUIStyle(GUI.skin.label);
            Label.fontSize = 14;
            Label.normal.textColor = new Color(0.9f, 0.88f, 0.84f);
            Label.wordWrap = true;
            Label.richText = true;
            Label.padding = new RectOffset(2, 2, 1, 1);
            LabelSmall = new GUIStyle(Label);
            LabelSmall.fontSize = 12;
            LabelSmall.padding = new RectOffset(1, 1, 0, 0);
            LabelCenter = new GUIStyle(Label);
            LabelCenter.alignment = TextAnchor.MiddleCenter;
            LabelCenterSmall = new GUIStyle(LabelCenter);
            LabelCenterSmall.fontSize = 11;
            LabelCenterSmall.wordWrap = false;
            LabelCenterSmall.padding = new RectOffset(0, 0, 0, 0);
            LabelBold = new GUIStyle(Label);
            LabelBold.fontStyle = FontStyle.Bold;
            Title = new GUIStyle(Label);
            Title.fontSize = 26;
            Title.fontStyle = FontStyle.Bold;
            Title.alignment = TextAnchor.MiddleCenter;
            Title.normal.textColor = new Color(0.92f, 0.78f, 0.5f);
            Shadowed = new GUIStyle(Label);
            Shadowed.wordWrap = false;
            Shadowed.alignment = TextAnchor.MiddleCenter;
            Shadowed.fontStyle = FontStyle.Bold;

            Box = new GUIStyle(GUI.skin.box);
            Box.normal.background = panel;
            Box.normal.textColor = Label.normal.textColor;
            Box.padding = new RectOffset(10, 10, 8, 8);
            Window = new GUIStyle(Box);

            Button = new GUIStyle(GUI.skin.button);
            Button.normal.background = button;
            Button.hover.background = buttonHover;
            Button.active.background = buttonDown;
            Button.focused.background = buttonHover;
            Button.normal.textColor = Button.hover.textColor = Button.active.textColor = Button.focused.textColor = new Color(0.95f, 0.9f, 0.8f);
            Button.fontSize = 14;
            Button.padding = new RectOffset(8, 8, 5, 5);
            Button.richText = true;

            Field = new GUIStyle(GUI.skin.textField);
            Field.normal.background = field;
            Field.focused.background = field;
            Field.hover.background = field;
            Field.normal.textColor = Field.focused.textColor = Field.hover.textColor = Color.white;
            Field.fontSize = 15;
            Field.padding = new RectOffset(6, 6, 5, 5);

            _sun = Disc(new Color(1f, 0.82f, 0.4f), new Color(0.75f, 0.72f, 0.65f), false);
            _moon = Disc(new Color(0.85f, 0.88f, 0.95f), new Color(0f, 0f, 0f, 0f), true);
            _fullMoon = Disc(new Color(0.95f, 0.96f, 1f), new Color(0.6f, 0.7f, 1f), false);
        }

        static Texture2D Disc(Color core, Color glow, bool crescent)
        {
            const int n = 48;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.DontSave;
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = new Color(0f, 0f, 0f, 0f);
                    if (r < 0.6f)
                    {
                        c = core;
                        if (crescent)
                        {
                            float ox = dx - 0.28f, oy = dy - 0.12f;
                            if (Mathf.Sqrt(ox * ox + oy * oy) < 0.52f) c = new Color(0f, 0f, 0f, 0f);
                        }
                    }
                    else if (glow.a > 0f && r < 1f)
                    {
                        float k = 1f - (r - 0.6f) / 0.4f;
                        c = new Color(glow.r, glow.g, glow.b, glow.a * k * k * 0.6f);
                    }
                    px[y * n + x] = c;
                }
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        public static Texture2D SunIcon { get { return _sun; } }
        public static Texture2D MoonIcon { get { return _moon; } }
        public static Texture2D FullMoonIcon { get { return _fullMoon; } }

        public static void Rect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        public static void Frame(Rect r, Color c, float t)
        {
            Rect(new Rect(r.x, r.y, r.width, t), c);
            Rect(new Rect(r.x, r.yMax - t, r.width, t), c);
            Rect(new Rect(r.x, r.y, t, r.height), c);
            Rect(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        public static void Bar(Rect r, float fraction, Color fill, string text)
        {
            Rect(r, new Color(0f, 0f, 0f, 0.75f));
            Rect(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(fraction), r.height - 2), fill);
            if (!string.IsNullOrEmpty(text)) ShadowLabel(r, text, Color.white, LabelCenter);
        }

        public static void ShadowLabel(Rect r, string text, Color color, GUIStyle style)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.85f);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        public static string Hex(Color c)
        {
            return ColorUtility.ToHtmlStringRGB(c);
        }

        public static string Colored(string text, Color c)
        {
            return "<color=#" + Hex(c) + ">" + text + "</color>";
        }

        /// <summary>Draws an item: its icon if one was supplied, otherwise a coloured tile with initials.</summary>
        public static void Item(Rect r, ItemStack s)
        {
            ItemDef d = s.Def;
            if (d == null) return;
            Texture2D icon;
            if (!_icons.TryGetValue(d.Id, out icon))
            {
                icon = Resources.Load<Texture2D>("HotW/ItemIcons/" + d.Id);
                _icons[d.Id] = icon;
            }
            if (icon != null)
            {
                GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), icon, ScaleMode.ScaleToFit);
            }
            else
            {
                Color c = TilePalette.FromHex(d.Color);
                Rect inner = new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10);
                Rect(inner, c * 0.55f + new Color(0, 0, 0, 0.45f));
                Frame(inner, c, 2f);
                ShadowLabel(inner, Initials(d.Name), Color.white, r.height < 40f ? LabelCenterSmall : LabelCenter);
            }
            if ((d.IsWeapon || d.IsGear) && r.height >= 40f)
                ShadowLabel(new Rect(r.x + 4, r.y + 2, r.width, 14), "T" + d.Tier, new Color(1f, 0.9f, 0.6f), LabelSmall);
            if (d.Weapon == WeaponType.Firearm && d.Ammo != AmmoType.None)
                ShadowLabel(new Rect(r.x, r.yMax - 17, r.width - 4, 16), s.Ammo.ToString(), Color.white, RightSmall);
            else if (d.Stackable && s.Count > 1)
                ShadowLabel(new Rect(r.x, r.yMax - 17, r.width - 4, 16), "x" + s.Count, Color.white, RightSmall);
        }

        static GUIStyle _rightSmall;
        static GUIStyle RightSmall
        {
            get
            {
                if (_rightSmall == null)
                {
                    _rightSmall = new GUIStyle(LabelSmall);
                    _rightSmall.alignment = TextAnchor.LowerRight;
                    _rightSmall.wordWrap = false;
                }
                return _rightSmall;
            }
        }

        static string Initials(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            string[] parts = name.Split(' ');
            if (parts.Length == 1) return name.Substring(0, Mathf.Min(2, name.Length));
            return (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpperInvariant();
        }

        /// <summary>Mouse position in scaled GUI coordinates (valid outside OnGUI too).</summary>
        public static Vector2 MouseGui
        {
            get
            {
                Vector3 m = Input.mousePosition;
                return new Vector2(m.x / Scale, (UnityEngine.Screen.height - m.y) / Scale);
            }
        }
    }
}
