using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public sealed partial class HudUI
    {
        // Artwork is swappable without touching layout, input or the world viewport.
        sealed class PanelSkin
        {
            public readonly Texture2D Iron, Post, Bezel, Socket, Setting, Gauge, Vitals, Portrait;
            public readonly Texture2D Backdrop, Trim, Bags;
            public readonly float Inset;
            public PanelSkin(string path, string portrait = null, string backdrop = null, string trim = null,
                string frame = "Bezel", float inset = 16f, string bags = null)
            {
                Iron = Resources.Load<Texture2D>(path + "Iron");
                Post = Resources.Load<Texture2D>(path + "Post");
                Bezel = Resources.Load<Texture2D>(path + frame);
                Inset = inset;
                Bags = bags == null ? Iron : Resources.Load<Texture2D>(path + bags);
                Socket = Resources.Load<Texture2D>(path + "Socket");
                Setting = Resources.Load<Texture2D>(path + "Setting");
                Gauge = Resources.Load<Texture2D>(path + "Gauge");
                Vitals = Resources.Load<Texture2D>(path + "Vitals");
                if (portrait != null) Portrait = Resources.Load<Texture2D>(path + portrait);
                if (backdrop != null) Backdrop = Resources.Load<Texture2D>(path + backdrop);
                if (trim != null) Trim = Resources.Load<Texture2D>(path + trim);
            }
        }

        static PanelSkin _wicked, _fallback;
        static PanelSkin Theme(int faction)
        {
            // Other factions borrow the metalwork until they have their own art.
            if (faction == FactionId.Wicked)
            {
                if (_wicked == null) _wicked = new PanelSkin("HotW/Hud/", "Wicked", "WestWood", "Boughs",
                    frame: "ThornFrame", inset: 14f, bags: "ForestBags");
                return _wicked;
            }
            if (_fallback == null) _fallback = new PanelSkin("HotW/Hud/");
            return _fallback;
        }

        PanelSkin Skin { get { return Theme(V.World.MyFaction); } }
        static readonly Color Gold = TilePalette.FromHex(0xe3bf86);
        static readonly Color Ivory = TilePalette.FromHex(0xf7e8d3);
        static readonly Color Muted = TilePalette.FromHex(0xb5a99a);
        static readonly Color Bronze = TilePalette.FromHex(0x796047);
        static readonly Color Bonus = TilePalette.FromHex(0xadd68e);
        static readonly Color Blood = TilePalette.FromHex(0xdf2927);
        static readonly int[] Attributes = {
            StatId.Lifeblood, StatId.Hardiness, StatId.Quickness, StatId.Haste, StatId.Revitalization,
            StatId.Finesse, StatId.Precision, StatId.Invocation, StatId.Lethality
        };

        string _panelHint;
        int _hoverStat;
        Vector2 _panelPointer;
        float _fit, _offset;
        bool Fallen { get { return _g.Screen == ClientScreen.Dead; } }
        public const float DeathDuration=1.94f;
        static Texture2D _lastBreath;

        static void Skull(float centre,float y,float height,int frame,Color tone)
        {
            if(_lastBreath==null)
            {
                TextAsset page=Resources.Load<TextAsset>("HotW/Hud/LastBreath");
                if(page==null)return;
                _lastBreath=new Texture2D(2,2,TextureFormat.RGBA32,false);
                _lastBreath.LoadImage(page.bytes);
                _lastBreath.filterMode=FilterMode.Point;
                _lastBreath.wrapMode=TextureWrapMode.Clamp;
                _lastBreath.Apply(false,true);
            }
            Color old=GUI.color;
            GUI.color=tone;
            float width=height*320/192;
            GUI.DrawTextureWithTexCoords(new Rect(centre-width*.5f,y-height*.5f,width,height),_lastBreath,
                new Rect((frame%4)/4f,(5-frame/4)/6f,.25f,1f/6));
            GUI.color=old;
        }

        public void DrawDeath()
        {
            if(Event.current.type!=EventType.Repaint)return;
            float t=Time.time-(float)V.Me.DeathTime;
            if(t<.88f)Panel();
            // Briefly hold the kill in view, then go all the way into the mouth.
            float dark=Mathf.SmoothStep(0,1,(t-.15f)/.72f);
            Rect screen=new Rect(0,0,UI.Width,UI.Height);
            UI.Rect(screen,new Color(.032f*(1-dark),0,.006f*(1-dark),dark));
            if(t<.23f)return;
            int pose=Mathf.Clamp((int)((t-.23f)*16),0,23);
            float alpha=Mathf.SmoothStep(0,1,(t-.23f)/.25f);
            Skull(UI.Width*.5f,UI.Height*.5f,UI.Height,pose,new Color(1,1,1,alpha));
            if(t>1.58f)UI.Rect(screen,new Color(0,0,0,Mathf.Clamp01((t-1.58f)*6)));
        }

        public static bool FallenScreen(int faction,DiedMsg death,float elapsed)
        {
            UI.Rect(new Rect(0,0,UI.Width,UI.Height),Color.black);
            float mid=UI.Width*.5f, h=Mathf.Min(520,UI.Height-20), top=(UI.Height-h)*.5f;
            float w=Mathf.Min(UI.Width-20,486);
            float face=Mathf.Clamp(h-212,0,270);
            float fade=Mathf.SmoothStep(0,1,elapsed/.52f);
            Color old=GUI.color;
            GUI.color=new Color(1,1,1,fade);
            PanelSkin skin=Theme(faction);
            if(skin.Backdrop!=null)
            {
                GUI.DrawTexture(new Rect(0,0,UI.Width,UI.Height),skin.Backdrop,ScaleMode.ScaleAndCrop);
                UI.Rect(new Rect(0,0,UI.Width,UI.Height),new Color(.01f,.002f,.008f,.75f*fade));
            }
            if(face>1) Skull(mid,top+face*.5f,face,4,new Color(.82f,.63f,.58f,fade));
            float y=top+face+2;
            UI.PixelLabel(new Rect(mid-w*.5f,y,w,54),"You have fallen",TilePalette.FromHex(0xd35f48),44,display:true);
            if(death!=null)
            {
                UI.PixelLabel(new Rect(mid-w*.5f,y+56,w,24),"Slain by "+death.KillerName,Ivory,18);
                UI.Rect(new Rect(mid-89,y+92,178,1),Rule);
                UI.PixelLabel(new Rect(mid-w*.5f,y+103,w,23),"This character is locked away.",Muted,15);
                UI.PixelLabel(new Rect(mid-w*.5f,y+127,w,23),"Next in rotation   "+Factions.NameOf(death.NextFaction),Gold,16,bold:true);
            }
            Rect button=new Rect(mid-94,y+169,188,39);
            bool hot=button.Contains(UI.MouseGui);
            UI.Rect(button,hot ? TilePalette.FromHex(0x511817) : TilePalette.FromHex(0x251110));
            UI.Frame(button,hot?Gold:Bronze,1);
            UI.Frame(InsetBox(button,3),Rule,1);
            UI.PixelLabel(button,"Continue",hot?Ivory:Gold,17,bold:true);
            GUI.color=old;
            return GUI.Button(button,GUIContent.none,GUIStyle.none);
        }


        // Shrink uniformly on narrow windows. Keep interaction bounds in normal UI coordinates.
        Rect At(float x, float y, float width, float height)
        {
            return new Rect(_offset + x * _fit, GameBottom + (PanelHeight * .5f) + (y - PanelHeight * .5f) * _fit,
                            width * _fit, height * _fit);
        }

        bool Hot(Rect r)
        {
            return !Fallen && r.Contains(_panelPointer) && !OverUiWindow(_panelPointer);
        }

        void Type(Rect box, string text, Color color, int size, TextAnchor align = TextAnchor.MiddleCenter,
                  bool display = false, bool bold = false)
        {
            UI.PixelLabel(box, text, color, size * _fit, align, display, bold);
        }

        static void Tint(Rect r, Texture2D texture, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, texture);
            GUI.color = old;
        }

        static void Portrait(PanelSkin art, Rect r, int state, int frame)
        {
            GUI.DrawTexture(r, art.Bezel);
            float inset = r.width * art.Inset / PanelHeight;
            const int columns = 32;
            GUI.DrawTextureWithTexCoords(new Rect(r.x + inset, r.y + inset, r.width - 2 * inset, r.height - 2 * inset),
                art.Portrait, new Rect(frame / (float)columns, (3 - state) / 4f, 1f / columns, .25f));
        }

        public static bool HasPortrait(int faction) { return Theme(faction).Portrait != null; }

        public static void FallenPortrait(Rect r, int faction)
        {
            Portrait(Theme(faction), r, 3, 0);
        }

        // Live atlas layout is shared with tools/portrait.cjs. The world animation
        // owns the rest timer so walking, attacks and reloads cancel the same glance.
        int PortraitFrame(float hp)
        {
            ClientEntity me = V.Me;
            float since = me != null && me.LastHitTime >= 0.0
                ? Time.time - (float)me.LastHitTime : Time.time + .4f;
            if (since < .24f) return 29 + Mathf.Clamp((int)(since / .08f), 0, 2);
            if (me != null && me.GlanceProgress > 0f)
                return 12 + Mathf.Min(14, (int)(me.GlanceProgress * 15f));

            // Twelve poses per breath. Let the failing eye pulse at the bottom
            // of a breath, with the faster heartbeat below half health.
            float period = hp < .5f ? .55f : 1.1f;
            float phase = (Time.time / period) % 6f;
            if (hp < .8f && since > 1f)
            {
                if (phase < .13f / period) return 27;
                if (phase < .21f / period) return 28;
            }
            return (int)((phase % 1f) * 12f);
        }

        void Panel()
        {
            // RenderTexture and font passes change the event matrix. Sample once in
            // logical screen units for hover, drag, release and loot, at both HUD resolutions.
            _panelPointer = UI.MouseGui;
            _panelHint = null;
            _hoverStat = -1;
            _hoverSlot = -1;
            _fit = Mathf.Min(1f, UI.Width / 1280f);
            _offset = (UI.Width - 1280f * _fit) * .5f;
            int tiles = Mathf.CeilToInt(UI.Width / 256f);
            for (int i = 0; i < tiles; i++)
                GUI.DrawTexture(new Rect(i * 256f, GameBottom, 256, PanelHeight), Skin.Iron);
            if (Skin.Backdrop != null)
                GUI.DrawTexture(new Rect(0, GameBottom + 7, UI.Width, PanelHeight - 14), Skin.Backdrop);
            // Keep the face locked to the centre of the viewport even on ultrawide displays.
            Post(137); Post(348); Post(933); Post(1155);
            Rect face = At(570, 0, PanelHeight, PanelHeight);
            if (!Fallen && _speaker!=null) SpeakerFace(face);
            else if (HasPortrait(V.World.MyFaction))
            {
                float hp = V.Local.HpFraction;
                if (Fallen) FallenPortrait(face, V.World.MyFaction);
                else Portrait(Skin, face, hp >= .8f ? 0 : hp >= .5f ? 1 : 2, PortraitFrame(hp));
            }
            else
            {
                GUI.DrawTexture(face, Skin.Bezel);
                Type(At(589, 40, 102, 60), Factions.NameOf(V.World.MyFaction), Gold, 15, TextAnchor.MiddleCenter, false, true);
            }
            if (Hot(face)) _panelHint = _speaker!=null ? _speaker.Name : Factions.NameOf(V.World.MyFaction) + "\n" + V.World.Init.InstanceName;
            // The transparent branches sit over the rail and under the text. Align them
            // to the posts even at a non-default GUI scale or on ultrawide displays.
            if (Skin.Trim != null)
                GUI.DrawTexture(new Rect(_offset, GameBottom - 23 * _fit, 1280 * _fit, 56 * _fit), Skin.Trim);
            MapBlock();
            StatsBlock();
            Vitals();
            InventoryBlock();
            if (_panelHint != null && _dragFrom < 0) Tooltip(_panelHint, _panelPointer, _hoverStat);
        }

        void Post(float x)
        {
            GUI.DrawTexture(At(x - 6, 0, 12, PanelHeight), Skin.Post);
        }

        void Pair(Rect cell, string label, string value, Color color)
        {
            Rect name = cell;
            name.width -= 20 * _fit;
            Type(name, label, Hot(cell) ? Ivory : Muted, 13, TextAnchor.MiddleLeft);
            Type(cell, value, color, 13, TextAnchor.MiddleRight, false, true);
        }

        void StatsBlock()
        {
            StatsMsg st = V.World.Stats;
            if (st == null) return;
            for (int i = 0; i < Attributes.Length; i++)
                StatCell(st, Attributes[i], At(i < 5 ? 150 : 253, 21 + 20 * (i % 5), i < 5 ? 90 : 82, 19));
            Pair(At(253, 101, 82, 19), "Kills", st.Kills.ToString(), Gold);
        }

        void Meter(Rect r, float fill, Color color, string label, int palette = -1)
        {
            UI.Rect(r, Bronze);
            float p = Mathf.Max(1f / UI.Scale, _fit);
            Rect inner = new Rect(r.x + p, r.y + p, r.width - p * 2, r.height - p * 2);
            UI.Rect(inner, new Color(.04f, .025f, .03f));
            inner.x += p; inner.y += p; inner.width -= 2*p; inner.height -= 2*p;
            float fraction = Mathf.Clamp01(fill);
            inner.width *= fraction;
            if (inner.width > 0 && inner.height > 0)
            {
                // Crop the palette strip so losing HP never stretches its dithering.
                // Row zero is health. The following rows match WeaponType.
                if (palette >= 0 && palette < 4 && Skin.Vitals != null)
                    GUI.DrawTextureWithTexCoords(inner, Skin.Vitals, new Rect(0, (3 - palette) * .25f, fraction, .25f));
                else Tint(inner, Skin.Gauge, color);
            }
            Type(r, label, Ivory, 14, TextAnchor.MiddleCenter, false, true);
        }

        void Vitals()
        {
            StatsMsg st = V.World.Stats;
            if (st == null) return;
            LocalPlayer lp = V.Local;
            Type(At(361, 10, 143, 26), st.Name, Gold, 16, TextAnchor.MiddleLeft, false, true);
            Type(At(504, 10, 55, 26), "Lv " + st.Level, Gold, 15, TextAnchor.MiddleRight, false, true);
            Meter(At(360, 38, 199, 24), Fallen ? 0 : lp.HpFraction, Blood, "HP  " + (Fallen ? 0 : lp.Hp) + " / " + lp.MaxHp, 0);
            WeaponGauge(At(360, 65, 199, 22), st);
            Meter(At(360, 93, 199, 9), st.XpNext > 0 ? st.Xp / (float)st.XpNext : 0, Gold, null);
            Type(At(360, 105, 99, 21), "XP  " + st.Xp + " / " + st.XpNext, Ivory, 12, TextAnchor.MiddleLeft);
            bool peace = st.CivState == CivilianState.Civilian;
            int left = Mathf.CeilToInt(Mathf.Max(0f, st.CivTimer - (Time.time - V.World.StatsReceivedAt)));
            Type(At(459, 105, 100, 21), peace ? "Civilian" : "Hostile  " + Clock(left), peace ? Muted : new Color(1,.49f,.34f), 12, TextAnchor.MiddleRight);
        }

        static string Clock(int seconds) { return seconds / 60 + ":" + (seconds % 60).ToString("00"); }

        static Color WeaponColor(WeaponType kind)
        {
            if (kind == WeaponType.Firearm) return TilePalette.FromHex(0x448ed2);
            if (kind == WeaponType.Orb) return TilePalette.FromHex(0x915ad7);
            return TilePalette.FromHex(0xcb8528);
        }

        void WeaponGauge(Rect box, StatsMsg st)
        {
            LocalPlayer lp = V.Local;
            ItemDef w = V.World.UsableWeapon();
            if (w == null)
            {
                Meter(box, 0f, Color.gray, "Unarmed");
                return;
            }
            WeaponType kind = w.Weapon;
            float max = Balance.ResourceMax(st.StatFor(kind));
            float amount;
            string detail = "";
            if (kind == WeaponType.Firearm)
            {
                amount = lp.State.Focus * max;
                float arc = Balance.GunArc(w.GunClass, Balance.PrecisionSurplus(st.Precision, w.Tier), lp.State.Focus);
                detail = "Aim arc  " + arc.ToString("0.0") + "°";
            }
            else if (kind == WeaponType.Orb)
            {
                amount = lp.State.Mana;
                detail = "Bolt  " + Balance.OrbBoltCost(w.Tier) + (w.CanChargeOrb ? "    Cast  " + Balance.OrbCastCost(w.Tier) : "");
            }
            else
            {
                amount = lp.State.Finesse;
                if (w.CanDash) detail = "Dash  " + Balance.DashCost(w.Tier);
            }
            string stat = Balance.StatName(kind);
            Meter(box, amount / max, WeaponColor(kind), stat + "  " + Mathf.FloorToInt(amount) + " / " + max, (int)kind);
            if (Hot(box)) TrainingHint(st, kind, detail);
        }

        void TrainingHint(StatsMsg st, WeaponType kind, string detail)
        {
            int i = (int)kind;
            string family = kind == WeaponType.Orb ? "Orb" : kind == WeaponType.Firearm ? "Firearm" : "Melee";
            _panelHint = family + " training   " + st.ProfXp[i] + " / " + st.ProfNext[i] +
                "\nDeal damage with this weapon type to fill the bar. Each full bar grants +1 " + Balance.StatName(kind) + "."
                + (detail.Length == 0 ? "" : "\n" + detail);
        }

        // Show the weapon's own progress even if its stat requirement is not met.
        void Training(StatsMsg st, ItemDef weapon)
        {
            WeaponType kind = weapon.Weapon;
            if (st == null || kind == WeaponType.None) return;
            float center = 720 + (3 * 51 + 49) * .5f;
            Rect training = At(center - 80, 88, 160, 19);
            int i = (int)kind;
            float progress = st.ProfNext[i] > 0 ? st.ProfXp[i] / (float)st.ProfNext[i] : 0f;
            if (!Hot(training))
            {
                Meter(At(center - 80, 92, 160, 11), progress, WeaponColor(kind), null);
                return;
            }
            int need = Balance.StatRequiredForTier(weapon.Tier);
            string stat = Balance.StatName(kind);
            string progressText = "(" + st.ProfXp[i] + " / " + st.ProfNext[i] + ")";
            if (need > 0) progressText += "    " + stat + " (" + st.StatFor(kind) + " / " + need + ")";
            Meter(training, progress, WeaponColor(kind), progressText);
            _panelHint = stat + " training\nDeal " + st.ProfNext[i] + " damage with " +
                (kind == WeaponType.Orb ? "orbs" : kind == WeaponType.Firearm ? "firearms" : "melee weapons") +
                " to gain 1 " + stat + "." +
                (need > 0 ? "\n" + weapon.Name + " requires " + need + " " + stat + "." : "");
        }

        void InventoryBlock()
        {
            InventoryMsg inv = V.World.Inventory;
            if (inv == null) return;
            for (int i = 0; i < InventoryLayout.EquipCount; i++)
                SlotBox(At(720 + i * 51, 21, 49, 49), i, null);
            bool extra = !inv.Get(InventoryLayout.Bag2).IsEmpty;
            bool summary=V.ShowAllBags || (_g.Dialog!=null && _g.Dialog.Speaker==EntityTypes.Broker);
            if (!summary) for (int i = 0; i < (extra ? 8 : 4); i++)
            {
                int slot = InventoryLayout.FirstItem + i;
                SlotBox(At(943 + (i%4) * 51, extra ? 14 + (i/4)*51 : 21, 49, 49), slot, KeyLabel(inv, slot));
            }
            GearStatus(inv);
            int open = InventoryLayout.OpenItemSlots(inv.Slots), used = 0;
            for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total; i++)
                if (!inv.Get(i).IsEmpty) used++;
            if(summary)
            {
                Type(At(943,13,202,24),"Inventory",Gold,16,TextAnchor.MiddleCenter,false,true);
                Type(At(943,40,202,20),used+" / "+open+" used   ·   "+(open-used)+" free",Ivory,13);
                UI.Rect(At(956,66,176,1),Rule);
                Type(At(943,74,202,18),"Money carried",Muted,12);
                Type(At(943,93,202,22),CashOnHand(),Gold,15,TextAnchor.MiddleCenter,false,true);
            }
            else if (!extra) Type(At(943, 86, 202, 25), used + " / " + open + " slots", Muted, 13);
            DrawActions();
            if (Fallen) return;
            float anchor = At(1043,0,1,1).x;
            if (V.ShowAllBags) BagsWindow(anchor, inv);
            else if(V.ShowClimate) ClimateWindow(anchor);

            HandleSlotInput(Event.current, inv);
        }

        void GearStatus(InventoryMsg inv)
        {
            ItemDef weapon = inv.Weapon.Def;
            string text = weapon != null ? weapon.Name : "Unarmed";
            Color color = Ivory;
            if (weapon != null && weapon.IsWeapon)
            {
                Training(V.World.Stats, weapon);
                if (V.World.UsableWeapon() == null)
                {
                    text = "Requires higher " + Balance.StatName(weapon.Weapon);
                    color = new Color(1f,.52f,.42f);
                }
                else if (weapon.Weapon == WeaponType.Firearm && weapon.Ammo != AmmoType.None)
                {
                    int reserve = 0;
                    ushort id = Items.AmmoItemFor(weapon.Ammo);
                    for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total; i++)
                        if (inv.Get(i).Id == id) reserve += inv.Get(i).Count;
                    float left = V.Local.State.ReloadLeft;
                    text = V.Local.PredictedAmmo + "/" + weapon.AmmoCapacity + "    " + reserve + " " + Items.AmmoName(weapon.Ammo);
                    text += left > 0 ? "    " + left.ToString("0.0") + "s" : (_g.InputMap.State.UsingController ? "    LS Reload" : "    R Reload");
                    if (left > 0 && V.Local.State.ReloadTotal > 0)
                        UI.Rect(At(722, 70, 198 * Mathf.Clamp01(1f - left / V.Local.State.ReloadTotal), 2), Gold);
                }
                else if (weapon.CanDash)
                {
                    float left = V.Local.State.DashCooldown;
                    text += left > 0 ? "    Dash " + left.ToString("0.0") + "s" : "    Dash ready";
                }
            }
            Type(At(720, 71, 202, 18), text, color, 13);
            ItemDef gear = inv.Get(InventoryLayout.Ability).Def;
            string power = "No ability equipped";
            if (gear != null && gear.Ability != GearAbility.None)
            {
                float cd = V.Local.AbilityCooldownLeft;
                power = (_g.InputMap.State.UsingController ? "[Y]  " : "[Shift]  ") + GearAbility.Name(gear.Ability) +
                    (cd > 0f ? "  " + Mathf.CeilToInt(cd) + "s" : " ready");
            }
            Type(At(720, 107, 202, 18), power, Muted, 12);
        }

        // Low-resolution, camera-relative local map. Only sample the current play space.
        const int MapSize = 53;
        readonly Color32[] _pixels = new Color32[MapSize * MapSize];
        Texture2D _map;
        float _refresh;
        BuildingInfo _mappedRoom;

        public void LeaveWorld()
        {
            CancelPointer();
            _mappedRoom = null;
            _refresh = 0f;
            _professionRect = _bagsRect = _chatRect = new Rect();
            _chatScroll = _chatSeen = _chatFocusStep = 0;
            _chatText = "";
            _g.Chat.Clear();
            _g.ChatTotal = 0;
            _g.Notices.Clear();
        }

        void MapBlock()
        {
            ClientWorld w = V.World;
            if (_map == null)
            {
                _map = new Texture2D(MapSize, MapSize, TextureFormat.RGBA32, false);
                _map.filterMode = FilterMode.Point;
                _map.wrapMode = TextureWrapMode.Clamp;
                _map.hideFlags = HideFlags.DontSave;
            }
            if (Event.current.type == EventType.Repaint &&
                (Time.unscaledTime >= _refresh || V.Light.Interior != _mappedRoom))
            {
                _refresh = Time.unscaledTime + .12f;
                _mappedRoom = V.Light.Interior;
                RefreshMap(w);
            }
            GUI.DrawTexture(At(11, 8, 114, 114), Skin.Setting);
            GUI.DrawTexture(At(17, 14, 102, 102), _map);
            Texture2D icon = !w.IsNight ? UI.SunIcon : w.IsFullMoon ? UI.FullMoonIcon : UI.MoonIcon;
            GUI.DrawTexture(At(19, 116, 16, 16), icon);
            int seconds = (int)w.Cycle.SecondsUntilChange(w.Now);
            string phase = !w.IsNight ? "Dusk" : "Dawn";
            Type(At(34, 116, 86, 17), phase + "  " + Clock(seconds), w.IsNight && w.IsFullMoon ? new Color(.7f,.82f,1f) : Ivory, 12);
            if (Hot(At(11, 9, 114, 121)))
                _panelHint = w.Init.InstanceName + "\nDay " + w.Cycle.DayNumber(w.Now) + (w.IsNight && w.IsFullMoon ? "   Full moon" : "")
                    + "    " + phase + " in " + Clock(seconds);
        }

        void RefreshMap(ClientWorld w)
        {
            const int center = MapSize / 2;
            Vector3 right = _g.Cam.transform.right;
            float step = _mappedRoom == null ? 1f : .40f;
            float px = V.PlayerX, pz = V.PlayerZ;
            for (int y = 0; y < MapSize; y++)
                for (int x = 0; x < MapSize; x++)
                {
                    float a = step * (x - center), b = step * (y - center);
                    int tx = Mathf.FloorToInt(px + right.x * a - right.z * b);
                    int tz = Mathf.FloorToInt(pz + right.z * a + right.x * b);
                    _pixels[y * MapSize + x] = MapTile(w, tx, tz);
                }
            foreach (ClientEntity e in w.Entities.Values)
            {
                if (e.IsLocal || e.Dying || e.IsLootBag || e.IsInteractable || e.VanishedUntil > Time.time || !V.Light.IsVisible(e.X, e.Z)) continue;
                float dx = (e.X - px) / step, dz = (e.Z - pz) / step;
                int x = center + Mathf.RoundToInt(dx * right.x + dz * right.z);
                int y = center + Mathf.RoundToInt(dz * right.x - dx * right.z);
                if (x < 1 || x >= MapSize - 1 || y < 1 || y >= MapSize - 1) continue;
                int k = y * MapSize + x;
                _pixels[k] = _pixels[k + 1] = _pixels[k + MapSize] = NameColor(e);
            }
            for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                    if (x*x + y*y <= 5)
                        _pixels[(y + center) * MapSize + x + center] = x*x + y*y <= 2 ? Color.white : Color.black;
            _map.SetPixels32(_pixels);
            _map.Apply(false);
        }

        Color MapTile(ClientWorld w, int x, int z)
        {
            TileMap m = w.Map;
            if (!m.InBounds(x,z) || !m.IsLoadedAt(x,z) ||
                (_mappedRoom == null ? x >= w.MainWidth : !_mappedRoom.InteriorContains(x,z))) return Color.black;
            byte b = m.BlockAt(x,z);
            if (b == BlockType.BuildingDoor || b == BlockType.InteriorExit || b == BlockType.Door) return Gold;
            if (b == BlockType.Tree || b == BlockType.Hedge) return TilePalette.FromHex(0x241a21);
            if (b == BlockType.InteriorWall || b == BlockType.StoneWall || b == BlockType.LumberWall || b == BlockType.BaseWall)
                return TilePalette.FromHex(0x343033);
            BuildingInfo house = w.BuildingAtFootprint(x,z);
            if (house != null && !house.Destroyed) return TilePalette.FromHex(0x8e7260);
            byte g = m.GroundAt(x,z);
            if (g == GroundType.Road) return TilePalette.FromHex(0x49444a);
            Color c = TilePalette.Ground(g) * .79f;
            c.a = 1;
            return c;
        }
    }
}
