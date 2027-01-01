using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public sealed partial class HudUI
    {
        static readonly string[] ActionNames = { "Instance Climate", "Bags and belts  [B]", "Help  [H]", "Menu  [Esc]" };
        Texture2D[] _actions;
        Texture2D _clearing, _pine;

        void DrawActions()
        {
            if (_actions == null)
                _actions = new Texture2D[] {
                    Resources.Load<Texture2D>("HotW/Hud/Climate"),
                    Resources.Load<Texture2D>("HotW/ItemIcons/" + Items.Bag),
                    Resources.Load<Texture2D>("HotW/Hud/Handbook"),
                    Resources.Load<Texture2D>("HotW/Hud/Mechanism")
                };
            for (int i = 0; i < ActionNames.Length; i++)
            {
                Rect r = At(1172 + (i<2?1-i:i%2) * 48, 21 + i / 2 * 51, 44, 44);
                bool active = i==0 ? V.ShowClimate : i == 1 ? V.ShowAllBags : i == 2 ? _g.ShowHelp : _g.ShowMenu;
                bool hot = Hot(r) && (_g.Dialog == null || i==1 && (_g.Dialog.BankStart>=0 || _g.Dialog.Speaker==EntityTypes.Broker)) && _dragFrom < 0;
                GUI.DrawTexture(r, Skin.Setting);
                Tint(InsetBox(r, 4 * _fit), _actions[i], hot || active ? Color.white : new Color(.86f,.81f,.77f));
                if (hot || active) UI.Frame(r, hot ? Ivory : Gold, 1);
                if (!hot) continue;
                _panelHint = ActionNames[i];
                Event e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    if (_g.Dialog!=null)V.ShowAllBags=!V.ShowAllBags; else _g.TogglePanel(i);
                    e.Use();
                }
            }
        }

        Rect TradeBox(float x, float y, float w, float h)
        {
            float s = _professionRect.width / 316;
            return new Rect(_professionRect.x + x*s, _professionRect.y + y*s, w*s, h*s);
        }

        void ClimateWindow(float anchor)
        {
            ClientWorld w=V.World;
            float s=Mathf.Clamp(Mathf.Min((UI.Width-12)/316,(GameBottom-26)/220),.35f,1);
            _professionRect=new Rect(Mathf.Clamp(anchor-158*s,6,UI.Width-316*s-6),GameBottom-220*s-18,316*s,220*s);
            GUI.DrawTexture(_professionRect,Skin.Bags);
            UI.PixelLabel(TradeBox(22,12,272,25),"Instance Climate",Gold,17*s,TextAnchor.MiddleCenter,false,true);
            Rect close=TradeBox(274,12,24,24);
            bool over=close.Contains(_panelPointer);
            UI.PixelLabel(close,"×",over?Ivory:Muted,19*s,TextAnchor.MiddleCenter);
            if(over && Event.current.type==EventType.MouseDown && Event.current.button==0)
            { V.ShowClimate=false; Event.current.Use(); }
            UI.PixelLabel(TradeBox(18,42,280,23),w.Init.InstanceName,Ivory,16*s,TextAnchor.MiddleCenter);
            UI.Rect(TradeBox(30,72,256,1),Rule);
            GUI.DrawTexture(TradeBox(135,82,46,46),w.IsFullMoon?UI.FullMoonIcon:w.IsNight?UI.MoonIcon:UI.SunIcon);
            string phase=w.IsFullMoon?"Full moon":w.IsNight?"Night":"Daylight";
            UI.PixelLabel(TradeBox(15,130,286,22),"Day "+w.Cycle.DayNumber(w.Now)+"   ·   "+phase,Gold,15*s,TextAnchor.MiddleCenter);
            UI.PixelLabel(TradeBox(15,153,286,22),(w.IsNight?"Dawn":"Dusk")+" in "+Clock(Mathf.CeilToInt((float)w.Cycle.SecondsUntilChange(w.Now))),Ivory,14*s,TextAnchor.MiddleCenter);
            UI.PixelLabel(TradeBox(15,178,286,21),"Faction   ·   "+Factions.NameOf(w.MyFaction),Muted,13*s,TextAnchor.MiddleCenter);
        }

        void ProfessionWindow(float anchor)
        {
            StatsMsg stats = V.World.Stats;
            if (stats == null) return;
            float scale = Mathf.Clamp(Mathf.Min((UI.Width-12)/316, (GameBottom-26)/220), .35f, 1);
            _professionRect = new Rect(Mathf.Clamp(anchor-158*scale,6,UI.Width-316*scale-6),
                GameBottom-220*scale-18, 316*scale, 220*scale);
            bool learned = stats.Forestry > 0;
            bool started = learned || stats.ForestryXp > 0;
            if (_pine == null) _pine = Resources.Load<Texture2D>("HotW/Hud/Pine");
            if (_clearing == null) _clearing = Resources.Load<Texture2D>("HotW/Hud/Forestry");
            GUI.DrawTexture(_professionRect, started ? _clearing : Skin.Bags);
            UI.PixelLabel(TradeBox(28,12,260,24), "Professions", Gold, 16*scale, TextAnchor.MiddleCenter, false, true);
            Rect close = TradeBox(273,12,26,24);
            bool hot = close.Contains(_panelPointer);
            UI.PixelLabel(close,"×",hot ? Ivory : Muted,19*scale,TextAnchor.MiddleCenter);
            Event e = Event.current;
            if (hot && e.type == EventType.MouseDown && e.button == 0 && _dragFrom < 0)
            {
                V.ShowClimate = false;
                e.Use();
            }
            if (!started)
            {
                UI.PixelLabel(TradeBox(14,97,288,24),"No professions learned",Muted,15*scale,TextAnchor.MiddleCenter);
                return;
            }

            // Progress is visible from the first point. Only learned trades get a tab.
            if (learned)
            {
                Rect tab = TradeBox(22,39,121,31);
                UI.Rect(tab,new Color(.1f,.05f,.03f,.88f));
                UI.Frame(tab,Bronze,1);
            }
            GUI.DrawTexture(TradeBox(25,42,26,26),_pine);
            UI.PixelLabel(TradeBox(51,40,88,29),"Forestry",Ivory,14*scale,TextAnchor.MiddleCenter,false,true);
            UI.PixelLabel(TradeBox(158,40,134,29),"Rank " + stats.Forestry,Gold,15*scale,TextAnchor.MiddleRight,false,true);
            int need = Balance.ForestryToNext(stats.Forestry);
            Meter(TradeBox(22,69,272,24),stats.ForestryXp/(float)need,WeaponColor(WeaponType.Melee),
                stats.ForestryXp + " / " + need + " XP", (int)WeaponType.Melee);
        }
    }
}
