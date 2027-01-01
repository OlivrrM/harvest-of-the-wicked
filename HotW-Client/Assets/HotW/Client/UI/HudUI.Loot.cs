using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public sealed partial class HudUI
    {
        Texture2D _storage, _lootSeals, _woodSeal, _secondary;
        ItemStack _hoverItem;
        GUIStyle _itemText;
        int _lootId, _lootFirst, _lootCursor;
        static readonly Color Ink = TilePalette.FromHex(0x110e10);
        static readonly Color Rule = TilePalette.FromHex(0x473528);

        static Rect InsetBox(Rect r, float n)
        {
            return new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        }

        // Eight dim 32px illustrations, ordered by gear slot, container type and pocket state.
        void StorageMark(Rect r, int index, Color tint)
        {
            if (_storage == null) _storage = Resources.Load<Texture2D>("HotW/Hud/Storage");
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(r, _storage, new Rect((index%4)*.25f, (1-index/4)*.5f, .25f, .5f));
            GUI.color = old;
        }

        static string ItemKind(ItemDef d)
        {
            string kind = Items.CategoryName(d);
            if (d.IsWeapon || d.IsGear) kind += "   ·   Tier " + d.Tier;
            if (d.StarterOnly) kind += "   ·   Starter";
            if (d.IsContainer) kind += "   ·   +" + d.ContainerSlots + " slots";
            if (d.Category == ItemCategory.Cartridge) kind = "Game cartridge";
            return string.IsNullOrEmpty(kind) ? d.Category.ToString() : kind;
        }

        // Text wraps at the actual raster width. Use HUD units only for the image and headings.
        // Quality is independent of the progression tier. Standard keeps the
        // existing metalwork untouched. Other tints follow the preview page.
        static Color QualityInk(ItemDef item)
        {
            switch(item.Quality)
            {
                case ItemQuality.Custom: return TilePalette.FromHex(item.QualityColor);
                case ItemQuality.Standard:
                default: return Gold;
            }
        }

        static float PrimaryDps(ItemDef d,StatsMsg stats)
        {
            double mean=(d.DamageMin+d.DamageMax)*.5;
            if (d.Weapon==WeaponType.Orb)
            {
                double sum=0;
                for(int i=d.DamageMin;i<=d.DamageMax;i++) sum+=Balance.OrbBoltDamage(i);
                mean=sum/(1+d.DamageMax-d.DamageMin);
            }
            return (float)(mean+(stats==null ? 0 : stats.Lethality))/Mathf.Max(.01f,Balance.AttackCooldown(d,stats==null ? 0 : stats.Haste));
        }

        void ItemCard(ItemStack stack)
        {
            if (Event.current.type != EventType.Repaint) return;
            ItemDef d = stack.Def;
            if (d == null) return;
            StatsMsg stats = V.World.Stats;
            string detail = d.IsContainer ? "" : Items.Describe(stack, stats, true);
            int action = d.CanDash ? 0 : d.CanChargeOrb ? 1 : d.Weapon == WeaponType.Firearm ? 2 : -1;
            string command = action == 0 ? "DASH  ·  Right-click" : action == 1 ? "CAST  ·  Hold right-click" : "AIM  ·  Hold right-click";
            string cost = action == 0 ? Balance.DashCooldownFor(d.Cooldown).ToString("0.##") + "s cooldown  ·  " + Balance.DashCost(d.Tier) + " Finesse" :
                action == 1 ? Balance.CastDuration(d,stats == null ? 0 : stats.Haste).ToString("0.##") + "s standing still  ·  " + Balance.OrbCastCost(d.Tier) + " Invocation" :
                "Stand still for the tightest spread.";
            string note = d.Description ?? "";
            int need = d.IsWeapon ? Balance.StatRequiredForTier(d.Tier) : 0;
            bool missing = need > 0 && stats != null && stats.StatFor(d.Weapon) < need;
            string req = need > 0 ? "Requires " + need + " " + Balance.StatName(d.Weapon) : "";
            if (d.IsTool && Balance.ForestryRequired(d.Tier) > 0)
            {
                int rank = Balance.ForestryRequired(d.Tier);
                req += (need > 0 ? "  ·  " : "Requires ") + rank + " Forestry";
                missing |= stats != null && stats.Forestry < rank;
            }
            if (_itemText == null)
            {
                _itemText = new GUIStyle(UI.LabelSmall);
                _itemText.richText = false;
                _itemText.padding = new RectOffset();
            }
            float s = UI.Scale;
            float width = Mathf.Round(Mathf.Min(UI.Width*s - 10, Mathf.Max(250, 302*s)));
            float pad = Mathf.Round(Mathf.Max(9, 12*s));
            float inner = width - pad*2;
            float head = Mathf.Round(Mathf.Max(40, 48*s));
            float extra = Mathf.Round(Mathf.Max(8,10*s));
            float dh, nh, rh, h, ah = 0, ch = 0;
            float icon = Mathf.Round(Mathf.Max(16,16*s));
            int size = Mathf.Max(13, Mathf.RoundToInt(15*s));
            do
            {
                _itemText.fontSize = size;
                dh = TextHeight(detail, inner);
                nh = TextHeight(note, inner);
                rh = TextHeight(req, inner);
                h = head + 2*pad + (dh+rh > 0 ? dh+rh+extra : 0) + (nh > 0 ? nh+extra : 0);
                if (action >= 0)
                {
                    ah = Mathf.Max(icon,TextHeight(command,inner-icon-6));
                    ch = TextHeight(cost,inner);
                    h += extra + ah + ch;
                }
                if (h <= UI.Height*s - 8 || size <= 10) break;
                size--;
            } while (true);

            float x = _panelPointer.x*s + 17*s;
            if (x + width > UI.Width*s - 5) x = _panelPointer.x*s - width - 17*s;
            bool besideLoot = _g.Dialog != null && _g.Dialog.Loot != LootSource.None &&
                _dialogRect.Contains(_panelPointer) && (UI.Width - _dialogRect.xMax - 14)*s >= width;
            if (besideLoot) x = (_dialogRect.xMax + 9)*s;
            x = Mathf.Round(Mathf.Clamp(x, 5, UI.Width*s - width - 5));
            float y = Mathf.Round(Mathf.Max(4, Mathf.Min(GameBottom - 6, _panelPointer.y + 12)*s - h));
            if (besideLoot) y = Mathf.Round(Mathf.Max(4, Mathf.Min((_panelPointer.y-24)*s,GameBottom*s-6-h)));
            Rect box = new Rect(x/s,y/s,width/s,h/s);
            UI.Rect(new Rect(box.x+3,box.y+4,box.width,box.height),new Color(0,0,0,.59f));
            UI.Rect(box, Ink);
            Color quality = QualityInk(d);
            bool standard = d.Quality == ItemQuality.Standard;
            UI.Frame(box,standard ? Bronze : Color.Lerp(Bronze,quality,.44f),1/s);
            UI.Frame(InsetBox(box,3/s),Rule,1/s);
            x += pad;
            y += pad;
            Rect art = new Rect(x/s,y/s,head/s,head/s);
            GUI.DrawTexture(art,Skin.Setting);
            UI.Item(art,stack);
            if(!standard) UI.Frame(art,Color.Lerp(Bronze,quality,.63f),1/s);
            Rect title = new Rect(art.xMax+9,art.y,(inner-head)/s-9,art.height*.55f);
            UI.PixelLabel(title,d.Name,quality,Mathf.Max(17,14/s),TextAnchor.MiddleLeft,bold:true);
            title.y += title.height;
            title.height = art.height*.45f;
            if(d.IsWeapon)
            {
                Rect rate=new Rect(title.xMax-88,title.y,88,title.height);
                UI.PixelLabel(rate,PrimaryDps(d,stats).ToString("0.##")+" DPS",Ivory,Mathf.Max(13,11/s),TextAnchor.MiddleRight);
                title.width-=92;
            }
            UI.PixelLabel(title,ItemKind(d),Muted,Mathf.Max(13,11/s),TextAnchor.MiddleLeft);
            y += head;
            Matrix4x4 old = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                if (dh+rh > 0)
                {
                    UI.Rect(new Rect(x,y+Mathf.Floor(extra/2),inner,1),Rule);
                    y += extra;
                    CardLine(x,ref y,inner,rh,req,missing ? new Color(1,.43f,.36f) : Bonus);
                    CardLine(x,ref y,inner,dh,detail,d.IsGear && d.Ability == GearAbility.None ? Bonus : Ivory);
                }
                if (action >= 0)
                {
                    UI.Rect(new Rect(x,y+Mathf.Floor(extra/2),inner,1),new Color(.16f,.24f,.32f));
                    y += extra;
                    if (_secondary == null) _secondary = Resources.Load<Texture2D>("HotW/Hud/Secondary");
                    GUI.DrawTextureWithTexCoords(new Rect(x,Mathf.Round(y+(ah-icon)*.5f),icon,icon),_secondary,
                        new Rect(action/3f,0,1f/3f,1));
                    CardLine(x+icon+6,ref y,inner-icon-6,ah,command,new Color(.56f,.81f,1f));
                    CardLine(x,ref y,inner,ch,cost,new Color(.72f,.82f,.93f));
                }
                if (nh > 0)
                {
                    UI.Rect(new Rect(x,y+Mathf.Floor(extra/2),inner,1),Rule);
                    y += extra;
                    CardLine(x,ref y,inner,nh,note,Muted);
                }
            }
            finally { GUI.matrix = old; }
        }

        float TextHeight(string text, float width)
        {
            return text.Length == 0 ? 0 : Mathf.Ceil(_itemText.CalcHeight(new GUIContent(text),width));
        }

        void CardLine(float x, ref float y, float width, float height, string text, Color color)
        {
            if (height == 0) return;
            _itemText.normal.textColor = color;
            GUI.Label(new Rect(x,y,width,height),text,_itemText);
            y += height;
        }

        bool LootClick(Rect r)
        {
            Event e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(_panelPointer)) return false;
            e.Use();
            return true;
        }

        bool LootButton(Rect r, string text, bool focus, bool close)
        {
            bool hot = r.Contains(_panelPointer) || focus;
            UI.Rect(r,close ? TilePalette.FromHex(0x541616) : Ink);
            UI.Frame(r,hot ? Gold : Bronze,1);
            UI.Frame(InsetBox(r,2),Rule,1);
            UI.PixelLabel(r,text,hot ? Ivory : Gold,close ? 18 : 15,bold:true);
            return LootClick(r);
        }

        void MillWindow(DialogMsg d)
        {
            int choices = d.Options.Count-1;
            float w = Mathf.Min(UI.Width-24,320), h = choices == 0 ? 147 : 188;
            float x = Mathf.Round((UI.Width-w)*.5f), y = Mathf.Max(6,Mathf.Round((GameBottom-h)*.5f));
            _dialogRect = new Rect(x,y,w,h);
            GUI.DrawTexture(_dialogRect,Skin.Bags);
            UI.Frame(InsetBox(_dialogRect,6),Rule,1);
            UI.Rect(InsetBox(_dialogRect,10),new Color(.044f,.03f,.032f,.89f));
            UI.PixelLabel(new Rect(x+12,y+10,w-24,32),d.Title,Gold,18,bold:true);
            if (LootButton(new Rect(x+w-38,y+12,26,26),"X",false,true)) _g.ChooseDialog(choices);
            UI.Rect(new Rect(x+14,y+42,w-28,1),Bronze);
            for (int i=0;i<2;i++)
            {
                Rect icon = new Rect(x+21+i*(w-86),y+55,44,44);
                GUI.DrawTexture(icon,Skin.Socket);
                UI.Item(icon,ItemStack.Of(i==0 ? Items.Log : Items.Lumber,1));
            }
            UI.PixelLabel(new Rect(x+66,y+53,w-132,26),"2 Wood   /   1 Plank",Ivory,15,bold:true);
            UI.PixelLabel(new Rect(x+66,y+78,w-132,20),"Circular saw",Bronze,13);
            string[] lines = d.Text.Split('\n');
            UI.PixelLabel(new Rect(x+10,y+106,w-20,24),lines[lines.Length-1],Ivory,14);
            for (int i=0;i<choices;i++)
            {
                float width = (w-27)/choices;
                if (LootButton(new Rect(x+13+i*width,y+139,width-2,33),d.Options[i],false,false)) _g.ChooseDialog(i);
            }
        }

        public int FullLoot;
        public float FullUntil;
        void LootWindow(DialogMsg d)
        {
            int n = d.Contents.Count;
            if (_lootId != d.NpcId)
            {
                _lootId = d.NpcId;
                _lootFirst = 0;
                _lootCursor = -1;
            }
            if (_lootCursor > n) _lootCursor = -1;
            const float row = 52;
            int shown = Mathf.Clamp(Mathf.FloorToInt((GameBottom-130)/row),1,6);
            shown = Mathf.Min(shown,n);
            float h = 108 + row*shown, w = Mathf.Min(302,UI.Width-34);
            float x = Mathf.Floor((UI.Width-w)/2), y = Mathf.Max(17,Mathf.Floor((GameBottom-h)/2));
            _dialogRect = new Rect(x-12,y-11,w+12,h+11);
            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && _dialogRect.Contains(_panelPointer))
            {
                _lootFirst += e.delta.y > 0 ? 1 : -1;
                _lootCursor = -1;
                e.Use();
            }
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.UpArrow)
                {
                    _lootCursor = e.keyCode == KeyCode.DownArrow ? (_lootCursor+1)%(n+1) :
                        _lootCursor <= 0 ? n : _lootCursor-1;
                    if (_lootCursor < n) _lootFirst = Mathf.Clamp(_lootFirst,_lootCursor-shown+1,_lootCursor);
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    _g.ChooseDialog(_lootCursor < 0 ? n : Mathf.Min(_lootCursor,n));
                    e.Use();
                }
            }
            _lootFirst = Mathf.Clamp(_lootFirst,0,n-shown);
            Rect panel = new Rect(x,y,w,h);
            UI.Rect(new Rect(x+3,y+4,w,h),new Color(0,0,0,.72f));
            GUI.DrawTexture(panel,Skin.Bags);
            UI.Frame(InsetBox(panel,6),Rule,1);
            UI.Rect(new Rect(x+9,y+9,w-18,35),new Color(.04f,.024f,.025f,.8f));
            UI.Rect(new Rect(x+9,y+44,w-18,1),Bronze);
            if (_lootSeals == null) _lootSeals = Resources.Load<Texture2D>("HotW/Hud/LootSeals");
            if (d.Loot == LootSource.Timber)
            {
                if (_woodSeal == null) _woodSeal = Resources.Load<Texture2D>("HotW/Hud/WoodSeal");
                GUI.DrawTexture(new Rect(x-11,y-10,63,63),_woodSeal);
            }
            else GUI.DrawTextureWithTexCoords(new Rect(x-11,y-10,63,63),_lootSeals,
                new Rect(((int)d.Loot-1)/3f,0,1f/3,1));
            bool full=FullLoot==d.NpcId && Time.unscaledTime<FullUntil;
            UI.PixelLabel(new Rect(x+59,y+9,w-105,35),full?"Inventory full":d.Title,full?new Color(1,.42f,.27f):Gold,17,TextAnchor.MiddleLeft,bold:true);
            if (LootButton(new Rect(x+w-38,y+13,26,26),"X",false,true)) _g.ChooseDialog(n+1);

            for (int i=0; i<shown; i++)
            {
                int index = _lootFirst+i;
                ItemStack stack = d.Contents[index];
                ItemDef item = stack.Def;
                Rect line = new Rect(x+12,y+51+i*row,w-24,row-2);
                bool hover = line.Contains(_panelPointer);
                if (hover) _hoverItem = stack;
                bool active = hover || index == _lootCursor;
                UI.Rect(line,active ? TilePalette.FromHex(0x35251e) : Ink);
                UI.Frame(line,active ? Gold : Rule,1);
                Rect icon = new Rect(line.x+2,line.y+2,46,46);
                GUI.DrawTexture(icon,Skin.Socket);
                UI.Item(icon,stack);
                if (item != null)
                {
                    Rect name = new Rect(line.x+56,line.y+3,line.width-65,25);
                    UI.PixelLabel(name,item.Name,active ? Gold : Ivory,15,TextAnchor.MiddleLeft,bold:true);
                    name.y += 21;
                    name.height = 21;
                    UI.PixelLabel(name,ItemKind(item),Muted,13,TextAnchor.MiddleLeft);
                }
                if (LootClick(line)) _g.ChooseDialog(index);
            }
            float bottom = y+h-46;
            bool pages = n>shown;
            if (pages)
            {
                if (LootButton(new Rect(x+13,bottom,29,32),"<",false,false)) _lootFirst = Mathf.Max(0,_lootFirst-shown);
                if (LootButton(new Rect(x+98,bottom,29,32),">",false,false)) _lootFirst = Mathf.Min(n-shown,_lootFirst+shown);
                UI.PixelLabel(new Rect(x+43,bottom,54,32),(_lootFirst+1)+"–"+(_lootFirst+shown)+"/"+n,Ivory,12);
            }
            float start = pages ? 136 : 13;
            if (LootButton(new Rect(x+start,bottom,w-start-13,32),"Take all",_lootCursor==n,false))
                _g.ChooseDialog(n);
        }
    }
}
