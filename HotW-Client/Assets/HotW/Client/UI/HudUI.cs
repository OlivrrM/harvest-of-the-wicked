using System.Text;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// In-game interface. Following the design's Doom idea, a status panel fills the bottom of the screen
    /// and the world renders above it. Debug values are shown on screen as the design asks (F3 for more).
    /// </summary>
    public sealed class HudUI
    {
        public const float PanelHeight = 140f;
        const float Slot = 48f;
        const float SmallSlot = 30f;

        readonly GameClient _g;
        public bool ChatOpen;
        string _chatText = "";
        /// <summary>Chat focus steps: 1 = focus the field, 2+ = put the caret after the text once focused.</summary>
        int _chatFocusStep;
        /// <summary>The '/' that opened the chat arrives again as a character event; it must not be typed twice.</summary>
        bool _swallowSlash;
        int _dragFrom = -1;
        int _hoverSlot = -1;
        Rect _dialogRect, _menuRect, _helpRect, _bagsRect, _chatRect;
        /// <summary>Chat lines scrolled back from the newest (0 = showing the newest).</summary>
        int _chatScroll;
        int _chatSeen;
        float _chatScrollAt;
        const int ChatScrollStep = 3;
        const float ChatScrollHold = 8f;
        float _fps, _fpsTimer;
        int _frames;

        public HudUI(GameClient g)
        {
            _g = g;
        }

        public float PanelFraction
        {
            get { return Mathf.Clamp01(PanelHeight * UI.Scale / Mathf.Max(1f, Screen.height)); }
        }

        public bool PointerOverUi()
        {
            Vector2 m = UI.MouseGui;
            if (m.y > UI.Height - PanelHeight) return true;
            if (_dragFrom >= 0) return true;
            if (_g.Dialog != null && _dialogRect.Contains(m)) return true;
            if (_g.ShowMenu && _menuRect.Contains(m)) return true;
            if (_g.ShowHelp && _helpRect.Contains(m)) return true;
            if (V != null && V.ShowAllBags && _bagsRect.Contains(m)) return true;
            return false;
        }

        /// <summary>The mouse is over the chat lines: the wheel scrolls them instead of zooming (clicks still go to the game).</summary>
        public bool PointerOverChat()
        {
            return _chatRect.height > 0f && _chatRect.Contains(UI.MouseGui);
        }

        WorldView V { get { return _g.View; } }

        // ------------------------------------------------------------------ main

        public void Draw()
        {
            if (V == null) return;
            _frames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.5f)
            {
                _fps = _frames / _fpsTimer;
                _frames = 0;
                _fpsTimer = 0f;
            }

            Labels();
            Popups();
            Notices();
            Prompts();
            CastBar();
            Chat();
            Panel();
            if (_g.Dialog != null) DialogWindow();
            if (_g.ShowHelp) Help();
            if (_g.ShowMenu) Menu();
            DragGhost();
            SmallDebug();
        }

        float GameBottom { get { return UI.Height - PanelHeight; } }

        Vector2 ToGui(Vector3 world, out bool visible)
        {
            Vector3 sp = _g.Cam.WorldToScreenPoint(world);
            visible = sp.z > 0f;
            return new Vector2(sp.x / UI.Scale, (Screen.height - sp.y) / UI.Scale);
        }

        Color NameColor(ClientEntity e)
        {
            ClientWorld w = V.World;
            if (e.IsLocal || e.Faction == w.MyFaction) return new Color(0.55f, 1f, 0.55f);
            if (e.IsLootBag || e.Faction == FactionId.None) return new Color(0.9f, 0.9f, 0.9f);
            if (Factions.IsHostile(e.Faction, w.MyFaction, w.Rep)) return new Color(1f, 0.45f, 0.4f);
            return new Color(1f, 0.9f, 0.45f);
        }

        void Labels()
        {
            ClientWorld w = V.World;
            foreach (ClientEntity e in w.Entities.Values)
            {
                if (e.Dying || !V.Light.IsVisible(e.X, e.Z)) continue;
                if (e.IsLocal) CooldownBars(e);
                float scale = e.Def != null ? e.Def.SpriteScale : 1f;
                float top = scale * CameraRig.BillboardStretch * 0.95f + 0.15f;
                bool vis;
                Vector2 p = ToGui(new Vector3(e.X, top, e.Z), out vis);
                if (!vis || p.y > GameBottom || p.y < 0f || p.x < -50f || p.x > UI.Width + 50f) continue;
                bool named = e.IsPlayer || e.IsBoss || e.IsInteractable;
                bool hurt = e.HpFraction < 0.999f;
                if (e.IsLocal) named = false;
                float y = p.y - 6f;
                if (hurt || e.IsBoss)
                {
                    float bw = e.IsBoss ? 70f : 36f;
                    UI.Bar(new Rect(p.x - bw * 0.5f, y, bw, 5f), e.HpFraction, e.IsLocal ? new Color(0.3f, 0.9f, 0.35f) : new Color(0.9f, 0.2f, 0.18f), null);
                    y -= 8f;
                }
                if (named)
                {
                    string text = e.DisplayName;
                    if (e.IsPlayer) text += " [" + e.Level + "]";
                    if (e.IsCivilian) text += " (civilian)";
                    UI.ShadowLabel(new Rect(p.x - 120f, y - 18f, 240f, 18f), text, NameColor(e), UI.Shadowed);
                }
            }
            BuildingHealth();
        }

        /// <summary>Cooldowns shorter than this (fast weapons) get no bar, so it does not flicker on every attack.</summary>
        const float MinShownCooldown = 0.3f;
        float _attackCdPrev, _attackCdMax, _dashCdPrev, _dashCdMax;

        /// <summary>
        /// Small bars under the local character while its weapon, melee dash or chain ability is cooling down:
        /// each bar starts full and empties as the cooldown runs out.
        /// </summary>
        void CooldownBars(ClientEntity e)
        {
            LocalPlayer lp = V.Local;
            if (!lp.Initialized) return;
            float attack = TrackCooldown(lp.State.AttackCooldown, ref _attackCdPrev, ref _attackCdMax);
            float dash = TrackCooldown(lp.State.DashCooldown, ref _dashCdPrev, ref _dashCdMax);
            float ability = lp.AbilityCooldown > 0f ? Mathf.Clamp01(lp.AbilityCooldownLeft / lp.AbilityCooldown) : 0f;
            bool vis;
            Vector2 p = ToGui(new Vector3(e.X, 0f, e.Z), out vis);
            if (!vis || p.y > GameBottom || p.y < 0f) return;
            const float bw = 36f, bh = 4f;
            float y = p.y + 4f;
            if (attack > 0f && _attackCdMax >= MinShownCooldown)
            {
                UI.Bar(new Rect(p.x - bw * 0.5f, y, bw, bh), attack, new Color(0.95f, 0.88f, 0.7f), null);
                y += bh + 2f;
            }
            if (dash > 0f)
            {
                UI.Bar(new Rect(p.x - bw * 0.5f, y, bw, bh), dash, new Color(0.55f, 0.8f, 1f), null);
                y += bh + 2f;
            }
            if (ability > 0f)
                UI.Bar(new Rect(p.x - bw * 0.5f, y, bw, bh), ability, new Color(1f, 0.8f, 0.3f), null);
        }

        /// <summary>Fraction of a cooldown left; a rise in the remaining time means a new cooldown started.</summary>
        static float TrackCooldown(float left, ref float prev, ref float total)
        {
            if (left > prev + 0.0001f) total = left;
            prev = left;
            return left > 0f && total > 0f ? Mathf.Clamp01(left / total) : 0f;
        }

        /// <summary>
        /// Damaged buildings show a health bar over their roof (they burn below half and collapse at zero). Inside
        /// a damaged building the bar sits at the top of the screen instead.
        /// </summary>
        void BuildingHealth()
        {
            ClientWorld w = V.World;
            BuildingInfo inside = V.Light.Interior;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInfo b = w.Buildings[i];
                if (b.Destroyed || b.MaxHp <= 0 || b.Hp >= b.MaxHp) continue;
                float frac = Mathf.Clamp01(b.Hp / (float)b.MaxHp);
                Color fill = b.OnFire ? new Color(1f, 0.45f, 0.12f) : Color.Lerp(new Color(0.95f, 0.75f, 0.2f), new Color(0.35f, 0.85f, 0.3f), (frac - 0.5f) * 2f);
                string owner = b.Faction >= FactionId.FirstPlayable && b.Faction <= FactionId.LastPlayable ? Factions.NameOf(b.Faction) + " " : "";
                string text = owner + b.Name + "  " + Mathf.CeilToInt(frac * 100f) + "%" + (b.OnFire ? "  (burning!)" : "");
                if (b == inside)
                {
                    Rect top = new Rect(UI.Width * 0.5f - 130f, 24f, 260f, 9f);
                    UI.Bar(top, frac, fill, null);
                    UI.ShadowLabel(new Rect(top.x - 60f, top.y - 20f, top.width + 120f, 18f), text, b.OnFire ? new Color(1f, 0.6f, 0.3f) : new Color(0.95f, 0.9f, 0.75f), UI.Shadowed);
                    continue;
                }
                float cx = b.X + b.W * 0.5f, cz = b.Z + b.H * 0.5f;
                float dx = cx - V.PlayerX, dz = cz - V.PlayerZ;
                if (dx * dx + dz * dz > 32f * 32f || !V.Light.IsVisible(cx, cz)) continue;
                bool vis;
                // Over the middle of the roof (the roof top of a big keep would sit at the edge of the screen).
                Vector2 p = ToGui(new Vector3(cx, ChunkMeshBuilder.BlockHeight(BlockType.BuildingWall) + 0.5f, cz), out vis);
                if (!vis || p.y > GameBottom || p.y < 0f || p.x < -80f || p.x > UI.Width + 80f) continue;
                const float bw = 96f;
                UI.Bar(new Rect(p.x - bw * 0.5f, p.y - 4f, bw, 8f), frac, fill, null);
                UI.ShadowLabel(new Rect(p.x - 150f, p.y - 24f, 300f, 18f), text, b.OnFire ? new Color(1f, 0.6f, 0.3f) : new Color(0.95f, 0.9f, 0.75f), UI.Shadowed);
            }
        }

        void Popups()
        {
            float now = Time.time;
            for (int i = 0; i < V.Popups.Count; i++)
            {
                FloatingText f = V.Popups[i];
                float t = (now - f.Start) / f.Life;
                bool vis;
                Vector2 p = ToGui(new Vector3(f.X, f.Y + t * 0.9f, f.Z), out vis);
                if (!vis || p.y > GameBottom) continue;
                Color c = f.Color;
                c.a = 1f - t * t;
                UI.ShadowLabel(new Rect(p.x - 60f, p.y - 10f, 120f, 20f), f.Text, c, UI.Shadowed);
            }
        }

        void Notices()
        {
            float y = 40f;
            for (int i = 0; i < _g.Notices.Count; i++)
            {
                ChatLine n = _g.Notices[i];
                float age = Time.time - n.Time;
                if (age > 7f) continue;
                Color c = n.Color;
                c.a = Mathf.Clamp01(7f - age);
                UI.ShadowLabel(new Rect(40f, y, UI.Width - 80f, 22f), n.Text, c, UI.Shadowed);
                y += 22f;
            }
        }

        void Prompts()
        {
            float y = GameBottom - 70f;
            if (V.InteractTargetId == WorldView.BenchTarget)
            {
                UI.ShadowLabel(new Rect(0, y, UI.Width, 22f), "[F / A] Use the saw bench", new Color(1f, 0.92f, 0.6f), UI.Shadowed);
                y -= 22f;
            }
            else if (V.InteractTargetId != 0)
            {
                ClientEntity t = V.World.Find(V.InteractTargetId);
                if (t != null)
                {
                    string verb = t.TypeId == EntityTypes.Corpse ? "Search " : t.IsLootBag ? "Open " : "Talk to ";
                    UI.ShadowLabel(new Rect(0, y, UI.Width, 22f), "[F / A] " + verb + t.DisplayName, new Color(1f, 0.92f, 0.6f), UI.Shadowed);
                    y -= 22f;
                }
            }
            if (V.BuildSlot > 0)
            {
                ItemStack s = V.World.Inventory.Get(V.BuildSlot);
                string name = s.Def != null ? s.Def.Name + " (" + s.Count + ")" : "?";
                UI.ShadowLabel(new Rect(0, y, UI.Width, 22f), "Placing " + name + ": left click to place, right click or Esc to stop", new Color(0.7f, 1f, 0.7f), UI.Shadowed);
                y -= 22f;
                if (!V.PreviewValid && !string.IsNullOrEmpty(V.PreviewReason))
                    UI.ShadowLabel(new Rect(0, y, UI.Width, 22f), V.PreviewReason, new Color(1f, 0.55f, 0.5f), UI.Shadowed);
            }
            // Building names near their doors.
            ClientWorld w = V.World;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInfo b = w.Buildings[i];
                // A damaged building shows its name with its health bar instead (see BuildingHealth).
                if (b.Destroyed || (b.MaxHp > 0 && b.Hp < b.MaxHp)) continue;
                float dx = b.DoorX + 0.5f - V.PlayerX, dz = b.DoorZ + 0.5f - V.PlayerZ;
                if (dx * dx + dz * dz > 64f || !V.Light.IsVisible(b.DoorX, b.DoorZ)) continue;
                bool vis;
                Vector2 p = ToGui(new Vector3(b.DoorX + 0.5f, 1.6f, b.DoorZ + 0.5f), out vis);
                if (!vis || p.y > GameBottom) continue;
                string label = b.Name + (b.OnFire ? "  (burning!)" : "");
                UI.ShadowLabel(new Rect(p.x - 100f, p.y - 10f, 200f, 20f), label, b.OnFire ? new Color(1f, 0.55f, 0.25f) : new Color(0.9f, 0.85f, 0.7f), UI.Shadowed);
            }
        }

        void CastBar()
        {
            LocalPlayer lp = V.Local;
            if (!lp.Initialized || lp.State.CastProgress <= 0.001f) return;
            float bw = 220f;
            UI.Bar(new Rect((UI.Width - bw) * 0.5f, GameBottom - 34f, bw, 16f), lp.State.CastProgress, new Color(0.7f, 0.45f, 1f), "Casting");
        }

        // ------------------------------------------------------------------ chat

        void Chat()
        {
            Event e = Event.current;
            if (!ChatOpen && e.type == EventType.KeyDown && !_g.ShowMenu && _g.Dialog == null &&
                (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Slash))
            {
                ChatOpen = true;
                _chatFocusStep = 1;
                _swallowSlash = e.keyCode == KeyCode.Slash;
                _chatText = e.keyCode == KeyCode.Slash ? "/" : "";
                e.Use();
            }

            float x = 10f, w = Mathf.Min(560f, UI.Width * 0.5f);
            float lineH = 18f;
            // Scrolled back: lines that arrive meanwhile push the view up, so the text being read stays put.
            int total = _g.ChatTotal;
            if (_chatScroll > 0) _chatScroll += total - _chatSeen;
            _chatSeen = total;
            // A closed chat that was scrolled back returns to the newest lines once the mouse has left it a while.
            if (!ChatOpen && _chatScroll > 0 && Time.time - _chatScrollAt > ChatScrollHold && !_chatRect.Contains(e.mousePosition))
                _chatScroll = 0;
            _chatScroll = Mathf.Clamp(_chatScroll, 0, Mathf.Max(0, _g.Chat.Count - 1));
            bool expanded = ChatOpen || _chatScroll > 0;
            float room = (expanded ? 14 : 7) * lineH;
            float bottom = GameBottom - 40f, y = bottom;
            if (_chatScroll > 0)
            {
                // Says how far back the view is; scrolling down (or sending a line) returns to the newest.
                y -= 16f;
                room -= 16f;
                string more = _chatScroll == 1 ? "1 newer line below" : _chatScroll + " newer lines below";
                UI.ShadowLabel(new Rect(x, y, w, 16f), "...  " + more + "  (scroll down)", new Color(1f, 0.85f, 0.5f), UI.LabelSmall);
            }
            GUIStyle style = ChatLabel;
            for (int i = _g.Chat.Count - 1 - _chatScroll; i >= 0 && room > 0f; i--)
            {
                ChatLine l = _g.Chat[i];
                float age = Time.time - l.Time;
                if (!expanded && age > 14f) break;
                Color c = l.Color;
                c.a = expanded ? 1f : Mathf.Clamp01(14f - age);
                // Long lines wrap instead of running off the screen.
                float h = Mathf.Max(lineH, style.CalcHeight(new GUIContent(l.Text), w));
                if (h > room) break;
                UI.ShadowLabel(new Rect(x, y - h, w, h), l.Text, c, style);
                y -= h;
                room -= h;
            }

            // The mouse wheel over the chat scrolls through older lines. A closed chat only takes the wheel over
            // the lines it shows, so zooming still works everywhere else.
            _chatRect = expanded ? new Rect(x, bottom - 14f * lineH, w, 14f * lineH + 40f) : new Rect(x, y, w, bottom - y);
            if (e.type == EventType.ScrollWheel && _chatRect.height > 0f && _chatRect.Contains(e.mousePosition))
            {
                int step = e.delta.y > 0f ? -ChatScrollStep : ChatScrollStep;
                _chatScroll = Mathf.Clamp(_chatScroll + step, 0, Mathf.Max(0, _g.Chat.Count - 1));
                _chatScrollAt = Time.time;
                e.Use();
            }

            if (!ChatOpen) return;
            Rect field = new Rect(x, GameBottom - 34f, w, 26f);
            if (_swallowSlash && e.type == EventType.KeyDown && e.keyCode == KeyCode.None && e.character == '/')
            {
                _swallowSlash = false;
                e.Use();
            }
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                _g.SendChat(_chatText.Trim());
                _chatText = "";
                _chatScroll = 0;
                ChatOpen = false;
                e.Use();
                return;
            }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                ChatOpen = false;
                _chatScroll = 0;
                e.Use();
                return;
            }
            GUI.SetNextControlName("hotw-chat");
            _chatText = GUI.TextField(field, _chatText, Protocol.MaxChatLength, UI.Field);
            // Focus has to be given once the field exists, and the text field selects everything when it gains
            // focus, so the caret is moved behind the text on the next repaints (typing then appends to "/").
            if (_chatFocusStep == 1 && e.type == EventType.Repaint)
            {
                GUI.FocusControl("hotw-chat");
                _chatFocusStep = 2;
            }
            else if (_chatFocusStep >= 2 && e.type == EventType.Repaint && GUI.GetNameOfFocusedControl() == "hotw-chat")
            {
                TextEditor te = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
                if (te != null)
                {
                    te.text = _chatText;
                    te.MoveTextEnd();
                }
                if (++_chatFocusStep > 4)
                {
                    _chatFocusStep = 0;
                    _swallowSlash = false;
                }
            }
        }

        static GUIStyle _chatLabel;
        static GUIStyle ChatLabel
        {
            get
            {
                if (_chatLabel == null)
                {
                    _chatLabel = new GUIStyle(UI.Label);
                    _chatLabel.wordWrap = true;
                    _chatLabel.fontSize = 13;
                    _chatLabel.clipping = TextClipping.Clip;
                }
                return _chatLabel;
            }
        }

        // ------------------------------------------------------------------ status panel

        void Panel()
        {
            ClientWorld w = V.World;
            Rect panel = new Rect(0, GameBottom, UI.Width, PanelHeight);
            UI.Rect(panel, new Color(0.07f, 0.065f, 0.075f, 1f));
            UI.Rect(new Rect(0, GameBottom, UI.Width, 2f), new Color(0.45f, 0.36f, 0.22f));

            float x = 12f, y = GameBottom + 10f;
            // ---- character block
            StatsMsg st = w.Stats;
            Color fc = TilePalette.Faction(w.MyFaction);
            string name = st != null ? st.Name : "...";
            GUI.Label(new Rect(x, y, 300, 20), "<b>" + name + "</b>  " + UI.Colored("Lv " + (st != null ? st.Level : 1) + " " + Factions.NameOf(w.MyFaction), fc), UI.Label);
            y += 22f;
            LocalPlayer lp = V.Local;
            UI.Bar(new Rect(x, y, 300, 20), lp.HpFraction, new Color(0.78f, 0.14f, 0.12f), "HP " + lp.Hp + " / " + lp.MaxHp);
            y += 22f;
            ResourceBar(new Rect(x, y, 300, 14));
            y += 18f;
            ItemDef weapon = w.Inventory.Weapon.Def;
            WeaponType wt = weapon != null && weapon.IsWeapon ? weapon.Weapon : WeaponType.None;
            if (st != null && wt != WeaponType.None)
            {
                int i = (int)wt;
                float frac = st.ProfNext[i] > 0 ? st.ProfXp[i] / (float)st.ProfNext[i] : 0f;
                Color bc = wt == WeaponType.Melee ? new Color(0.85f, 0.6f, 0.2f) : wt == WeaponType.Firearm ? new Color(0.3f, 0.6f, 0.9f) : new Color(0.6f, 0.35f, 0.9f);
                UI.Bar(new Rect(x, y, 300, 12), frac, bc * 0.8f, Balance.StatName(wt) + " " + st.StatFor(wt) + " training  (" + st.ProfXp[i] + " / " + st.ProfNext[i] + ")");
            }
            else
            {
                UI.Bar(new Rect(x, y, 300, 12), 0f, Color.gray, "Unarmed");
            }
            y += 15f;
            if (st != null)
                UI.Bar(new Rect(x, y, 300, 10), st.XpNext > 0 ? st.Xp / (float)st.XpNext : 0f, new Color(0.85f, 0.75f, 0.3f), null);
            y += 13f;
            if (st != null)
            {
                string civ;
                if (st.CivState == CivilianState.Civilian)
                {
                    civ = UI.Colored("Civilian", new Color(0.6f, 0.9f, 1f));
                }
                else
                {
                    // Counts down locally between stats updates.
                    float left = Mathf.Max(0f, st.CivTimer - (Time.time - w.StatsReceivedAt));
                    civ = UI.Colored("Hostile", new Color(1f, 0.6f, 0.45f)) + " - civilian in " + Mathf.CeilToInt(left) / 60 + ":" + (Mathf.CeilToInt(left) % 60).ToString("00");
                }
                GUI.Label(new Rect(x, y, 320, 18), "XP " + st.Xp + " / " + st.XpNext + "    " + civ, UI.LabelSmall);
            }

            // ---- inventory block
            float ix = Mathf.Max(326f, UI.Width * 0.5f - 225f);
            InventoryBlock(ix, GameBottom + 10f);

            // ---- world block
            float rx = UI.Width - 330f;
            if (rx > ix + 470f) WorldBlock(rx, GameBottom + 8f);
        }

        /// <summary>
        /// The bar under the health bar belongs to the weapon in hand: Invocation (orbs) is spent casting and refills
        /// a second after the last spell, Finesse (melee) is spent dashing, Deadeye (firearms) fills up while aiming
        /// as the shot arc narrows. Its maximum is 10 plus the stat.
        /// </summary>
        void ResourceBar(Rect r)
        {
            StatsMsg st = V.World.Stats;
            ItemDef w = V.World.UsableWeapon();
            LocalPlayer lp = V.Local;
            if (st == null || w == null)
            {
                UI.Bar(r, 0f, new Color(0.3f, 0.3f, 0.3f), "-");
                return;
            }
            switch (w.Weapon)
            {
                case WeaponType.Orb:
                {
                    float max = Balance.ResourceMax(st.Invocation);
                    UI.Bar(r, lp.State.Mana / max, new Color(0.45f, 0.3f, 0.95f),
                        "Invocation " + Mathf.FloorToInt(lp.State.Mana) + " / " + max + "   bolt " + Balance.OrbBoltCost(w.Tier) + ", cast " + Balance.OrbCastCost(w.Tier));
                    break;
                }
                case WeaponType.Melee:
                {
                    float max = Balance.ResourceMax(st.Finesse);
                    string dash = w.Tier > 1 ? "   dash " + Balance.DashCost(w.Tier) : "";
                    UI.Bar(r, lp.State.Finesse / max, new Color(0.9f, 0.62f, 0.2f), "Finesse " + Mathf.FloorToInt(lp.State.Finesse) + " / " + max + dash);
                    break;
                }
                case WeaponType.Firearm:
                {
                    float max = Balance.ResourceMax(st.Deadeye);
                    int surplus = Balance.DeadeyeSurplus(st.Deadeye, w.Tier);
                    float arc = Balance.GunArc(w.GunClass, surplus, lp.State.Focus);
                    UI.Bar(r, lp.State.Focus, new Color(0.3f, 0.65f, 0.95f),
                        "Deadeye " + Mathf.FloorToInt(lp.State.Focus * max) + " / " + max + "   arc " + arc.ToString("0.0") + " deg");
                    break;
                }
                default:
                    UI.Bar(r, 0f, new Color(0.3f, 0.3f, 0.3f), "-");
                    break;
            }
        }

        static readonly string[] EquipLabels = { "Weapon", "Armour", "Hat", "Chain" };

        /// <summary>
        /// Equipment (weapon, armour, hat, chain) on the left; the first bag's four slots on the right with the two
        /// bag and two pouch belt slots beneath them. B shows the other twelve slots in a window above.
        /// Drag to move or equip, drop ammo on a gun to load it, drop outside to throw away, right click to use.
        /// </summary>
        void InventoryBlock(float x, float y)
        {
            ClientWorld w = V.World;
            InventoryMsg inv = w.Inventory;
            Event e = Event.current;
            _hoverSlot = -1;

            for (int i = 0; i < InventoryLayout.EquipCount; i++)
                SlotBox(new Rect(x + i * (Slot + 4f), y, Slot, Slot), i, EquipLabels[i]);
            float bx = x + InventoryLayout.EquipCount * (Slot + 4f) + 14f;
            for (int i = 0; i < InventoryLayout.SlotsPerContainer; i++)
            {
                int slot = InventoryLayout.FirstItem + i;
                SlotBox(new Rect(bx + i * (Slot + 4f), y, Slot, Slot), slot, KeyLabel(inv, slot));
            }
            float cy = y + Slot + 6f;
            for (int i = 0; i < InventoryLayout.ContainerCount; i++)
            {
                int slot = InventoryLayout.Bag1 + i;
                SlotBox(new Rect(bx + i * (Slot + 4f) + (Slot - SmallSlot) * 0.5f, cy, SmallSlot, SmallSlot), slot, InventoryLayout.IsBeltSlot(slot) ? "Belt" : "Bag");
            }
            int open = InventoryLayout.OpenItemSlots(inv.Slots);
            GUI.Label(new Rect(bx, cy + SmallSlot + 2f, 220f, 18f),
                UI.Colored(open + " / " + InventoryLayout.ItemSlotCount + " slots   B: " + (V.ShowAllBags ? "hide" : "all bags"), new Color(0.6f, 0.6f, 0.6f)), UI.LabelSmall);
            if (V.ShowAllBags) BagsWindow(bx, inv);

            ItemDef wd = inv.Weapon.Def;
            string info = "";
            if (wd != null && wd.IsWeapon)
            {
                if (wd.Weapon == WeaponType.Firearm && wd.Ammo != AmmoType.None)
                    info = Items.AmmoName(wd.Ammo) + " ammo " + V.Local.PredictedAmmo + " / " + wd.AmmoCapacity + (V.Local.PredictedAmmo == 0 ? "  (V: pistol whip)" : "");
                if (wd.Weapon == WeaponType.Melee && wd.Tier > 1)
                    info += V.Local.State.DashCooldown > 0f ? "Dash " + V.Local.State.DashCooldown.ToString("0.0") + "s" : "Dash ready (right click)";
                if (w.UsableWeapon() == null) info = UI.Colored("Your " + Balance.StatName(wd.Weapon) + " is too low to wield this.", new Color(1f, 0.5f, 0.4f));
            }
            ItemDef chain = inv.Get(InventoryLayout.Chain).Def;
            if (chain != null && chain.Ability != ChainAbility.None)
            {
                float cd = V.Local.AbilityCooldownLeft;
                info += (info.Length > 0 ? "\n" : "") + "Space: " + ChainAbility.Name(chain.Ability) + (cd > 0f ? " (" + Mathf.CeilToInt(cd) + "s)" : " ready");
            }
            GUI.Label(new Rect(x, cy, InventoryLayout.EquipCount * (Slot + 4f), 40f), info, UI.LabelSmall);
            HandleSlotInput(e, inv);
        }

        /// <summary>Number key that uses a slot, if any.</summary>
        static string KeyLabel(InventoryMsg inv, int slot)
        {
            if (!InventoryLayout.ItemSlotOpen(inv.Slots, slot)) return "-";
            for (int n = 0; n < 9; n++)
                if (InventoryLayout.NthOpenItemSlot(inv.Slots, n) == slot) return (n + 1).ToString();
            return "";
        }

        /// <summary>B: the second bag and both belts, one row each.</summary>
        void BagsWindow(float x, InventoryMsg inv)
        {
            int rows = InventoryLayout.ContainerCount - 1;
            float w = 4f * (Slot + 4f) + 70f, h = rows * (Slot + 6f) + 30f;
            _bagsRect = new Rect(x - 70f, GameBottom - h - 6f, w + 8f, h);
            GUI.Box(_bagsRect, "", UI.Box);
            GUI.Label(new Rect(_bagsRect.x + 8f, _bagsRect.y + 4f, w, 18f), "<b>Bags and belts</b>", UI.LabelSmall);
            for (int r = 0; r < rows; r++)
            {
                int container = InventoryLayout.Bag2 + r;
                float ry = _bagsRect.y + 24f + r * (Slot + 6f);
                ItemDef cd = inv.Get(container).Def;
                string name = cd != null ? cd.Name : (InventoryLayout.IsBeltSlot(container) ? "no belt" : "no bag");
                GUI.Label(new Rect(_bagsRect.x + 6f, ry + Slot * 0.5f - 9f, 64f, 18f), UI.Colored(name, new Color(0.65f, 0.65f, 0.65f)), UI.LabelSmall);
                int first = InventoryLayout.FirstItemOf(container);
                for (int i = 0; i < InventoryLayout.SlotsPerContainer; i++)
                    SlotBox(new Rect(x + i * (Slot + 4f), ry, Slot, Slot), first + i, KeyLabel(inv, first + i));
            }
        }

        void HandleSlotInput(Event e, InventoryMsg inv)
        {
            if (e.type == EventType.MouseDown && e.button == 0 && _hoverSlot >= 0 && !inv.Get(_hoverSlot).IsEmpty)
            {
                _dragFrom = _hoverSlot;
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 1 && _hoverSlot >= 0)
            {
                V.UseSlot(_hoverSlot);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragFrom >= 0)
            {
                if (_hoverSlot >= 0 && _hoverSlot != _dragFrom) _g.MoveItem(_dragFrom, _hoverSlot);
                else if (_hoverSlot == _dragFrom) V.UseSlot(_dragFrom);
                else if (_hoverSlot < 0 && e.mousePosition.y < GameBottom && !(V.ShowAllBags && _bagsRect.Contains(e.mousePosition)) && !OverUiWindow(e.mousePosition))
                    _g.MoveItem(_dragFrom, InventoryLayout.Drop);
                _dragFrom = -1;
                e.Use();
            }

            if (_hoverSlot >= 0 && _dragFrom < 0)
            {
                ItemStack s = inv.Get(_hoverSlot);
                if (!s.IsEmpty) Tooltip(Items.Describe(s), e.mousePosition);
                else if (InventoryLayout.IsItemSlot(_hoverSlot) && !InventoryLayout.ItemSlotOpen(inv.Slots, _hoverSlot))
                    Tooltip("Put a " + (InventoryLayout.IsBeltSlot(InventoryLayout.ContainerOf(_hoverSlot)) ? "pouch belt" : "bag") + " in its slot to use these four slots.", e.mousePosition);
                else if (!InventoryLayout.IsItemSlot(_hoverSlot))
                    Tooltip(SlotHint(_hoverSlot), e.mousePosition);
            }
        }

        bool OverUiWindow(Vector2 m)
        {
            return (_g.Dialog != null && _dialogRect.Contains(m)) || (_g.ShowMenu && _menuRect.Contains(m)) || (_g.ShowHelp && _helpRect.Contains(m));
        }

        static string SlotHint(int slot)
        {
            switch (slot)
            {
                case InventoryLayout.Weapon: return "Weapon: always in use while equipped.";
                case InventoryLayout.Armour: return "Armour: Hardiness and more. Each tier tints your clothes.";
                case InventoryLayout.Hat: return "Hat: makes one kind of weapon stronger.";
                case InventoryLayout.Chain: return "Chain: raises stats. Tier " + Balance.AbilityMinTier + "+ chains have a Space ability.";
                case InventoryLayout.Bag1:
                case InventoryLayout.Bag2: return "Bag: four more slots. Bags drop from most enemies.";
                default: return "Pouch belt: four more slots. Only dangerous enemies carry them.";
            }
        }

        void SlotBox(Rect r, int slot, string label)
        {
            ClientWorld w = V.World;
            InventoryMsg inv = w.Inventory;
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) _hoverSlot = slot;
            bool open = !InventoryLayout.IsItemSlot(slot) || InventoryLayout.ItemSlotOpen(inv.Slots, slot);
            bool building = slot > 0 && slot == V.BuildSlot;
            bool equip = InventoryLayout.IsEquip(slot) || InventoryLayout.IsContainerSlot(slot);
            Color bg = !open ? new Color(0.06f, 0.055f, 0.065f) : hover ? new Color(0.2f, 0.18f, 0.22f) : new Color(0.13f, 0.12f, 0.14f);
            UI.Rect(r, bg);
            Color frame = building ? new Color(0.4f, 1f, 0.4f) : !open ? new Color(0.17f, 0.16f, 0.17f) : equip ? new Color(0.6f, 0.45f, 0.25f) : new Color(0.3f, 0.28f, 0.3f);
            UI.Frame(r, frame, 2f);
            ItemStack s = inv.Get(slot);
            if (!s.IsEmpty && slot != _dragFrom) UI.Item(r, s);
            if (slot == InventoryLayout.Chain && V.Local.AbilityCooldownLeft > 0f && !s.IsEmpty)
            {
                ItemDef cd = s.Def;
                float total = cd != null ? Balance.AbilityCooldown(cd.Ability) : 0f;
                if (total > 0f)
                {
                    float f = Mathf.Clamp01(V.Local.AbilityCooldownLeft / total);
                    UI.Rect(new Rect(r.x, r.y + r.height * (1f - f), r.width, r.height * f), new Color(0f, 0f, 0f, 0.55f));
                }
            }
            if (string.IsNullOrEmpty(label)) return;
            if (equip)
            {
                // Empty equipment and container slots say what goes in them.
                if (s.IsEmpty || slot == _dragFrom)
                    GUI.Label(r, UI.Colored(label, new Color(0.45f, 0.45f, 0.45f)), UI.LabelCenterSmall);
            }
            else if (r.height >= Slot - 1f)
            {
                // Item slots show their number key in the corner.
                GUI.Label(new Rect(r.x + 3, r.yMax - 16, r.width, 16), UI.Colored(label, new Color(0.5f, 0.5f, 0.5f)), UI.LabelSmall);
            }
        }

        void DragGhost()
        {
            if (_dragFrom < 0 || V == null) return;
            ItemStack s = V.World.Inventory.Get(_dragFrom);
            if (s.IsEmpty)
            {
                _dragFrom = -1;
                return;
            }
            Vector2 m = Event.current.mousePosition;
            UI.Item(new Rect(m.x - Slot * 0.5f, m.y - Slot * 0.5f, Slot, Slot), s);
        }

        void Tooltip(string text, Vector2 at)
        {
            // Measure with the same style and width the text is drawn with, or the last line gets clipped.
            GUIContent c = new GUIContent(text);
            float w = 250f;
            float textH = UI.LabelSmall.CalcHeight(c, w - 16f);
            float h = textH + 14f;
            float x = Mathf.Min(at.x + 16f, UI.Width - w - 4f);
            float y = Mathf.Max(4f, at.y - h - 8f);
            GUI.Box(new Rect(x, y, w, h), "", UI.Box);
            GUI.Label(new Rect(x + 8, y + 6, w - 16, textH + 2f), text, UI.LabelSmall);
        }

        void WorldBlock(float x, float y)
        {
            ClientWorld w = V.World;
            double now = w.Now;
            bool night = w.IsNight, full = w.IsFullMoon;
            Texture2D icon = !night ? UI.SunIcon : (full ? UI.FullMoonIcon : UI.MoonIcon);
            GUI.DrawTexture(new Rect(x, y, 40, 40), icon);
            double left = w.Cycle.SecondsUntilChange(now);
            string when = ((int)left / 60) + ":" + ((int)left % 60).ToString("00");
            string phase = !night ? "Day " + w.Cycle.DayNumber(now) + "  -  dusk in " + when
                : (full ? UI.Colored("Full moon!", new Color(0.75f, 0.85f, 1f)) : "Night") + "  -  dawn in " + when;
            GUI.Label(new Rect(x + 46, y + 2, 270, 20), phase, UI.LabelSmall);
            GUI.Label(new Rect(x + 46, y + 18, 270, 20), UI.Colored(w.Init.InstanceName, new Color(0.7f, 0.7f, 0.7f)), UI.LabelSmall);

            // Faction status and how each faction regards you.
            float fy = y + 46f;
            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            {
                float fx = x + (f - 1) * 62f;
                bool alive = (w.AliveMask & (1 << f)) != 0;
                Color c = alive ? TilePalette.Faction(f) : new Color(0.25f, 0.25f, 0.25f);
                Rect r = new Rect(fx, fy, 58f, 36f);
                UI.Rect(r, new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 1f));
                UI.Frame(r, f == w.MyFaction ? Color.white : c, f == w.MyFaction ? 2f : 1f);
                string top = alive ? (w.FactionState != null ? w.FactionState.Population[f].ToString() : "?") : "gone";
                if (alive && w.FactionState != null && w.FactionState.BossAlive[f]) top += " *";
                GUI.Label(new Rect(fx + 4, fy + 2, 54, 16), top, UI.LabelSmall);
                string rep = f == w.MyFaction ? "you" : ReputationTable.LevelName(w.Rep.Level(f, w.MyFaction));
                GUI.Label(new Rect(fx + 4, fy + 18, 54, 16), UI.Colored(rep, RepColor(f == w.MyFaction ? RepLevel.Friendly : w.Rep.Level(f, w.MyFaction))), UI.LabelSmall);
                if (new Rect(fx, fy, 58, 34).Contains(Event.current.mousePosition))
                {
                    FactionStateMsg fs = w.FactionState;
                    // Only factions with a boss show a leader line (not every faction has one).
                    Tooltip(Factions.NameOf(f) + (alive ? "" : " (eliminated)") + "\nPopulation: " + (fs != null ? fs.Population[f].ToString() : "?") +
                            "\nBuildings standing: " + (fs != null ? fs.BuildingsStanding[f] + " / " + fs.BuildingsTotal[f] : "?") +
                            (fs != null && fs.BossAlive[f] ? "\nLeader: alive (*)" : "") +
                            "\nTheir view of you: " + w.Rep.Get(f, w.MyFaction), Event.current.mousePosition);
                }
            }

            StatsMsg st = w.Stats;
            if (st != null)
            {
                Rect line1 = new Rect(x, fy + 40f, 320, 18), line2 = new Rect(x, fy + 56f, 320, 18);
                GUI.Label(line1, StatText(st, StatId.Lifeblood, "Lifeblood") + "  " + StatText(st, StatId.Invocation, "Invocation") + "  " +
                                 StatText(st, StatId.Finesse, "Finesse") + "  " + StatText(st, StatId.Deadeye, "Deadeye"), UI.LabelSmall);
                GUI.Label(line2, StatText(st, StatId.Quickness, "Quickness") + "  " + StatText(st, StatId.Hardiness, "Hardiness") + "  Kills " + st.Kills, UI.LabelSmall);
                Vector2 m = Event.current.mousePosition;
                if (line1.Contains(m) || line2.Contains(m))
                    Tooltip("Lifeblood: +" + Balance.HpPerLifeblood + " HP each\nInvocation: orb power (mana)\nFinesse: melee power (dash energy)\n" +
                            "Deadeye: firearm accuracy\nQuickness: +" + (Balance.SpeedPerQuickness * 100f).ToString("0.0") + "% speed each\n" +
                            "Hardiness: -" + (Balance.ReductionPerHardiness * 100f).ToString("0.0") + "% damage taken each\n" +
                            "Green numbers come from equipment.", m);
            }
        }

        static string StatText(StatsMsg st, int stat, string name)
        {
            int gear = st.Gear[stat];
            return name + " " + (gear > 0 ? UI.Colored(st.Stats[stat].ToString(), new Color(0.55f, 1f, 0.55f)) : st.Stats[stat].ToString());
        }

        static Color RepColor(RepLevel l)
        {
            switch (l)
            {
                case RepLevel.Hated: return new Color(1f, 0.25f, 0.2f);
                case RepLevel.Hostile: return new Color(1f, 0.55f, 0.35f);
                case RepLevel.Unsure: return new Color(0.9f, 0.85f, 0.55f);
                case RepLevel.Tolerated: return new Color(0.7f, 0.95f, 0.6f);
                default: return new Color(0.45f, 1f, 0.55f);
            }
        }

        // ------------------------------------------------------------------ windows

        void DialogWindow()
        {
            DialogMsg d = _g.Dialog;
            float w = 460f;
            float h = 140f + d.Options.Count * 34f + UI.Label.CalcHeight(new GUIContent(d.Text), w - 20f);
            _dialogRect = new Rect((UI.Width - w) * 0.5f, Mathf.Max(20f, GameBottom * 0.5f - h * 0.5f), w, h);
            GUILayout.BeginArea(_dialogRect, UI.Box);
            GUILayout.Label("<b>" + d.Title + "</b>", UI.Label);
            GUILayout.Space(4);
            GUILayout.Label(d.Text, UI.Label);
            GUILayout.FlexibleSpace();
            for (int i = 0; i < d.Options.Count; i++)
                if (GUILayout.Button(d.Options[i], UI.Button, GUILayout.Height(30))) _g.ChooseDialog(i);
            if (GUILayout.Button("Close", UI.Button)) _g.Dialog = null;
            GUILayout.EndArea();
        }

        void Menu()
        {
            float w = 320f, h = 290f;
            _menuRect = new Rect((UI.Width - w) * 0.5f, (GameBottom - h) * 0.5f, w, h);
            GUILayout.BeginArea(_menuRect, UI.Box);
            GUILayout.Label("<b>Menu</b>", UI.LabelCenter);
            GUILayout.Space(6);
            if (GUILayout.Button("Resume", UI.Button, GUILayout.Height(32))) _g.ShowMenu = false;
            if (GUILayout.Button("Help (H)", UI.Button, GUILayout.Height(32))) { _g.ShowHelp = true; _g.ShowMenu = false; }
            if (GUILayout.Button("Leave realm", UI.Button, GUILayout.Height(32))) _g.LeaveWorld();
            if (GUILayout.Button("Log out", UI.Button, GUILayout.Height(32))) _g.Logout();
            GUILayout.BeginHorizontal();
            GUILayout.Label("UI scale " + _g.Settings.UiScale.ToString("0.0"), UI.Label);
            if (GUILayout.Button("-", UI.Button, GUILayout.Width(36))) { _g.Settings.UiScale = Mathf.Max(0.6f, _g.Settings.UiScale - 0.1f); _g.Settings.Save(); }
            if (GUILayout.Button("+", UI.Button, GUILayout.Width(36))) { _g.Settings.UiScale = Mathf.Min(2.5f, _g.Settings.UiScale + 0.1f); _g.Settings.Save(); }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Quit game", UI.Button, GUILayout.Height(32))) Application.Quit();
            GUILayout.EndArea();
        }

        void Help()
        {
            float w = 540f, h = 470f;
            _helpRect = new Rect((UI.Width - w) * 0.5f, Mathf.Max(10f, (GameBottom - h) * 0.5f), w, h);
            GUILayout.BeginArea(_helpRect, UI.Box);
            GUILayout.Label("<b>Controls</b>", UI.Label);
            GUILayout.Label(
                "WASD - move (relative to the camera)\n" +
                "Q / E - rotate the camera   X - reset it   Mouse wheel - zoom\n" +
                "Hold left / right click - face the mouse and attack\n" +
                "   Melee: left swipes, each right click dashes (tier 2+, spends Finesse)\n" +
                "   Firearm: left fires within the arc, right aims (the arc narrows)\n" +
                "   Orb: left fires slowing bolts, hold right to cast (spends Invocation)\n" +
                "V - pistol whip (stuns; also left click when out of ammo)\n" +
                "Space - chain ability      B - show all bags and belts\n" +
                "F - talk / open loot      1-9 - use slot (equip, load ammo, build)\n" +
                "Enter or / - chat (/help lists commands)      Esc - menu\n" +
                "F3 - debug values      H - this help      /fog - fog settings\n\n" +
                "Controller: left stick moves, right stick aims, RT / LT attack, X whip,\n" +
                "Y ability, LB / RB rotate, right stick click resets the camera,\n" +
                "A interacts, B cancels, Back shows all bags.", UI.LabelSmall);
            GUILayout.Space(6);
            GUILayout.Label("<b>Survival</b>", UI.Label);
            GUILayout.Label("You can't hurt your own faction. Civilians are left alone by most guards; hurting anyone of the " +
                            "five factions makes you hostile for 5 minutes. Nights bring more pests, full moons the worst of them. " +
                            "Ask your sawyer for a lumberjack axe, chop trees, have the logs sawn and build shelter in the wild.", UI.LabelSmall);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close", UI.Button)) _g.ShowHelp = false;
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------------ debug

        void SmallDebug()
        {
            string s = _fps.ToString("0") + " fps   ping " + (_g.Net.RttMs >= 0f ? _g.Net.RttMs.ToString("0") + " ms" : "-") +
                       "   pos " + V.PlayerX.ToString("0.0") + ", " + V.PlayerZ.ToString("0.0") + "   F3 debug  H help";
            UI.ShadowLabel(new Rect(8, 22, 600, 18), s, new Color(0.8f, 0.8f, 0.8f, 0.8f), DebugStyle);
        }

        static GUIStyle _debugStyle;
        static GUIStyle DebugStyle
        {
            get
            {
                if (_debugStyle == null)
                {
                    _debugStyle = new GUIStyle(UI.LabelSmall);
                    _debugStyle.wordWrap = false;
                    _debugStyle.alignment = TextAnchor.UpperLeft;
                }
                return _debugStyle;
            }
        }

        public void DrawDebug()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("Screen ").Append(_g.Screen).Append("   net in ").Append(_g.Net.BytesIn / 1024).Append(" KB  out ").Append(_g.Net.BytesOut / 1024).Append(" KB  msgs ").Append(_g.Net.MessagesIn);
            if (V != null)
            {
                ClientWorld w = V.World;
                LocalPlayer lp = V.Local;
                sb.Append("\nServer time ").Append(w.Now.ToString("0.0")).Append("  darkness ").Append(V.Light.Darkness.ToString("0.00"));
                sb.Append("\nEntities ").Append(w.Entities.Count).Append("  views ").Append(V.EntityViewCount).Append("  projectiles ").Append(V.Projectiles.Count);
                sb.Append("\nChunks loaded ").Append(w.ChunksLoaded).Append("  dirty ").Append(w.DirtyChunks.Count).Append("  terrain verts ").Append(V.ChunkVertices);
                sb.Append("\nParticles ").Append(V.Effects.ParticleCount).Append("  effect quads ").Append(V.EffectQuads);
                sb.Append("\nPrediction: pending ").Append(lp.PendingCount).Append("  corrections ").Append(lp.Corrections).Append("  last ").Append(lp.LastCorrection.ToString("0.000"));
                sb.Append("\nState flags ").Append(lp.State.Flags).Append("  cooldown ").Append(lp.State.AttackCooldown.ToString("0.00")).Append("  cast ").Append(lp.State.CastProgress.ToString("0.00")).Append("  slow ").Append(lp.SlowTimer.ToString("0.0"));
                sb.Append("\nCamera yaw ").Append(V.Rig.Yaw.ToString("0")).Append("  zoom ").Append(V.Rig.Zoom.ToString("0.0")).Append("  enclosed ").Append(V.Light.Enclosed).Append("  indoors ").Append(V.Light.Indoors);
                sb.Append("\nCustom sprite sets ").Append(SpriteLibrary.CustomCount);
                if (WorldArt.Enabled)
                    sb.Append("  world models ").Append(WorldArt.ModelCount).Append("  ground textures ").Append(WorldArt.GroundCount)
                      .Append("  atlas ").Append(WorldArt.Atlas.width).Append('x').Append(WorldArt.Atlas.height);
            }
            float h = V != null ? 170f : 40f;
            GUI.Box(new Rect(6, 42, 560, h), "", UI.Box);
            GUI.Label(new Rect(14, 46, 548, h), sb.ToString(), DebugStyle);
        }
    }
}
