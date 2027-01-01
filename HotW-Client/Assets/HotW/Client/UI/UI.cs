using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Shared IMGUI scale, type and controls. StatusPanel owns the in-world HUD.
    /// Item icons can be supplied as textures in Resources/HotW/ItemIcons named by item id (e.g. "12").
    /// </summary>
    public static class UI
    {
        public static float Scale = 1f;
        // Scale is in raster pixels during repaint. ScreenScale always maps input and world positions.
        public static float ScreenScale = 1f;
        public static float Width, Height;
        public static GUIStyle Label, LabelSmall, LabelCenter, LabelCenterSmall, LabelBold, Title, Box, Button, Field, Window, Shadowed;

        // Unity 5.4 recalculates the event mouse from the physical display when
        // entering a layout area or scroll view. Preserve its position in the
        // smaller render target and convert it back inside the current group.
        internal static Vector2 RasterPointer;
        static GUIStyle _buttonIdle, _buttonHot, _toggleIdle, _toggleHot;
        static readonly GUIContent _caption = new GUIContent();

        static GUIStyle HoverStyle(GUIStyle source, bool hot)
        {
            var style = new GUIStyle(source);
            style.normal = style.hover = hot ? source.hover : source.normal;
            style.onNormal = style.onHover = hot ? source.onHover : source.onNormal;
            return style;
        }

        static GUIStyle MenuStyle(Rect rect, GUIStyle source, GUIStyle idle, GUIStyle hot)
        {
            // Only the reduced repaint needs help. Keep native clicks, focus,
            // held state and keyboard input on the original IMGUI controls.
            if (Scale == ScreenScale || Event.current.type != EventType.Repaint) return source;
            return GUI.enabled && rect.Contains(GUIUtility.ScreenToGUIPoint(RasterPointer)) ? hot : idle;
        }

        public static bool MenuButton(string text, params GUILayoutOption[] options)
        {
            _caption.text = text;
            Rect rect = GUILayoutUtility.GetRect(_caption, Button, options);
            return MenuButton(rect, text);
        }

        public static bool MenuButton(Rect rect, string text)
        {
            return GUI.Button(rect, text, MenuStyle(rect, Button, _buttonIdle, _buttonHot));
        }

        // The illustrated HUD paints its own states but keeps native press, drag-off and release.
        public static bool MenuButton(Rect rect)
        {
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        public static bool MenuToggle(bool value, string text)
        {
            _caption.text = text;
            Rect rect = GUILayoutUtility.GetRect(_caption, GUI.skin.toggle);
            return GUI.Toggle(rect, value, text, MenuStyle(rect, GUI.skin.toggle, _toggleIdle, _toggleHot));
        }

        static bool _ready;
        static Texture2D _white;
        static readonly Dictionary<ushort, Texture2D> _icons = new Dictionary<ushort, Texture2D>();
        static Texture2D _sun, _moon, _fullMoon;

        public static void Begin(float uiScale)
        {
            float auto = Mathf.Max(0.75f, Mathf.Min(UnityEngine.Screen.width / 1280f, UnityEngine.Screen.height / 720f));
            Scale = Mathf.Clamp(auto * uiScale, 0.5f, 4f);
            ScreenScale = Scale;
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

            Font serif = Resources.Load<Font>("HotW/Hud/PTSerif-Regular");
            Italic = Resources.Load<Font>("HotW/Hud/PTSerif-Italic");
            Font bold = Resources.Load<Font>("HotW/Hud/PTSerif-Bold");
            Font display = Resources.Load<Font>("HotW/Hud/Creepster-Regular");
            GUI.skin.font = serif;
            Label = new GUIStyle(GUI.skin.label);
            Label.font = serif;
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
            LabelBold.font = bold;
            LabelBold.fontStyle = FontStyle.Normal;
            Title = new GUIStyle(Label);
            Title.fontSize = 26;
            Title.font = display;
            Title.fontStyle = FontStyle.Normal;
            Title.alignment = TextAnchor.MiddleCenter;
            Title.normal.textColor = new Color(0.92f, 0.78f, 0.5f);
            Shadowed = new GUIStyle(Label);
            Shadowed.wordWrap = false;
            Shadowed.alignment = TextAnchor.MiddleCenter;
            Shadowed.font = bold;
            Shadowed.fontStyle = FontStyle.Normal;

            Box = new GUIStyle(GUI.skin.box);
            Box.font = serif;
            Box.normal.background = panel;
            Box.normal.textColor = Label.normal.textColor;
            Box.padding = new RectOffset(10, 10, 8, 8);
            Window = new GUIStyle(Box);

            Button = new GUIStyle(GUI.skin.button);
            Button.font = serif;
            Button.normal.background = button;
            Button.hover.background = buttonHover;
            Button.active.background = buttonDown;
            Button.focused.background = buttonHover;
            Button.normal.textColor = Button.hover.textColor = Button.active.textColor = Button.focused.textColor = new Color(0.95f, 0.9f, 0.8f);
            Button.fontSize = 14;
            Button.padding = new RectOffset(8, 8, 5, 5);
            Button.richText = true;

            _buttonIdle = HoverStyle(Button, false);
            _buttonHot = HoverStyle(Button, true);
            _toggleIdle = HoverStyle(GUI.skin.toggle, false);
            _toggleHot = HoverStyle(GUI.skin.toggle, true);

            Field = new GUIStyle(GUI.skin.textField);
            Field.font = serif;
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

        // Labels painted only during Repaint must not allocate IMGUI control
        // IDs. Otherwise chat gets a different ID when handling keyboard events.
        static readonly GUIContent _paintText = new GUIContent();
        static void PaintText(Rect rect, string text, GUIStyle style)
        {
            _paintText.text = text;
            style.Draw(rect, _paintText, false, false, false, false);
        }

        public static void ShadowLabel(Rect r, string text, Color color, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.85f);
            PaintText(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, style);
            style.normal.textColor = color;
            PaintText(r, text, style);
            style.normal.textColor = old;
        }

        // Request PT Serif at the actual display size and align to physical pixels.
        // Resampling a small glyph through the UI scale blurs the thin serifs.
        internal static Font Italic;
        static GUIStyle _type;
        public static void PixelLabel(Rect box, string text, Color color, float size, TextAnchor align = TextAnchor.MiddleCenter,
                  bool display = false, bool bold = false, bool outline = false, bool italic = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            if (_type == null) _type = new GUIStyle(LabelCenterSmall);
            _type.richText = false;
            _type.font = display ? Title.font : bold ? LabelBold.font : italic && Italic != null ? Italic : Label.font;
            _type.alignment = align;
            float s = Scale;
            // Preserve a full stroke on small serifs at the reduced raster size.
            float pixels = size * s;
            _type.fontSize = Mathf.Max(8, Scale < ScreenScale && pixels < 13f
                ? Mathf.CeilToInt(pixels) : Mathf.RoundToInt(pixels));
            Rect px = new Rect(Mathf.Round(box.x * s), Mathf.Round(box.y * s), Mathf.Round(box.width * s), Mathf.Round(box.height * s));
            if (text.Length > 3)
            {
                float w = _type.CalcSize(new GUIContent(text)).x;
                if (w > px.width) _type.fontSize = Mathf.Max(8, Mathf.FloorToInt(_type.fontSize * px.width / w));
            }
            Matrix4x4 old = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                if (outline)
                {
                    // One raster pixel around the glyphs even at reduced HUD resolution.
                    float edge = Mathf.Max(1, Mathf.Round(_type.fontSize / 16f));
                    _type.normal.textColor = Color.black;
                    for (int y = -1; y <= 1; y++)
                        for (int x = -1; x <= 1; x++)
                            if (x != 0 || y != 0)
                                PaintText(new Rect(px.x + x * edge, px.y + y * edge, px.width, px.height), text, _type);
                    _type.normal.textColor = color;
                    PaintText(px, text, _type);
                }
                else ReliefLabel(px, text, color, bold);
            }
            finally { GUI.matrix = old; }
        }

        // A one-pixel shaded edge keeps fine serifs intact. Reserve the second
        // highlight pass for lettering large enough to read the change in light.
        static void ReliefLabel(Rect px, string text, Color ink, bool bold)
        {
            bool raised = bold && _type.fontSize >= 13;
            float step = Mathf.Max(1, Mathf.Round(_type.fontSize / 18f));
            Rect shadow = px;
            shadow.x += step;
            shadow.y += raised ? step * 2 : step;
            _type.normal.textColor = new Color(.014f, .004f, .007f, .97f);
            PaintText(shadow, text, _type);
            if (_type.fontSize >= 11)
            {
                shadow.x = px.x;
                shadow.y = px.y + step;
                _type.normal.textColor = new Color(ink.r * .23f, ink.g * .16f, ink.b * .12f, .98f);
                PaintText(shadow, text, _type);
            }
            if (!raised)
            {
                _type.normal.textColor = ink;
                PaintText(px, text, _type);
                return;
            }
            // Shade the lower strokes without double-printing the top serifs.
            float split = Mathf.Round(px.height * .5f);
            _type.normal.textColor = ink;
            GUI.BeginClip(new Rect(px.x, px.y, px.width, split));
            PaintText(new Rect(0, 0, px.width, px.height), text, _type);
            GUI.EndClip();
            _type.normal.textColor = new Color(ink.r * .94f, ink.g * .91f, ink.b * .87f, ink.a);
            GUI.BeginClip(new Rect(px.x, px.y + split, px.width, px.height - split));
            PaintText(new Rect(0, -split, px.width, px.height), text, _type);
            GUI.EndClip();
        }

        public static string Hex(Color c)
        {
            return ColorUtility.ToHtmlStringRGB(c);
        }

        public static string Colored(string text, Color c)
        {
            return "<color=#" + Hex(c) + ">" + text + "</color>";
        }

        /// <summary>Draws an item: its icon if one was supplied, otherwise the red question mark.</summary>
        public static void Item(Rect r, ItemStack s)
        {
            ItemDef d = s.Def;
            if (d == null) return;
            float unit = r.width / 49f;
            Texture2D icon;
            if (!_icons.TryGetValue(d.Id, out icon))
            {
                icon = Resources.Load<Texture2D>("HotW/ItemIcons/" + d.Id) ?? Resources.Load<Texture2D>("HotW/Hud/Unknown");
                _icons[d.Id] = icon;
            }
            if (icon != null)
            {
                GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), icon, ScaleMode.ScaleToFit);
            }

            if (d.IsWeapon || d.IsGear)
                PixelLabel(new Rect(r.x + 5 * unit, r.y + 2 * unit, r.width - 10 * unit, 14 * unit),
                    "T" + d.Tier, new Color(1f, .94f, .7f), 11f * unit, TextAnchor.MiddleLeft, bold: true, outline: true);
            string count = null;
            if (d.Weapon == WeaponType.Firearm && d.Ammo != AmmoType.None)
                count = s.Ammo + "/" + d.AmmoCapacity;
            else if (d.Stackable && s.Count > 1) count = "x" + s.Count;
            if (count != null)
                PixelLabel(new Rect(r.x + 13 * unit, r.yMax - 18 * unit, r.width - 18 * unit, 15 * unit),
                    count, Color.white, 11f * unit, TextAnchor.MiddleRight);
        }


        /// <summary>Mouse position in scaled GUI coordinates (valid outside OnGUI too).</summary>
        public static Vector2 MouseGui
        {
            get
            {
                Vector3 m = Input.mousePosition;
                return new Vector2(m.x / ScreenScale, (UnityEngine.Screen.height - m.y) / ScreenScale);
            }
        }
    }
}
