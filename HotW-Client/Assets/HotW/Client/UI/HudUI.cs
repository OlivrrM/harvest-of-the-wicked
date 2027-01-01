using System.Text;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// In-game interface. Following the design's Doom idea, a status panel fills the bottom of the screen
    /// and the world renders above it. Debug values are shown on screen as the design asks (F3 for more).
    /// </summary>
    public sealed partial class HudUI
    {
        public const float PanelHeight = 140f;
        const float Slot = 48f;

        readonly GameClient _g;
        public bool ChatOpen;
        string _chatText = "";
        /// <summary>Chat focus steps: 1 = focus the field, 2+ = put the caret after the text once focused.</summary>
        int _chatFocusStep;
        /// <summary>The '/' that opened the chat arrives again as a character event; it must not be typed twice.</summary>
        bool _swallowSlash;
        int _dragFrom = -1;
        int _hoverSlot = -1;
        Rect _professionRect, _dialogRect, _menuRect, _helpRect, _bagsRect, _chatRect;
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
            get { return Mathf.Clamp01(PanelHeight * UI.ScreenScale / Mathf.Max(1f, Screen.height)); }
        }

        public void CancelPointer()
        {
            ChatOpen = false;
            _dragFrom = _hoverSlot = -1;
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
            if (V != null && V.ShowClimate && _professionRect.Contains(m)) return true;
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
            TimberMark();
            if(V.AtFire && _g.Dialog==null && !_g.ShowMenu && !_g.ShowHelp)
                Caption(new Rect(0,GameBottom-100,UI.Width,22),"The Cinder Maw  ·  Drop items in to dispose of them",new Color(1,.65f,.32f),15,true);
            Popups();
            LootLabels();
            if(V.AbilityHint!=null && _g.Dialog==null && !_g.ShowHelp && !_g.ShowMenu)
                Caption(new Rect(UI.Width*.5f-134,GameBottom-95,268,22),V.AbilityHint,Ivory,15,true);
            Notices();
            if (_g.Dialog==null && !_g.ShowHelp && !_g.ShowMenu && !ChatOpen && !V.ShowAllBags && !V.ShowClimate)
            {
                if(V.Local.Initialized && V.Local.State.CastProgress>.001f) CastBar();
                else Prompts();
            }
            Chat();
            _hoverItem = new ItemStack();
            PrepareSpeech(_g.Dialog);
            Panel();
            if (_g.Dialog != null) DialogWindow();
            else _lootId = 0;
            if (_g.ShowHelp) Help();
            if (_g.ShowMenu) Menu();
            if (!_hoverItem.IsEmpty && _shelfDrag<0 && _dragFrom < 0 && !_g.ShowHelp && !_g.ShowMenu) ItemCard(_hoverItem);
            DragGhost();
            if (_g.ShowDebug && V != null) SmallDebug();
        }

        Texture2D _knot;
        void TimberMark()
        {
            if (Time.time > V.MarkUntil || V.TreeLeft <= 0 || V.World.Map == null) return;
            ItemDef w = V.World.UsableWeapon();
            int x = V.TreeX, z = V.TreeZ;
            float dx = x+.5f-V.PlayerX, dz = z+.5f-V.PlayerZ;
            if (w == null || !w.IsTool || dx*dx+dz*dz > 9f || V.World.Map.BlockAt(x,z) != BlockType.Tree) return;
            bool visible;
            Vector2 p = ToGui(new Vector3(x+.5f,1.35f,z+.5f),out visible);
            if (!visible) return;
            float fraction = V.TreeLeft/(float)TileDefs.Block(BlockType.Tree).MaxHp;
            Rect rail = new Rect(Mathf.Round(p.x)-35,Mathf.Round(p.y)-4,70,8);
            UI.Rect(rail, new Color(.043f,.028f,.024f,.94f));
            UI.Frame(rail,new Color(.52f,.37f,.23f),1);
            UI.Rect(new Rect(rail.x+2,rail.y+2,Mathf.Ceil(66*fraction),4), new Color(.82f,.55f,.27f));
            float mx,mz;
            MeleeSim.Mark(x,z,V.TreeLeft,out mx,out mz);
            Vector2 dot = ToGui(new Vector3(mx,InputMapper.AimPlaneHeight,mz),out visible);
            // Stamp the fresh cut once, then let it breathe without moving the aim point.
            float age = Time.time - V.MarkTime;
            float snap = Mathf.Exp(-14*age);
            float beat = Mathf.Sin(5.4f*age);
            float diameter = Mathf.Max(12,.78f*MeleeSim.MarkRadius*Screen.height/(_g.Cam.orthographicSize*UI.ScreenScale));
            diameter = Mathf.Round(diameter * (1 + .42f*snap*Mathf.Cos(age*24) + .046f*beat));
            if (_knot == null) _knot = Resources.Load<Texture2D>("HotW/Hud/Knot");
            Color prior = GUI.color;
            GUI.color = new Color(1,1,1,Mathf.Min(1,.88f+.07f*beat+.2f*snap)*Mathf.Clamp01((V.MarkUntil-Time.time)*3));
            GUI.DrawTexture(new Rect(Mathf.Round(dot.x-diameter*.5f),Mathf.Round(dot.y-diameter*.5f),diameter,diameter),_knot);
            GUI.color = prior;
        }

        float GameBottom { get { return UI.Height - PanelHeight; } }

        Vector2 ToGui(Vector3 world, out bool visible)
        {
            Vector3 sp = _g.Cam.WorldToScreenPoint(world);
            visible = sp.z > 0f;
            return new Vector2(sp.x / UI.ScreenScale, (Screen.height - sp.y) / UI.ScreenScale);
        }

        Color NameColor(ClientEntity e)
        {
            ClientWorld w = V.World;
            if (e.IsLocal || e.Faction == w.MyFaction) return new Color(.74f,.87f,.59f);
            if (e.IsLootBag || e.Faction == FactionId.None) return Ivory;
            if ((e.Def == null || !e.Def.RetaliateOnly) && Factions.IsHostile(e.Faction,w.MyFaction,w.Rep)) return new Color(1f,.5f,.39f);
            return Gold;
        }

        // One point-sampled strip per step. Fixed thresholds erase the lost
        // section in place without moving its edges or drawing each dot separately.
        static Texture2D _hitMask;
        const int MaskWidth=128;
        static Texture2D HitMask()
        {
            if(_hitMask!=null) return _hitMask;
            int[] order={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
            Color32[] pixels=new Color32[MaskWidth*128];
            for(int n=1;n<=14;n++)
                for(int y=0;y<5;y++)
                    for(int x=0;x<MaskWidth;x++)
                        if(order[(x&3)+4*(y&3)]<n)
                            pixels[(n*8+4-y)*MaskWidth+x]=new Color32(250,184,102,255);
            _hitMask=new Texture2D(MaskWidth,128,TextureFormat.RGBA32,false);
            _hitMask.filterMode=FilterMode.Point;
            _hitMask.wrapMode=TextureWrapMode.Clamp;
            _hitMask.SetPixels32(pixels);
            _hitMask.Apply(false,true);
            return _hitMask;
        }

        // The fill always ends at current HP, including the frame of the hit.
        static void FieldBar(Rect r,float fill,Color ink,ClientEntity health=null)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float x=Mathf.Round(r.x),y=Mathf.Round(r.y),h=r.height,w=r.width;
            UI.Rect(new Rect(x-1,y-1,w+2,h+2),new Color(.012f,.006f,.009f,.89f));
            UI.Rect(new Rect(x,y,w,h),Rule);
            UI.Rect(new Rect(x+1,y+1,w-2,h-2),Ink);
            float width=Mathf.Round(Mathf.Clamp01(fill)*(w-4));
            if(fill>0) width=Mathf.Max(1,width);
            if(health!=null && health.HpBeforeHit>fill)
            {
                float age=Time.time-(float)health.LastHitTime;
                float lost=Mathf.Round(health.HpBeforeHit*(w-4))-width;
                if(age>=0 && age<.30f && lost>0)
                {
                    int step=Mathf.CeilToInt(14*(1-age/.30f));
                    GUI.DrawTextureWithTexCoords(new Rect(x+2+width,y+1,lost,h-2),HitMask(),
                        new Rect(width/MaskWidth,step/16f,lost/MaskWidth,5/128f));
                }
            }
            if(width>0)
            {
                UI.Rect(new Rect(x+2,y+1,width,h-2),ink);
                UI.Rect(new Rect(x+2,y+1,width,1),Color.Lerp(ink,Ivory,.46f));
                UI.Rect(new Rect(x+2,y+h-2,width,1),ink*.62f);
            }
            if(h>=7)
            {
                UI.Rect(new Rect(x,y+1,1,h-2),Bronze);
                UI.Rect(new Rect(x+w-1,y+1,1,h-2),Bronze);
            }
        }

        static void Caption(Rect r,string text,Color color,int size=14,bool bold=false)
        {
            UI.PixelLabel(r,text,color,size,bold:bold,outline:true);
        }

        void Prompt(float y,string key,string text,Color color)
        {
            float width=Mathf.Min(UI.Width-26,Mathf.Clamp(55+text.Length*8,155,387));
            Rect r=new Rect(Mathf.Round((UI.Width-width)*.5f),Mathf.Round(y),width,29);
            UI.Rect(r,new Color(.034f,.019f,.022f,.92f));
            UI.Frame(r,Rule,1);
            UI.Rect(new Rect(r.x+9,r.y,r.width-18,1),Bronze);
            Rect cap=new Rect(r.x+4,r.y+4,25,21);
            UI.Rect(cap,new Color(.18f,.107f,.072f));
            UI.Frame(cap,Bronze,1);
            UI.PixelLabel(cap,key,Gold,14,bold:true);
            UI.PixelLabel(new Rect(r.x+32,r.y+1,r.width-37,27),text,color,15,bold:true);
        }

        // Draw loot names last and only in clear space. Underfoot, the
        // interaction prompt already identifies the nearest pile.
        readonly System.Collections.Generic.List<Rect> _reserved = new System.Collections.Generic.List<Rect>();
        readonly System.Collections.Generic.List<ClientEntity> _lootLabels = new System.Collections.Generic.List<ClientEntity>();

        void LootLabels()
        {
            if(Event.current.type!=EventType.Repaint)return;
            foreach(ClientEntity e in _lootLabels)
            {
                if(e.Id==V.InteractTargetId && V.BuildSlot<=0 && _g.Dialog==null && !ChatOpen)continue;
                bool vis;
                float height=(e.Def!=null?e.Def.SpriteScale:1)*CameraRig.BillboardStretch*.95f+.15f;
                Vector2 p=ToGui(new Vector3(e.X,height,e.Z),out vis);
                if(!vis || p.y>GameBottom || p.y<24 || p.x<0 || p.x>UI.Width)continue;
                string name=e.DisplayName;
                float width=Mathf.Min(240,16+name.Length*8);
                Rect box=new Rect(p.x-width*.5f,p.y-24,width,20);
                bool covered=false;
                for(int i=0;i<_reserved.Count;i++)
                    if(_reserved[i].Overlaps(box)) { covered=true; break; }
                if(covered)continue;
                _reserved.Add(box);
                Caption(box,name,Ivory,14,true);
            }
        }

        void Labels()
        {
            if(Event.current.type!=EventType.Repaint)return;
            ClientEntity hovered = _g.Dialog==null && !_g.ShowMenu && !_g.ShowHelp &&
                !_g.InputMap.State.UsingController && !PointerOverUi() && !PointerOverChat()
                ? V.HoveredCreature(Input.mousePosition) : null;
            _reserved.Clear();
            _lootLabels.Clear();
            ClientWorld w = V.World;
            foreach (ClientEntity e in w.Entities.Values)
            {
                if (e.Dying || !V.Light.IsVisible(e.X, e.Z)) continue;
                if(e.IsLootBag) { _lootLabels.Add(e); continue; }
                if (e.IsLocal) CooldownBars(e);
                float scale = e.Def != null ? e.Def.SpriteScale : 1f;
                float top = scale * CameraRig.BillboardStretch * 0.95f + 0.15f;
                bool vis;
                Vector2 p = ToGui(new Vector3(e.X, top, e.Z), out vis);
                if (!vis || p.y > GameBottom || p.y < 0f || p.x < -50f || p.x > UI.Width + 50f) continue;
                _reserved.Add(new Rect(p.x-28,p.y-14,56,Mathf.Max(35,
                    top*Screen.height/(2*_g.Cam.orthographicSize*UI.ScreenScale)+18)));
                bool named = !e.IsLocal && (e.IsPlayer || e.IsBoss || e.IsInteractable);
                bool hurt = e.HpFraction < .999f;
                // Only the creature under the pointer gets a name and level.
                bool focus = e==hovered;
                float y = p.y - 7f;
                if (hurt || e.IsBoss || focus)
                {
                    float bw = e.IsBoss ? 85f : 46f;
                    FieldBar(new Rect(p.x-bw*.5f,y,bw,7),e.HpFraction,e.IsLocal ? TilePalette.FromHex(0x6eaa53) : Blood,e);
                    y -= 10f;
                }
                if (e.TypeId == EntityTypes.JawCollector && w.Inventory != null && w.Inventory.JawCollection < 2)
                {
                    int jaws=0;
                    for(int slot=InventoryLayout.FirstItem;slot<InventoryLayout.Total;slot++)
                        if(w.Inventory.Get(slot).Id==Items.Jawbone) jaws+=w.Inventory.Get(slot).Count;
                    bool offer=w.Inventory.JawCollection==0;
                    UI.PixelLabel(new Rect(p.x-16,y-47,32,30),offer ? "!" : "?",
                        offer || jaws>=5 ? new Color(1,.79f,.34f) : Muted,26,bold:true);
                }
                if (named || focus)
                {
                    string text = e.DisplayName;
                    if ((e.IsPlayer || focus || e.IsBoss) && e.Level>0) text += "  Lv " + e.Level;
                    if (e.IsCivilian && !e.IsInteractable) text += " (civilian)";
                    _reserved.Add(new Rect(p.x-74,y-48,148,50));
                    Caption(new Rect(p.x-120,y-18,240,19),text,NameColor(e),14,true);
                }
            }
            BuildingHealth();
        }

        /// <summary>Cooldowns shorter than this (fast weapons) get no bar, so it does not flicker on every attack.</summary>
        const float MinShownCooldown = 0.3f;
        float _attackCdPrev, _attackCdMax, _dashCdPrev, _dashCdMax;

        /// <summary>
        /// Small bars under the local character while its weapon, melee dash or equipped ability is cooling down:
        /// each bar starts full and empties as the cooldown runs out.
        /// </summary>
        void CooldownBars(ClientEntity e)
        {
            LocalPlayer lp = V.Local;
            if (!lp.Initialized) return;
            float attack = TrackCooldown(lp.State.AttackCooldown, ref _attackCdPrev, ref _attackCdMax);
            float dash = TrackCooldown(lp.State.DashCooldown, ref _dashCdPrev, ref _dashCdMax);
            float ability = lp.AbilityDuration > 0f ? Mathf.Clamp01(lp.AbilityCooldownLeft / lp.AbilityDuration) : 0f;
            bool vis;
            Vector2 p = ToGui(new Vector3(e.X, 0f, e.Z), out vis);
            if (!vis || p.y > GameBottom || p.y < 0f) return;
            const float bw=37f,bh=5f;
            float y=Mathf.Round(p.y+5);
            float left=p.x-bw*.5f;
            if (lp.State.ReloadLeft>0 || (attack>0 && _attackCdMax>=MinShownCooldown))
            {
                bool loading=lp.State.ReloadLeft>0;
                float fill=loading ? 1f-lp.State.ReloadLeft/Mathf.Max(.01f,lp.State.ReloadTotal) : attack;
                FieldBar(new Rect(left,y,bw,bh),fill,loading ? Gold : Ivory);
                y+=bh+2;
            }
            ItemDef weapon=V.World.UsableWeapon();
            if (dash>0 && weapon!=null && weapon.CanDash)
            {
                FieldBar(new Rect(left,y,bw,bh),dash,TilePalette.FromHex(0x80b6df));
                y+=bh+2;
            }
            if (ability>0) FieldBar(new Rect(left,y,bw,bh),ability,TilePalette.FromHex(0xc38954));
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
                string title = b.Kind == BuildingKind.House && b != inside ? "" : owner + b.Name + "  ";
                string text = title + Mathf.CeilToInt(frac * 100f) + "%" + (b.OnFire ? "  (burning!)" : "");
                if (b == inside)
                {
                    Rect top = new Rect(UI.Width * 0.5f - 130f, 24f, 260f, 9f);
                    FieldBar(top,frac,fill);
                    Caption(new Rect(top.x - 60f, top.y - 20f, top.width + 120f, 18f), text, b.OnFire ? new Color(1f, 0.6f, 0.3f) : new Color(0.95f, 0.9f, 0.75f));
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
                FieldBar(new Rect(p.x-bw*.5f,p.y-4,bw,8),frac,fill);
                Caption(new Rect(p.x - 150f, p.y - 24f, 300f, 18f), text, b.OnFire ? new Color(1f, 0.6f, 0.3f) : new Color(0.95f, 0.9f, 0.75f));
            }
        }

        readonly Rect[] _hitLabels=new Rect[60];

        void PlacePopup(FloatingText f,Vector2 centre,int count)
        {
            // Choose the closest free column once, at impact. A late hit
            // never pushes existing numbers around as they fade.
            float width=f.Size*(.63f*f.Text.Length+.52f);
            float x=centre.x;
            if(!f.Placed)
            {
                float left=x,right=x;
                for(int j=0;j<=count;j++)
                {
                    bool moved=false;
                    for(int i=0;i<count;i++)
                    {
                        Rect older=_hitLabels[i];
                        if(Mathf.Abs(older.center.y-centre.y)>31) continue;
                        float min=older.x-width*.5f, max=older.xMax+width*.5f;
                        if(left>min && left<max) { left=min; moved=true; }
                        if(right>min && right<max) { right=max; moved=true; }
                    }
                    if(!moved) break;
                }
                bool useLeft=right>UI.Width-width*.5f || (left>width*.5f && x-left<=right-x);
                f.Offset=(useLeft ? left : right)-x;
                f.Placed=true;
            }
            _hitLabels[count]=new Rect(x+f.Offset-width*.5f,centre.y-12,width,24);
        }

        void Popups()
        {
            if(Event.current.type!=EventType.Repaint)return;
            float now=Time.time;
            int count=0;
            for(int i=0;i<V.Popups.Count;i++)
            {
                FloatingText f=V.Popups[i];
                float age=now-f.Start,t=age/f.Life;
                if(t>=1)continue;
                bool vis;
                Vector2 p=ToGui(new Vector3(f.X,f.Y,f.Z),out vis);
                if(!vis || p.y>GameBottom || !V.Light.IsVisible(f.X,f.Z))continue;
                if (f.Text=="x2")
                {
                    // Keep the strike reward short and close to the cut at any zoom.
                    float pulse=Mathf.Clamp01(t*1.58f);
                    Vector2 at=ToGui(new Vector3(f.X,f.Y,f.Z),out vis);
                    float rise=14+16*pulse+5*Mathf.Sin(pulse*Mathf.PI);
                    Color old=GUI.color;
                    GUI.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,pulse*pulse));
                    UI.PixelLabel(new Rect(at.x-25,at.y-rise-10,50,20),"\u00d72",f.Color,
                        12+4*Mathf.Exp(-10*pulse)*Mathf.Sin(pulse*19),bold:true);
                    GUI.color=old;
                }
                else
                {
                    // A single impulse settles into an even drift. Screen-space
                    // travel stays readable at both ends of the camera zoom.
                    float snap=1-Mathf.Clamp01(age/.11f);
                    float x=p.x;
                    float y=p.y-(f.Number?23:f.Size>=22?59:33)-11*(1-snap*snap)-20*t;
                    // A killing blow and the level it earns can arrive in the same tick.
                    PlacePopup(f,new Vector2(x,y),count++);
                    x+=f.Offset;
                    float size=f.Size+(f.Number ? snap*(f.Heavy?3:1.5f) : 0);
                    float width=Mathf.Min(280,f.Text.Length*f.Size*.7f+6);
                    _reserved.Add(new Rect(x-width*.5f,y-13,width,26));
                    Color ink=f.Number ? Color.Lerp(f.Color,Ivory,.38f*snap) : f.Color;
                    Color old=GUI.color;
                    GUI.color=new Color(1,1,1,Mathf.Clamp01((1-t)*3.3f));
                    UI.PixelLabel(new Rect(x-140,Mathf.Max(0,y-16),280,32),f.Text,ink,size,bold:true,outline:true);
                    GUI.color=old;
                }
            }
        }

        void Notices()
        {
            // Chat retains the history. Never cover a fight with a stack of old notices.
            if(_g.ShowHelp || _g.ShowMenu || _g.Dialog!=null || Event.current.type!=EventType.Repaint)return;
            int shown=0;
            for(int i=_g.Notices.Count-1;i>=0 && shown<2;i--)
            {
                ChatLine n=_g.Notices[i];
                float age=Time.time-n.Time;
                if(age>4.1f)break;
                Color old=GUI.color;
                GUI.color=new Color(1,1,1,Mathf.Clamp01((4.1f-age)/.55f));
                float width=Mathf.Min(UI.Width-28,740);
                Caption(new Rect((UI.Width-width)*.5f,42+shown*22,width,22),n.Text,n.Color,15,true);
                GUI.color=old;
                shown++;
            }
        }

        void Prompts()
        {
            float y=GameBottom-49;
            bool pad=_g.InputMap.State.UsingController;
            string key=pad?"A":"F";
            if (V.BuildSlot>0)
            {
                ItemStack s=V.World.Inventory.Get(V.BuildSlot);
                if(s.Def!=null)
                {
                    Prompt(y,"LMB","Place "+s.Def.Name+" ("+s.Count+")",Ivory);
                    string reason=V.PreviewValid ? ("Right-click or Esc to cancel") : V.PreviewReason;
                    Caption(new Rect(0,y-23,UI.Width,20),reason,V.PreviewValid?Muted:new Color(1,.58f,.46f));
                }
            }
            else if(V.InteractTargetId==HousePlan.AtmTarget) Prompt(y,key,"Use ATM",Ivory);
            else if(V.InteractTargetId==HousePlan.CanTarget) Prompt(y,key,"Scrunched up metal can",Ivory);
            else if(V.InteractTargetId==Arcade.Target) Prompt(y,key,"Play video console",Ivory);
            else if(V.InteractTargetId==WorldView.BenchTarget) Prompt(y,key,"Use the sawmill",Ivory);
            else if(V.InteractTargetId!=0)
            {
                ClientEntity t=V.World.Find(V.InteractTargetId);
                if(t!=null)
                {
                    string verb=t.TypeId==EntityTypes.Corpse?"Search ":t.IsLootBag?"Open ":"Talk to ";
                    Prompt(y,key,verb+t.DisplayName,Ivory);
                }
            }
            // Only non-residential buildings have a floating name at the door.
            ClientWorld w = V.World;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInfo b = w.Buildings[i];
                // A damaged building shows its name with its health bar instead (see BuildingHealth).
                if (b.Kind == BuildingKind.House || b.Destroyed || (b.MaxHp > 0 && b.Hp < b.MaxHp)) continue;
                float dx = b.DoorX + 0.5f - V.PlayerX, dz = b.DoorZ + 0.5f - V.PlayerZ;
                if (dx * dx + dz * dz > 64f || !V.Light.IsVisible(b.DoorX, b.DoorZ)) continue;
                bool vis;
                Vector2 p = ToGui(new Vector3(b.DoorX + 0.5f, 1.6f, b.DoorZ + 0.5f), out vis);
                if (!vis || p.y > GameBottom) continue;
                string label = b.Name + (b.OnFire ? "  (burning!)" : "");
                Caption(new Rect(p.x-120,p.y-10,240,20),label,b.OnFire?new Color(1f,.55f,.25f):Ivory);
            }
        }

        void CastBar()
        {
            LocalPlayer lp = V.Local;
            if (!lp.Initialized || lp.State.CastProgress <= 0.001f) return;
            float y=GameBottom-29;
            FieldBar(new Rect(UI.Width*.5f-96,y,192,10),lp.State.CastProgress,TilePalette.FromHex(0x9874c2));
            Caption(new Rect(0,y-23,UI.Width,20),"Casting",Ivory,15,true);
        }

        // ------------------------------------------------------------------ chat

        void Chat()
        {
            Event e = Event.current;
            if (_g.ShowMenu || _g.ShowHelp || _g.Dialog!=null)
            {
                ChatOpen=false;
                _chatRect=new Rect();
                return;
            }
            if (!ChatOpen && e.type == EventType.KeyDown &&
                (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Slash || e.character == '/'))
            {
                ChatOpen = true;
                _chatFocusStep = 1;
                _swallowSlash = e.keyCode == KeyCode.Slash && e.character != '/';
                _chatText = _swallowSlash || e.character == '/' ? "/" : "";
                e.Use();
            }

            float x=12, w=Mathf.Min(462,UI.Width*.48f);
            float lineH=Mathf.Max(20,15/UI.ScreenScale);
            // Scrolled back: lines that arrive meanwhile push the view up, so the text being read stays put.
            int total = _g.ChatTotal;
            if (_chatScroll > 0) _chatScroll += total - _chatSeen;
            _chatSeen = total;
            // A closed chat that was scrolled back returns to the newest lines once the mouse has left it a while.
            if (!ChatOpen && _chatScroll > 0 && Time.time - _chatScrollAt > ChatScrollHold && !_chatRect.Contains(e.mousePosition))
                _chatScroll = 0;
            _chatScroll = Mathf.Clamp(_chatScroll, 0, Mathf.Max(0, _g.Chat.Count - 1));
            bool expanded = ChatOpen || _chatScroll > 0;
            float bottom=GameBottom-24-(ChatOpen?42:0);
            float height=Mathf.Max(lineH,Mathf.Min(bottom-36,(expanded?11:5)*lineH));
            float y=bottom;
            Rect panel=new Rect(x,bottom-height-10,w,height+(ChatOpen?57:20));
            if(expanded)
            {
                UI.Rect(panel,new Color(.044f,.026f,.031f,.89f));
                UI.Frame(panel,Rule,1);
                UI.Rect(new Rect(x+4,panel.y+3,w-8,1),new Color(.57f,.4f,.26f,.34f));
                if(_chatScroll>0)
                {
                    y-=lineH;
                    UI.PixelLabel(new Rect(x+12,y,w-24,lineH),_chatScroll+(_chatScroll==1?" newer message":" newer messages"),Gold,14,TextAnchor.MiddleRight);
                }
            }
            // Wrap and draw at the HUD's actual pixel density. Player names and messages
            // are plain text, even if someone sends Unity markup.
            if(e.type==EventType.Repaint)
            {
                GUIStyle style=ChatLabel;
                float scale=UI.Scale;
                style.fontSize=Mathf.Max(11,Mathf.RoundToInt(15*scale));
                float width=Mathf.Floor((w-24)*scale);
                int shown=0;
                for(int i=_g.Chat.Count-1-_chatScroll;i>=0;i--)
                {
                    ChatLine l=_g.Chat[i];
                    float age=Time.time-l.Time;
                    if(!expanded && (age>11 || shown>=4))break;
                    if(!expanded && l.HistoryOnly)continue;
                    GUIContent content=new GUIContent(l.Text);
                    float h=Mathf.Max(lineH,Mathf.Ceil(style.CalcHeight(content,width)/scale)+3);
                    // A full-length message can take more than four rows on a small display.
                    if(y-h<bottom-height && (shown>0 || expanded || y-h<12))break;
                    Color ink=l.Color;
                    ink.a=expanded?1:Mathf.Clamp01(11-age);
                    y-=h;
                    if(!expanded)
                    {
                        float strip=Mathf.Min(w,Mathf.Ceil(style.CalcSize(content).x/scale)+24);
                        UI.Rect(new Rect(x,y,strip,h),new Color(.038f,.018f,.023f,.66f*ink.a));
                        UI.Rect(new Rect(x,y,2,h),new Color(ink.r,ink.g,ink.b,.48f*ink.a));
                    }
                    Matrix4x4 matrix=GUI.matrix;
                    try
                    {
                        GUI.matrix=Matrix4x4.identity;
                        UI.ShadowLabel(new Rect(Mathf.Round((x+12)*scale),Mathf.Round(y*scale),width,Mathf.Ceil(h*scale)),l.Text,ink,style);
                    }
                    finally { GUI.matrix=matrix; }
                    shown++;
                }
                _chatRect=expanded?panel:new Rect(x,y,w,bottom-y);
            }
            if (e.type == EventType.ScrollWheel && _chatRect.height > 0f && _chatRect.Contains(e.mousePosition))
            {
                int step = e.delta.y > 0f ? -ChatScrollStep : ChatScrollStep;
                _chatScroll = Mathf.Clamp(_chatScroll + step, 0, Mathf.Max(0, _g.Chat.Count - 1));
                _chatScrollAt = Time.time;
                e.Use();
            }

            if (!ChatOpen) return;
            Rect field=new Rect(x+10,bottom+10,w-20,29);
            UI.Rect(new Rect(x+10,bottom+5,w-20,1),Rule);
            string mode="Realm";
            if (_chatText.StartsWith("/"))
            {
                int space=_chatText.IndexOf(' ');
                string command=(space<0?_chatText:_chatText.Substring(0,space)).ToLowerInvariant();
                mode=command=="/f" || command=="/faction" ? "Faction" :
                    command=="/w" || command=="/tell" || command=="/whisper" ? "Whisper" : "Command";
            }
            UI.PixelLabel(new Rect(field.x+2,field.y,75,field.height),mode,Gold,14,TextAnchor.MiddleLeft,bold:true);
            field.xMin+=77;
            // Unity can deliver the opening key and its character on separate
            // frames. Only suppress that character, never a later slash.
            if (_swallowSlash && e.type == EventType.KeyDown)
            {
                _swallowSlash = false;
                if (e.keyCode == KeyCode.None && e.character == '/') e.Use();
            }
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                _g.SendChat(_chatText.Trim());
                _chatText = "";
                _chatScroll = 0;
                ChatOpen = false;
                GUIUtility.keyboardControl = 0;
                e.Use();
                return;
            }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                ChatOpen = false;
                GUIUtility.keyboardControl = 0;
                _chatScroll = 0;
                e.Use();
                return;
            }
            GUI.SetNextControlName("hotw-chat");
            _chatText = GUI.TextField(field, _chatText, Protocol.MaxChatLength, UI.Field);
            if (_chatText.Length==0)
                UI.PixelLabel(new Rect(field.x+10,field.y,field.width-18,field.height),"Type a message or /help",Muted,14,TextAnchor.MiddleLeft);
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
                    _chatLabel.richText = false;
                    _chatLabel.alignment = TextAnchor.MiddleLeft;
                    _chatLabel.padding = new RectOffset();
                    _chatLabel.clipping = TextClipping.Clip;
                }
                return _chatLabel;
            }
        }

        // ------------------------------------------------------------------ status panel

        /// <summary>Number key that uses a slot, if any.</summary>
        static string KeyLabel(InventoryMsg inv, int slot)
        {
            if (!InventoryLayout.ItemSlotOpen(inv.Slots, slot)) return "-";
            for (int n = 0; n < 9; n++)
                if (InventoryLayout.NthOpenItemSlot(inv.Slots, n) == slot) return (n + 1).ToString();
            return "";
        }

        /// <summary>One row per container. The original bag is permanently fitted.</summary>
        void BagsWindow(float center, InventoryMsg inv)
        {
            const float width = 316, height = 261, pad = 18;
            float scale = Mathf.Clamp(Mathf.Min((UI.Width - 12) / width, (GameBottom - 26) / height), .35f, 1);
            float left = Mathf.Clamp(center - width * scale * .5f, 6f, UI.Width - width * scale - 6f);
            _bagsRect = new Rect(left, GameBottom - height * scale - 18, width * scale, height * scale);
            UI.Rect(new Rect(left + 2, _bagsRect.y + 4, _bagsRect.width, _bagsRect.height), new Color(0,0,0,.6f));
            GUI.DrawTexture(_bagsRect, Skin.Bags);
            if (Skin.Bags == Skin.Iron) UI.Frame(_bagsRect, Bronze, 2 * scale);
            UI.PixelLabel(new Rect(left, _bagsRect.y + 10 * scale, _bagsRect.width, 24 * scale),
                "Bags and belts", Gold, 14 * scale, TextAnchor.MiddleCenter, false, true);
            float firstX = _bagsRect.xMax - (pad + 4 * Slot + 3 * 4) * scale;
            for (int row = 0; row < InventoryLayout.ContainerCount; row++)
            {
                int container = InventoryLayout.Bag1 + row;
                float ry = _bagsRect.y + (37 + row * (Slot + 5)) * scale;
                // Show the container itself beside the four pockets it owns.
                Rect socket=new Rect(left+(pad+8)*scale,ry,Slot*scale,Slot*scale);
                if(row==0)
                {
                    GUI.DrawTexture(socket,Skin.Setting);
                    UI.Item(socket,inv.Get(container));
                    if(Hot(socket))_panelHint="Bag";
                }
                else SlotBox(socket,container,null);
                int first = InventoryLayout.FirstItemOf(container);
                for (int i = 0; i < InventoryLayout.SlotsPerContainer; i++)
                    SlotBox(new Rect(firstX + i * (Slot + 4) * scale, ry, Slot * scale, Slot * scale),
                        first + i, KeyLabel(inv, first + i));
            }
        }

        void HandleSlotInput(Event e, InventoryMsg inv)
        {
            if (ShopBagInput(e,inv)) return;
            if (e.type == EventType.MouseDown && e.button == 0 && _hoverSlot >= 0 && !inv.Get(_hoverSlot).IsEmpty)
            {
                _dragFrom = _hoverSlot;
                V.LiftItem(inv.Get(_dragFrom));
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 1 && _hoverSlot >= 0)
            {
                V.UseSlot(_hoverSlot);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragFrom >= 0)
            {
                if (_hoverSlot >= 0 && _hoverSlot != _dragFrom)
                {
                    if (!InventoryLayout.IsItemSlot(_hoverSlot) || InventoryLayout.ItemSlotOpen(inv.Slots, _hoverSlot))
                        V.MoveItem(_dragFrom, _hoverSlot);
                }
                else if (_hoverSlot == _dragFrom) V.UseSlot(_dragFrom);
                else if (_hoverSlot < 0 && _panelPointer.y < GameBottom && !(V.ShowAllBags && _bagsRect.Contains(_panelPointer)) && !OverUiWindow(_panelPointer))
                    V.MoveItem(_dragFrom, InventoryLayout.Drop);
                _dragFrom = -1;
                e.Use();
            }

            if (e.type == EventType.Repaint && _hoverSlot >= 0 && _dragFrom < 0)
            {
                ItemStack s = inv.Get(_hoverSlot);
                if (!s.IsEmpty) _hoverItem = s;
                else if (InventoryLayout.IsItemSlot(_hoverSlot) && !InventoryLayout.ItemSlotOpen(inv.Slots, _hoverSlot))
                    Tooltip("Requires a " + (InventoryLayout.IsBeltSlot(InventoryLayout.ContainerOf(_hoverSlot)) ? "pouch belt" : "bag") + ".", _panelPointer);
                else if (!InventoryLayout.IsItemSlot(_hoverSlot))
                    Tooltip(SlotHint(_hoverSlot), _panelPointer);
            }
        }

        bool OverUiWindow(Vector2 m)
        {
            return (V != null && V.ShowClimate && _professionRect.Contains(m)) || (_g.Dialog != null && _dialogRect.Contains(m)) || (_g.ShowMenu && _menuRect.Contains(m)) || (_g.ShowHelp && _helpRect.Contains(m));
        }

        static string SlotHint(int slot)
        {
            switch (slot)
            {
                case InventoryLayout.Weapon: return "Weapon";
                case InventoryLayout.Armour: return "Armour";
                case InventoryLayout.Ability: return "Ability";
                case InventoryLayout.Chain: return "Chain";
                case InventoryLayout.Bag1:
                case InventoryLayout.Bag2: return "Bag";
                default: return "Pouch belt";
            }
        }

        void SlotBox(Rect r, int slot, string label)
        {
            ClientWorld w = V.World;
            InventoryMsg inv = w.Inventory;
            bool hover = Hot(r);
            if (hover) _hoverSlot = slot;
            bool open = !InventoryLayout.IsItemSlot(slot) || InventoryLayout.ItemSlotOpen(inv.Slots, slot);
            bool building = slot > 0 && slot == V.BuildSlot;
            bool equip = InventoryLayout.IsEquip(slot) || InventoryLayout.IsContainerSlot(slot);
            Tint(r, equip ? Skin.Setting : Skin.Socket, open ? Color.white : new Color(.83f,.33f,.31f));
            bool focused = _g.Dialog!=null && _g.Dialog.BankStart>=0 && InventoryLayout.IsItemSlot(slot) &&
                _bankFocus==DialogMsg.Pack+slot-InventoryLayout.FirstItem;
            if (hover || building || focused) UI.Frame(r, building ? Bonus : Gold, 1f);
            ItemStack s = inv.Get(slot);
            if (!s.IsEmpty && slot != _dragFrom) UI.Item(r, s);
            else
            {
                int graphic = InventoryLayout.IsEquip(slot) ? slot : equip ? (InventoryLayout.IsBeltSlot(slot) ? 5 : 4) : open ? 6 : 7;
                // The recess, folds and locked red lining are painted into the art.
                // Leave the existing bevel and hover stroke visible.
                StorageMark(InsetBox(r, 3), graphic, hover && open ? Color.white : new Color(.88f,.88f,.88f));
            }
            if (slot == InventoryLayout.Ability && V.Local.AbilityCooldownLeft > 0f && !s.IsEmpty)
            {
                float total = V.Local.AbilityDuration;
                if (total > 0f)
                {
                    float f = Mathf.Clamp01(V.Local.AbilityCooldownLeft / total);
                    UI.Rect(new Rect(r.x, r.y + r.height * (1f - f), r.width, r.height * f), new Color(0f, 0f, 0f, 0.55f));
                }
            }
            if (open && !string.IsNullOrEmpty(label))
            {
                // Item slots show their number key in the corner.
                UI.PixelLabel(new Rect(r.x + r.width * .08f, r.yMax - r.height * .37f, r.width * .21f, r.height * .31f), label, Muted, 11 * r.width / 49);
            }
        }

        void DragGhost()
        {
            if (_shelfDrag>=0 && _dragPage==_g.Dialog)
            {
                UI.Item(new Rect(_panelPointer.x-Slot/2,_panelPointer.y-Slot/2,Slot,Slot),BankItem(_dragPage,_shelfDrag));
                return;
            }
            if (_dragFrom < 0 || V == null) return;
            ItemStack s = V.World.Inventory.Get(_dragFrom);
            if (s.IsEmpty)
            {
                _dragFrom = -1;
                return;
            }
            Vector2 m = _panelPointer;
            UI.Item(new Rect(m.x - Slot * 0.5f, m.y - Slot * 0.5f, Slot, Slot), s);
        }

        GUIStyle _tip, _tipRow;

        void TipRow(Rect row, string left, string right, bool title, Color value)
        {
            if (_tipRow == null) _tipRow = new GUIStyle(UI.LabelCenterSmall);
            _tipRow.font = title ? UI.LabelBold.font : UI.Label.font;
            _tipRow.fontSize = _tip.fontSize + (title ? 2 : 0);
            _tipRow.normal.textColor = title ? Gold : Muted;
            _tipRow.alignment = TextAnchor.MiddleLeft;
            GUI.Label(row, left, _tipRow);
            _tipRow.normal.textColor = value;
            _tipRow.alignment = TextAnchor.MiddleRight;
            GUI.Label(row, right, _tipRow);
        }

        void Tooltip(string text, Vector2 at, int stat = -1)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_tip == null) _tip = new GUIStyle(UI.LabelSmall);
            float s = UI.Scale;
            bool attribute = stat >= 0;
            _tip.fontSize = Mathf.Max(11, Mathf.RoundToInt((attribute ? 14 : 13) * s));
            _tip.normal.textColor = Ivory;
            float w = Mathf.Round(Mathf.Min(UI.Width * s - 8, Mathf.Max(220, (attribute ? 274 : 250) * s)));
            float pad = Mathf.Round((attribute ? 12 : 9) * s);
            float row = attribute ? Mathf.Ceil(_tip.fontSize * 2.3f) : 0;
            float height = Mathf.Ceil(_tip.CalcHeight(new GUIContent(text), w - 2 * pad));
            float h = height + 2 * pad + 2 * row;
            float x = Mathf.Round(Mathf.Min((at.x + 16) * s, UI.Width * s - w - 4));
            float y = Mathf.Round(Mathf.Max(4, Mathf.Min(at.y - 8, GameBottom - 4) * s - h));
            Matrix4x4 old = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                Rect tip = new Rect(x, y, w, h);
                UI.Rect(tip, new Color(.055f, .043f, .045f, 1f));
                UI.Frame(tip, Bronze, Mathf.Max(1, Mathf.Round(s)));
                if (attribute)
                {
                    StatsMsg st = V.World.Stats;
                    int total = st.Stats[stat], gear = st.Gear[stat];
                    Color rule = new Color(.48f, .37f, .26f, .58f);
                    Rect line = new Rect(x + pad, y + pad * .5f, w - 2 * pad, row);
                    TipRow(line, StatId.Name(stat), total.ToString(), true, Ivory);
                    UI.Rect(new Rect(line.x, line.yMax, line.width, 1), rule);
                    line.y += row;
                    float half = Mathf.Round(line.width / 2);
                    TipRow(new Rect(line.x, line.y, half - pad, row), "Base", (total - gear).ToString(), false, Ivory);
                    UI.Rect(new Rect(line.x + half, line.y + row * .25f, 1, row * .5f), rule);
                    TipRow(new Rect(line.x + half + pad, line.y, line.width - half - pad, row),
                           "Gear", (gear >= 0 ? "+" : "") + gear, false, gear > 0 ? Bonus : Ivory);
                    UI.Rect(new Rect(line.x, line.yMax, line.width, 1), rule);
                }
                GUI.Label(new Rect(x + pad, y + pad + 2 * row, w - 2 * pad, height + 1), text, _tip);
            }
            finally { GUI.matrix = old; }
        }

        void StatCell(StatsMsg st, int stat, Rect cell)
        {
            int gear = st.Gear[stat], total = st.Stats[stat];
            Pair(cell, StatId.Name(stat), total.ToString(), gear > 0 ? Bonus : Gold);
            if (!Hot(cell)) return;
            string effect;
            switch (stat)
            {
                case StatId.Lifeblood: effect = "+1 maximum HP per point."; break;
                case StatId.Quickness: effect = "+1% movement speed per point (max 75%). Reduces hit and projectile slows by 1% per point (max 80%)."; break;
                case StatId.Hardiness: effect = "Each point reduces damage and knockback by 1%, up to 80%."; break;
                case StatId.Invocation: effect = "Unlocks higher tier orbs and increases mana."; break;
                case StatId.Finesse: effect = "Unlocks higher tier melee weapons and increases dash energy."; break;
                case StatId.Precision: effect = "Unlocks higher tier firearms and improves aim. Each point restores 1% movement speed while reloading, up to normal speed."; break;
                case StatId.Lethality: effect = "+1 damage per point on weapon attacks."; break;
                case StatId.Haste: effect = "Each point shortens melee and orb bolt cooldowns, orb casts and reloads by 1%."; break;
                case StatId.Revitalization:
                    effect = "+0.1 HP per second per point. You recover " + Balance.HealthRegen(total).ToString("0.0") +
                             " HP per second after 5 seconds out of combat.";
                    break;
                default: return;
            }
            _hoverStat = stat;
            _panelHint = effect;
        }

        // ------------------------------------------------------------------ windows

        static readonly string[] DeckKeys={"SPACE","A / D","S","P","M","ESC"};
        static readonly string[] DeckActions={"Jump / select","Lane / browse","Fast fall","Pause","Sound","Leave CRT"};
        static readonly string[] CubeKeys={"SPACE","A / D","BKSP","P","M","ESC"};
        static readonly string[] DepthKeys={"W / S","A / D","BKSP","P","M","ESC"};
        static readonly string[] DepthActions={"Far / near","Left / right","Back","Pause","Sound","Leave CRT"};
        static readonly string[] CubeActions={"Play / select","Roll / browse","Back","Pause","Sound","Leave CRT"};
        static readonly int[] DeckWidths={245,240,155,133,139,192};
        public void ConsoleControls()
        {
            bool compact=UI.Width<945;
            float scale=Mathf.Min(1,UI.Width/(compact?650:1110));
            float h=(compact?78:48)*scale;
            float top=UI.Height-h;
            UI.Rect(new Rect(0,top,UI.Width,h),Ink);
            for(int j=0;j*256<UI.Width;j++)
                GUI.DrawTextureWithTexCoords(new Rect(j*256,top,256,h),Skin.Iron,new Rect(0,1-h/140,1,h/140));
            UI.Rect(new Rect(0,top+3,UI.Width,h-3),new Color(.045f,.018f,.023f,.72f));
            UI.Rect(new Rect(0,top+1,UI.Width,1),Bronze);
            float x=(UI.Width-(compact?640:1104)*scale)*.5f+8*scale;
            float y=top+(compact?6:10)*scale;
            string[] keys=V.Console.PlayingDepth?DepthKeys:V.Console.PlayingCubeFall?CubeKeys:DeckKeys;
            string[] actions=V.Console.PlayingDepth?DepthActions:V.Console.PlayingCubeFall?CubeActions:DeckActions;
            for(int i=0;i<keys.Length;i++)
            {
                if(compact && i==3){x=(UI.Width-464*scale)*.5f+8*scale;y+=37*scale;}
                float width=(i==0?82:i==1?64:i==2 && V.Console.PlayingCubeFall?62:i==5?55:34)*scale;
                Rect key=new Rect(x,y,width,29*scale);
                UI.Rect(key,TilePalette.FromHex(0x241817));
                UI.Frame(key,Bronze,1);
                UI.Frame(InsetBox(key,2),Rule,1);
                UI.PixelLabel(key,keys[i],Gold,16*scale,bold:true);
                UI.PixelLabel(new Rect(x+width+8*scale,y,DeckWidths[i]*scale-width-10*scale,29*scale),
                    actions[i],Ivory,17*scale,TextAnchor.MiddleLeft);
                x+=DeckWidths[i]*scale;
            }
        }

        Texture2D _deck;
        DialogMsg _lastConsole;
        int _selected;
        // The bezel already shows the cartridge. Save the full inventory name for the tooltip.
        static string GameTitle(ItemStack cart)
        {
            string name=cart.Def.Name;
            const string suffix=" Game Cartridge";
            return name.Length>suffix.Length && name.EndsWith(suffix,System.StringComparison.OrdinalIgnoreCase)
                ? name.Substring(0,name.Length-suffix.Length) : name;
        }

        void SelectConsoleRow(int index)
        {
            if (index==_selected)return;
            _selected=index;
            V.ConsoleSelection();
        }

        // Repainting under a stationary cursor after a swap must not move keyboard focus.
        Vector2 _lastDeckPointer;
        public void ConsolePadKeys(DialogMsg d)
        {
            if(d!=_lastConsole || d.Playing)return;
            int count=Mathf.Max(1,d.Options.Count-1);
            if(Input.GetKeyDown(KeyCode.JoystickButton4)) SelectConsoleRow((_selected+count-1)%count);
            if(Input.GetKeyDown(KeyCode.JoystickButton5)) SelectConsoleRow((_selected+1)%count);
            if(Input.GetKeyDown(KeyCode.JoystickButton0)) _g.ChooseDialog(_selected);
            else if(Input.GetKeyDown(KeyCode.JoystickButton1)) _g.ChooseDialog(d.Options.Count-1);
            else if(Input.GetKeyDown(KeyCode.JoystickButton3) && d.Cartridge!=0) _g.ChooseDialog(1);
        }

        void ConsoleMenu(DialogMsg d)
        {
            if(_lastConsole!=d){_lastConsole=d;_selected=0;_lastDeckPointer=_panelPointer;}
            bool moved=Event.current.type==EventType.Repaint && (_panelPointer-_lastDeckPointer).sqrMagnitude>2;
            if(moved) _lastDeckPointer=_panelPointer;
            if(_deck==null) _deck=Resources.Load<Texture2D>("HotW/Hud/Deck");
            bool loaded=d.Cartridge!=0;
            int leave=d.Options.Count-1, start=loaded?2:0;
            if(leave<0 || d.Playing)return;
            int count=leave-start;
            int last=Mathf.Max(1,leave);
            Event ev=Event.current;
            if(ev.type==EventType.KeyDown)
            {
                switch(ev.keyCode)
                {
                    case KeyCode.DownArrow: case KeyCode.RightArrow: SelectConsoleRow((_selected+1)%last);ev.Use();break;
                    case KeyCode.UpArrow: case KeyCode.LeftArrow: SelectConsoleRow((_selected+last-1)%last);ev.Use();break;
                    case KeyCode.Return: case KeyCode.KeypadEnter: _g.ChooseDialog(_selected);ev.Use();return;
                }
            }
            // The server supplies each unique cartridge in order, including its real inventory art.
            float w=Mathf.Min(430,UI.Width-18),inner=w-46,scale=inner/384;
            float fixedHeight=46+84*scale+(loaded?41:0)+46+(count>0?30:0);
            int fit=Mathf.Max(1,Mathf.FloorToInt((GameBottom-fixedHeight-12)/48));
            int shown=Mathf.Min(count,fit);
            int first=Mathf.Clamp(_selected-start-shown+1,0,Mathf.Max(0,count-shown));
            float h=fixedHeight+48*shown;
            float x=Mathf.Round((UI.Width-w)*.5f),left=x+23;
            float y=Mathf.Max(4,Mathf.Round((GameBottom-h)*.5f));
            _dialogRect=new Rect(x,y,w,h);
            if(count>shown && ev.type==EventType.ScrollWheel && _dialogRect.Contains(_panelPointer))
            {
                SelectConsoleRow(Mathf.Clamp(_selected+(ev.delta.y>0?1:-1),0,leave-1));ev.Use();
            }
            UI.Rect(new Rect(x+4,y+5,w,h),new Color(0,0,0,.54f));
            GUI.DrawTexture(_dialogRect,Skin.Bags);
            UI.Rect(InsetBox(_dialogRect,9),new Color(.043f,.025f,.029f,.76f));
            UI.Frame(InsetBox(_dialogRect,7),Rule,1);
            UI.PixelLabel(new Rect(left,y+11,inner-32,29),"Video console",Gold,20,TextAnchor.MiddleLeft,bold:true,outline:true);
            if(LootButton(new Rect(x+w-41,y+14,24,24),"X",false,true)){_g.ChooseDialog(leave);return;}
            y+=46;
            GUI.DrawTextureWithTexCoords(new Rect(left,y,inner,84*scale),_deck,new Rect(0,loaded?0:.5f,1,.5f));
            ItemStack game=ItemStack.Of((ushort)d.Cartridge,1);
            if(loaded)
            {
                Rect icon=new Rect(left+18*scale,y+10*scale,62*scale,62*scale);
                UI.Item(icon,game);
                if(icon.Contains(_panelPointer))_hoverItem=game;
            }
            UI.PixelLabel(new Rect(left+94*scale,y+17*scale,209*scale,30*scale),
                loaded ? GameTitle(game) : "No cartridge",loaded ? Gold : Muted,17*scale,bold:true);
            y+=84*scale;
            if(loaded)
            {
                Rect play=new Rect(left,y+7,inner*.64f-4,33);
                Rect eject=new Rect(left+inner*.64f+4,y+7,inner*.36f-4,33);
                if(moved && play.Contains(_panelPointer)) SelectConsoleRow(0);
                if(moved && eject.Contains(_panelPointer)) SelectConsoleRow(1);
                if(LootButton(play,"Play",_selected==0,false)){_g.ChooseDialog(0);return;}
                if(LootButton(eject,"Eject",_selected==1,false)){_g.ChooseDialog(1);return;}
                y+=41;
            }
            if(count>0)
            {
                UI.PixelLabel(new Rect(left,y+3,inner,25),"In your bag",Muted,14,TextAnchor.MiddleLeft);
                UI.Rect(new Rect(left+88,y+16,inner-88,1),Rule);
                y+=30;
                for(int i=start+first;i<start+first+shown;i++)
                {
                    ItemStack cart=d.Offers[i];
                    Rect row=new Rect(left,y,inner,44);
                    bool hot=row.Contains(_panelPointer);
                    if(hot && moved) SelectConsoleRow(i);
                    UI.Rect(row,hot?TilePalette.FromHex(0x41231c):TilePalette.FromHex(0x1c1314));
                    UI.Frame(row,hot||_selected==i?Gold:Rule,1);
                    UI.Frame(InsetBox(row,2),Rule,1);
                    Picture(new Rect(left+4,y+2,40,40),cart);
                    UI.PixelLabel(new Rect(left+53,y,inner-139,44),GameTitle(cart),Ivory,16,TextAnchor.MiddleLeft,bold:true);
                    UI.PixelLabel(new Rect(left+inner-82,y,68,44),loaded?"Swap":"Insert",Gold,15,TextAnchor.MiddleRight);
                    if(LootClick(row)){_g.ChooseDialog(i);return;}
                    y+=48;
                }
            }
            string hint=!string.IsNullOrEmpty(d.Text)?d.Text:
                (count==0&&!loaded?"Find a cartridge on a fallen pest.":loaded?"The world keeps running while you play.":"Choose a cartridge to insert.");
            UI.PixelLabel(new Rect(left,y+3,inner,24),hint,Muted,14);
        }

        void DialogWindow()
        {
            DialogMsg d = _g.Dialog;
            if (d.Loot != LootSource.None) { LootWindow(d); return; }
            if (d.NpcId==HousePlan.AtmTarget) { AtmWindow(d); return; }
            if (d.NpcId == Arcade.Target) { ConsoleMenu(d); return; }
            if (d.NpcId < 0 && d.Title == "Sawmill") { MillWindow(d); return; }
            Conversation(d);
        }

        // ------------------------------------------------------------------ debug

        void SmallDebug()
        {
            string s = _fps.ToString("0") + " fps   ping " + (_g.Net.RttMs >= 0f ? _g.Net.RttMs.ToString("0") + " ms" : "-") +
                       "   pos " + V.PlayerX.ToString("0.0") + ", " + V.PlayerZ.ToString("0.0");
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
            if (V == null && _g.IsAdmin && (_g.Screen == ClientScreen.Dead || _g.Screen == ClientScreen.Roster))
                sb.Append("\nEnd   Respawn as The Wicked");
            bool tests = V != null && _g.IsAdmin;
            if (tests)
            {
                sb.Append("\n\nANIMATION TESTS    F4  Corpse    F5  Blade    F6  Lumber Axe    F7  Revolver");
                sb.Append("\nF8  Uzi    F9  AK-47    F10  Orb    F11  Bag");
                sb.Append("\nF2  Jumpy Coupe    Ctrl + F2  Cube Fall\nHome  Console    F3 + V  Van in race    F3 + 3  Cube Fall 3D\nF3 + 4  Hatch    F3 + 5  Skip    F3 + 6  Test run\nF3 + 7  Exit room    F3 + 8  Final hole");
                sb.Append("\nEnd  Respawn as The Wicked    Ctrl + Delete twice  Reset account");
                sb.Append("\nPgUp / PgDn  Browse    Insert  Give  ").Append(_g.DebugItem.Name);
            }
            float h = tests ? 318f : V != null ? 172f : 40f;
            GUI.Box(new Rect(6, 42, 560, h), "", UI.Box);
            GUI.Label(new Rect(14, 46, 548, h), sb.ToString(), DebugStyle);
        }
    }
}
