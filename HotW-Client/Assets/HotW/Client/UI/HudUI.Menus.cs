using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public sealed partial class HudUI
    {
        Texture2D _menuArt, _helpArt, _plates;
        int _helpPage;

        // Layout and hit tests share logical coordinates even on the reduced HUD pass.
        struct Folio
        {
            public Rect Bounds;
            public float Scale;
            public Folio(float width, float height, float available)
            {
                Scale = Mathf.Clamp(Mathf.Min((UI.Width-14)/width, (available-14)/height), .2f, 1f);
                Bounds = new Rect((UI.Width-width*Scale)/2, (available-height*Scale)/2, width*Scale, height*Scale);
            }
            public Rect Box(float x, float y, float w, float h)
            {
                return new Rect(Bounds.x+x*Scale,Bounds.y+y*Scale,w*Scale,h*Scale);
            }
            public void Text(float x, float y, float w, float h, string caption, Color color,
                int size=14, TextAnchor align=TextAnchor.MiddleCenter, bool bold=false)
            {
                UI.PixelLabel(Box(x,y,w,h),caption,color,size*Scale,align,false,bold);
            }
        }

        void OpenFolio(Folio f, Texture2D art, string title)
        {
            if (_plates == null) _plates = Resources.Load<Texture2D>("HotW/Hud/MenuPlates");
            Rect r = f.Bounds;
            UI.Rect(new Rect(r.x+2,r.y+4,r.width,r.height),new Color(0,0,0,.58f));
            if (Skin.Backdrop == null)
            {
                GUI.DrawTexture(r,Skin.Iron);
                UI.Frame(r,Bronze,2*f.Scale);
            }
            else GUI.DrawTexture(r,art);
            float width = r.width/f.Scale, mid = width*.5f;
            for (int side=-1;side<=1;side+=2)
            {
                float x = mid + side*66;
                UI.Rect(f.Box(side<0?x-33:x+5,34,28,1),Bronze);
                UI.Rect(f.Box(x-1,33,3,3),Gold);
            }
            f.Text(mid-65,17,130,34,title,Gold,19,TextAnchor.MiddleCenter,true);
        }

        bool Plate(Folio f, float x, float y, float width, string caption, bool selected=false)
        {
            Rect r=f.Box(x,y,width,32);
            bool hot=r.Contains(_panelPointer);
            bool held=hot && Input.GetMouseButton(0);
            int row=held || hot ? 2 : selected ? 1 : 0;
            // Preserve the bevel and both studs at every button width.
            float v=(2-row)/3f;
            float edge=16*f.Scale;
            GUI.DrawTextureWithTexCoords(new Rect(r.x,r.y,edge,r.height),_plates,new Rect(0,v,16f/212,1f/3));
            GUI.DrawTextureWithTexCoords(new Rect(r.x+edge,r.y,r.width-2*edge,r.height),_plates,new Rect(16f/212,v,180f/212,1f/3));
            GUI.DrawTextureWithTexCoords(new Rect(r.xMax-edge,r.y,edge,r.height),_plates,new Rect(196f/212,v,16f/212,1f/3));
            f.Text(x+14,y+(held?1:0),width-28,32,caption,hot ? Color.white : selected ? Gold : Ivory,14,TextAnchor.MiddleCenter,selected);
            return UI.MenuButton(r);
        }

        void SettingRow(Folio f,int y,string title,ref float value,int min,int max)
        {
            int pct=Mathf.RoundToInt(value*100);
            f.Text(30,y,87,28,title,Ivory,14,TextAnchor.MiddleLeft);
            f.Text(146,y,74,28,pct+"%",Gold);
            int step=ScaleKey(f,118,y,"−",pct>min)?-10:ScaleKey(f,220,y,"+",pct<max)?10:0;
            if(step==0) return;
            value=Mathf.Clamp(pct+step,min,max)*.01f;
            AudioListener.volume=_g.Settings.Master;
            _g.Settings.Save();
        }

        bool ScaleKey(Folio f, float x,int y, string symbol, bool enabled)
        {
            Rect box=f.Box(x,y+1,28,26);
            bool hover=enabled && box.Contains(_panelPointer);
            UI.Rect(box,Ink);
            UI.Frame(box,hover ? Gold : enabled ? Bronze : Rule,1);
            f.Text(x,y,28,26,symbol,hover ? Ivory : enabled ? Gold : Bronze,18);
            return enabled && UI.MenuButton(box);
        }

        void Menu()
        {
            if (_menuArt==null) _menuArt=Resources.Load<Texture2D>("HotW/Hud/MenuForest");
            Folio f=new Folio(284,344,GameBottom);
            _menuRect=f.Bounds;
            if (_g.ShowSettings)
            {
                OpenFolio(f,_menuArt,"Settings");
                ClientSettings cfg=_g.Settings;
                SettingRow(f,79,"UI scale",ref cfg.UiScale,60,250);
                SettingRow(f,125,"Master",ref cfg.Master,0,100);
                SettingRow(f,171,"Effects",ref cfg.Effects,0,100);
                SettingRow(f,217,"Ambience",ref cfg.Environment,0,100);
                if (Plate(f,36,282,212,"Back")) _g.ShowSettings=false;
                return;
            }
            OpenFolio(f,_menuArt,"Game Menu");
            if (Plate(f,36,67,212,"Resume",true)) _g.ShowMenu=false;
            if (Plate(f,36,106,212,"Help")) _g.TogglePanel(2);
            if (Plate(f,36,145,212,"Settings")) _g.ShowSettings=true;
            if (Plate(f,36,204,212,"Leave realm")) _g.LeaveWorld();
            if (Plate(f,36,243,212,"Log out")) { _g.Logout(); return; }
            if (Plate(f,36,282,212,"Quit game")) Application.Quit();
        }

        // Alternating label and binding.
        static readonly string[] KeysLeft = {
            "Move","W A S D", "Rotate","Q / E", "Zoom","Wheel", "Reset view","X",
            "Look ahead","Tab", "Interact","F", "Use slot","1 – 9", "Bags","B"
        };
        static readonly string[] KeysRight = {
            "Attack","Left click", "Dash, aim, cast","Right click", "Reload","R", "Pistol whip","V",
            "Ability","Shift", "Chat","Enter / Slash", "Hide UI","F1", "Debug","F3", "Help / Menu","H / Esc"
        };
        static readonly string[] PadLeft = {
            "Move","Left stick", "Aim","Right stick", "Rotate","LB / RB", "Reset view","Right stick click",
            "Interact","A", "Cancel","B", "Bags","Back", "Menu","Start"
        };
        static readonly string[] PadRight = {
            "Attack","RT", "Dash, aim, cast","LT", "Reload","Left stick click", "Pistol whip","X", "Ability","Y"
        };

        void Bindings(Folio f, float x, string[] list)
        {
            for (int i=0;i<list.Length;i+=2)
            {
                int y=100+13*i;
                if (i>0) UI.Rect(f.Box(x,y,221,1),Rule);
                f.Text(x,y,116,26,list[i],Ivory,14,TextAnchor.MiddleLeft);
                f.Text(x+116,y,105,26,list[i+1],Gold,14,TextAnchor.MiddleRight,true);
            }
        }

        void Help()
        {
            if (_helpArt==null) _helpArt=Resources.Load<Texture2D>("HotW/Hud/HelpForest");
            Folio f=new Folio(560,386,GameBottom);
            _helpRect=f.Bounds;
            OpenFolio(f,_helpArt,"Help");
            if (Plate(f,130,53,146,"Keyboard",_helpPage==0)) _helpPage=0;
            if (Plate(f,284,53,146,"Controller",_helpPage==1)) _helpPage=1;
            UI.Rect(f.Box(25,94,510,246),new Color(.045f,.025f,.035f,.68f));
            UI.Frame(f.Box(25,94,510,246),Rule,1);
            {
                UI.Rect(f.Box(280,108,1,217),Bronze);
                Bindings(f,42,_helpPage==0 ? KeysLeft : PadLeft);
                Bindings(f,297,_helpPage==0 ? KeysRight : PadRight);
            }
            if (Plate(f,207,343,146,_g.HelpFromMenu ? "Back" : "Close")) _g.TogglePanel(2);
        }
    }
}
