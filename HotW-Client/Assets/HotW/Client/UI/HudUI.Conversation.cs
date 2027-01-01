using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public sealed partial class HudUI
    {
        // Lay out whole words before revealing any letters. Even at another
        // raster scale a half-spoken word must never jump to the next line.
        sealed class SpeechLine
        {
            public int Start;
            public string Words;
            public bool Aside;
        }
        readonly List<SpeechLine> _lines=new List<SpeechLine>();
        EntityTypeDef _speaker;
        DialogMsg _speech;
        Texture2D _faces;
        int _voice, _letters, _page, _choice, _perPage, _shown, _lastLetter;
        float _nextLetter, _speechScale, _speechWidth;
        bool _quest, _selling;
        float _lineHeight, _letterSize;
        // A stage direction is a single silent beat, even if it wraps across rows.
        const float AsideFade = 1.95f, AsideHold = 2.85f;
        float _asideStart = -1;
        int _asideFirst, _faceFrame;
        // The first line of the can interaction has its own recorded timing.
        const string Outburst="DON'T TOUCH IT!";
        float _cryAt=-1;
        bool _hasCry;
        float CryTime { get { return _cryAt<0 ? 10f : Time.unscaledTime-_cryAt; } }
        bool Shouting { get { return CryTime<.94f; } }
        void EndCry()
        {
            if (_cryAt>=0) V.HoarderShout(false);
            _cryAt=-1;
        }
        bool AsidePlaying { get { return _asideStart >= 0 && Time.unscaledTime < _asideStart + AsideHold; } }
        int PageEnd { get { return _page+_perPage<_lines.Count ? _lines[_page+_perPage].Start : _letters; } }
        bool Reading { get { return _shown<PageEnd || AsidePlaying || Shouting; } }
        bool More { get { return _page+_perPage<_lines.Count; } }

        void PrepareSpeech(DialogMsg d)
        {
            if (d==null || d.Speaker==0) { if(_previousBank!=null){V.ShopSound("locker-close"); _previousBank=null;} EndCry(); _speech=null; _speaker=null; return; }
            // Pointer events use native scale while Repaint can use the 7/8 HUD raster.
            // Never restart the typewriter on a layout or hit-test pass.
            if (Event.current.type!=EventType.Repaint)return;
            float w=Mathf.Min(UI.Width-16,554);
            if (d.Speaker==EntityTypes.Broker && V.ShowAllBags) w=Mathf.Min(w,Mathf.Max(230,UI.Width-356));
            if (d==_speech && _speechScale==UI.Scale && w==_speechWidth) return;
            bool repeat=_speech!=null && d!=_speech && _speech.Speaker==d.Speaker && _speech.Text==d.Text;
            bool newSpeech=d!=_speech;
            if(newSpeech && d.Speaker==EntityTypes.Broker && !repeat)
            {
                if(d.Text.StartsWith("Sold ") || d.Text.StartsWith("Bought "))V.ShopSound("pawn-till");
                else if(d.Offers.Length>0)V.ShopSound("pawn-tray");
            }
            if(newSpeech) EndCry();
            _speech=d;
            _speaker=EntityTypes.Get(d.Speaker);
            _hasCry=d.Speaker==EntityTypes.Hoarder && d.Text.StartsWith(Outburst+"\n");
            _voice=Mathf.Clamp((int)_speaker.Role-1,0,7);
            _quest=_speaker.Role==NpcRole.Collector && d.Offers.Length>1;
            _selling=_speaker.Role==NpcRole.Sawyer && d.Offers.Length>0;
            _speechScale=UI.Scale;
            _speechWidth=w;
            _choice=_page=_shown=_letters=_lastLetter=0;
            _asideStart=-1;
            _lines.Clear();
            if (d.BankStart>=0)
            {
                _perPage=1;
                if (_previousBank==null || _previousBank.NpcId!=d.NpcId) _bankFocus=-1;
                if(newSpeech) V.ShopSound(_previousBank==null?"locker-open":d.BankSize>_previousBank.BankSize?"locker-rent":
                    d.BankStart!=_previousBank.BankStart?"locker-page":d.Text.Length>0?"locker-shift":"locker-page");
                _previousBank=d;
                return;
            }
            _previousBank=null;
            _nextLetter=Time.unscaledTime+.08f;
            _letterSize=Mathf.Max(16,12/UI.Scale);
            _lineHeight=Mathf.Ceil(_letterSize*1.36f);
            GUIStyle measure=new GUIStyle(UI.Label);
            measure.fontSize=Mathf.CeilToInt(UI.Scale*_letterSize);
            measure.padding=new RectOffset();
            foreach(string block in d.Text.Replace("\n\n","\n").Split('\n'))
            {
                string text=block.Replace("<i>","").Replace("</i>","");
                bool aside=block.StartsWith("<i>");
                measure.font=aside && UI.Italic!=null ? UI.Italic : UI.Label.font;
                string line="";
                foreach(string word in text.Split(' '))
                {
                    string test=line.Length>0 ? line+" "+word : word;
                    if (line.Length>0 && measure.CalcSize(new GUIContent(test)).x>(w-62)*UI.Scale)
                    {
                        SpeechRow(line,aside);
                        line=word;
                    }
                    else line=test;
                }
                if(line.Length>0) SpeechRow(line,aside);
            }
            _perPage=Mathf.Max(1,Mathf.Min(8,Mathf.FloorToInt((GameBottom-134-(_quest?54:0))/_lineHeight)));
            if(repeat)_shown=PageEnd;
            else if(_hasCry)
            {
                _shown=Outburst.Length;
                if(newSpeech)
                {
                    _cryAt=Time.unscaledTime;
                    V.HoarderShout(true);
                }
                _nextLetter=Mathf.Max(_nextLetter,_cryAt+1.13f);
            }
        }
        void SpeechRow(string words,bool aside)
        {
            _lines.Add(new SpeechLine { Start=_letters, Words=words, Aside=aside });
            _letters+=words.Length;
        }

        void SpeakerFace(Rect r)
        {
            if (_faces==null)
            {
                TextAsset page=Resources.Load<TextAsset>("HotW/Hud/Speakers");
                if(page==null)return;
                _faces=new Texture2D(2,2,TextureFormat.RGBA32,false);
                _faces.LoadImage(page.bytes);
                _faces.filterMode=FilterMode.Point;
                _faces.wrapMode=TextureWrapMode.Clamp;
                _faces.Apply(false,true);
            }
            int room=!V.Light.Indoors ? 0 : V.Light.Bulb>.5f ? 1 : 2;
            int row=_voice*3+room;
            if(Shouting)
            {
                float t=CryTime;
                row=24;
                _faceFrame=t<.055f?0:t<.194f?1:t<.275f?2:t<.47f?3:t<.53f?2:t<.76f?4:5;
            }
            else if(!AsidePlaying) _faceFrame=(int)(Time.unscaledTime*(Reading ? 8 : 2))%6;
            GUI.DrawTexture(r,Skin.Bezel);
            // Sample a single square, even when another speaker is appended to the sheet.
            float du=64f/_faces.width, dv=64f/_faces.height;
            GUI.DrawTextureWithTexCoords(InsetBox(r,r.width*Skin.Inset/PanelHeight),_faces,
                new Rect(_faceFrame*du,1-(row+1)*dv,du,dv));
        }

        void CryLabel(Rect box)
        {
            float t=CryTime;
            // Set each word like a hard impact. Keep the baseline and the rest of the card still.
            string text=t<.246f ? "DON'T" : t<.516f ? "DON'T TOUCH" : Outburst;
            float age=t-(t<.246f?0:t<.516f?.246f:.516f);
            float force=Mathf.Clamp01(1-age/.14f);
            box.x+=Mathf.Round(3*force*Mathf.Cos(age*76));
            box.y+=Mathf.Round(2*force*Mathf.Sin(age*91));
            Color ink=Color.Lerp(TilePalette.FromHex(0xf74539),TilePalette.FromHex(0xff8270),force);
            UI.PixelLabel(box,text,ink,19+force*5,TextAnchor.MiddleLeft,bold:true,outline:true);
        }

        void Speak()
        {
            float now=Time.unscaledTime;
            if(!Reading || Event.current.type!=EventType.Repaint || now<_nextLetter) return;
            // Catch up a little on a slow client, without playing a backlog of syllables.
            _nextLetter=Mathf.Max(now-.045f,_nextLetter);
            while (_shown<PageEnd && _nextLetter<=now)
            {
                while(_lastLetter+1<_lines.Count && _lines[_lastLetter+1].Start<=_shown) _lastLetter++;
                SpeechLine line=_lines[_lastLetter];
                if(line.Aside)
                {
                    _asideStart=now;
                    _asideFirst=_lastLetter;
                    int end=_lastLetter;
                    while(end+1<_page+_perPage && end+1<_lines.Count && _lines[end+1].Aside) end++;
                    _shown=_lines[end].Start+_lines[end].Words.Length;
                    _nextLetter=now+AsideHold;
                    V.AsideSound();
                    return;
                }
                char ch=line.Words[_shown-line.Start];
                if(char.IsLetterOrDigit(ch))V.Letter(_voice,ch,_shown);
                _shown++;
                _nextLetter+=ch=='.'||ch=='?'||ch=='!' ? .25f : ch==',' ? .135f :
                    ch==' ' ? .028f : .033f+.0015f*_voice;
            }
        }
        void Advance()
        {
            if(Reading) { EndCry(); _shown=PageEnd; _asideStart=-1; }
            else if(More){_page+=_perPage;_nextLetter=Time.unscaledTime+.07f;}
            else if(Choices()>0) _g.ChooseDialog(_choice);
            else EndConversation();
        }
        void EndConversation()
        {
            _g.ChooseDialog(255);
            _g.Dialog=null;
        }
        int Choices()
        {
            int n=_speech.Options.Count;
            return n>0 && _speech.Options[n-1]=="Leave" ? n-1 : n;
        }
        public void ConversationKeys()
        {
            if (_speech==null || _speech!=_g.Dialog)return;
            if (_speech.BankStart>=0) { BankKeys(_speech); return; }
            int n=Choices();
            if(n>1 && !Reading && !More)
            {
                if(Input.GetKeyDown(KeyCode.DownArrow))_choice=(_choice+1)%n;
                if(Input.GetKeyDown(KeyCode.UpArrow))_choice=(_choice+n-1)%n;
            }
            if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.JoystickButton0))Advance();
        }
        string CashOnHand()
        {
            int cents=Carried(Items.Dollars)*100+Carried(Items.Cent);
            return "$"+(cents/100)+"."+(cents%100).ToString("D2");
        }

        int Carried(ushort id)
        {
            int n=0;
            for(int i=InventoryLayout.FirstItem;i<InventoryLayout.Total;i++)
            {
                ItemStack item=V.World.Inventory.Get(i);
                if(item.Id==id)n+=item.Count;
            }
            return n;
        }
        void Picture(Rect icon,ItemStack stack)
        {
            GUI.DrawTexture(icon,Skin.Setting);
            UI.Item(icon,stack);
            if(icon.Contains(_panelPointer)) _hoverItem=stack;
        }
        void Conversation(DialogMsg d)
        {
            if(d!=_speech) return;
            if(d.BankStart>=0) { BankWindow(d); return; }
            Speak();
            int n=Choices();
            int count=Mathf.Min(_perPage,_lines.Count-_page);
            float w=_speechWidth, pad=25;
            float row=(_selling || (!_quest && d.Offers.Length>0))?50:35;
            bool last=!More;
            InventoryMsg inv=V.World.Inventory;
            int pockets=d.Speaker==EntityTypes.Broker && !V.ShowAllBags && inv!=null ? InventoryLayout.OpenItemSlots(inv.Slots):0;
            int columns=Mathf.Max(4,Mathf.Min(8,(int)((w-50)/45)));
            int rows=(pockets+columns-1)/columns;
            float cell=Mathf.Min(48,(w-50)/columns,Mathf.Max(24,(GameBottom-171-count*_lineHeight)/Mathf.Max(1,rows)));
            float pack=rows==0?0:rows*cell+13;
            float room=GameBottom-92-count*_lineHeight-(_quest?54:0)-pack;
            int fit=Mathf.Max(1,Mathf.FloorToInt(room/row));
            int visible=last ? Mathf.Clamp(n,1,fit) : 1;
            int first=Mathf.Clamp(_choice-visible+1,0,Mathf.Max(0,n-visible));
            float h=83+count*_lineHeight+(_quest?54:0)+visible*row+pack;
            float x=Mathf.Round((UI.Width-w)/2),y=Mathf.Max(3,Mathf.Floor(GameBottom-h-8));
            if (d.Speaker==EntityTypes.Broker && V.ShowAllBags) x=Mathf.Max(4,Mathf.Min(x,_bagsRect.x-w-6));
            _dialogRect=new Rect(x,y,w,h);
            UI.Rect(new Rect(x+3,y+4,w,h),new Color(0,0,0,.58f));
            GUI.DrawTexture(_dialogRect,Skin.Bags);
            UI.Rect(InsetBox(_dialogRect,9),new Color(.042f,.025f,.029f,.80f));
            UI.Frame(InsetBox(_dialogRect,7),Rule,1);
            UI.PixelLabel(new Rect(x+pad,y+12,w-90,28),_speaker.Name,Gold,20,TextAnchor.MiddleLeft,bold:true,outline:true);
            if(_quest || d.Title=="Jaw Collection")
            {
                UI.PixelLabel(new Rect(x+w-241,y+14,182,24),(V.World.Inventory!=null && V.World.Inventory.JawCollection>0?"?  ":"!  ")+d.Title,Gold,15,TextAnchor.MiddleRight);
            }
            if(d.Speaker==EntityTypes.Broker)
                UI.PixelLabel(new Rect(x+w-262,y+14,204,24),"Carrying  "+CashOnHand(),Muted,15,TextAnchor.MiddleRight);
            if(_selling) UI.PixelLabel(new Rect(x+w-230,y+14,172,24),"Carrying  "+CashOnHand(),Muted,15,TextAnchor.MiddleRight);
            if(LootButton(new Rect(x+w-41,y+14,24,24),"X",false,true)){EndConversation();return;}
            float left=x+pad, inner=w-2*pad;
            UI.Rect(new Rect(left,y+43,inner,1),Rule);
            y+=51;
            Rect speechBox=new Rect(left,y,inner,count*_lineHeight);
            for(int i=_page;i<_page+count;i++)
            {
                SpeechLine l=_lines[i];
                int chars=Mathf.Clamp(_shown-l.Start,0,l.Words.Length);
                Color old=GUI.color;
                if(l.Aside && i>=_asideFirst && _asideStart>=0)
                    GUI.color=new Color(old.r,old.g,old.b,old.a*Mathf.SmoothStep(0,1,(Time.unscaledTime-_asideStart)/AsideFade));
                if(_hasCry && i==0) CryLabel(new Rect(left,y-3,inner,_lineHeight+6));
                else if(chars>0) UI.PixelLabel(new Rect(left,y,inner,_lineHeight),l.Words.Substring(0,chars),
                    l.Aside?TilePalette.FromHex(0xc88e83):Ivory,_letterSize,TextAnchor.MiddleLeft,italic:l.Aside);
                GUI.color=old;
                y+=_lineHeight;
            }
            if(LootClick(speechBox)){ if(Reading||More) Advance();return; }
            y+=6;
            UI.Rect(new Rect(left,y,inner,1),Rule);
            y+=6;
            if(pockets>0)
            {
                for(int i=0;i<pockets;i++)
                {
                    int slot=InventoryLayout.NthOpenItemSlot(inv.Slots,i);
                    ItemStack item=inv.Get(slot);
                    Rect box=new Rect(left+(inner-Mathf.Min(columns,pockets)*cell)*.5f+i%columns*cell,y+i/columns*cell,cell-3,cell-3);
                    if(item.IsEmpty) GUI.DrawTexture(box,Skin.Socket);
                    else
                    {
                        Picture(box,item);
                        if(box.Contains(_panelPointer))UI.Frame(box,Gold,1);
                        if(LootClick(box)){_g.ChooseDialog(0,slot);return;}
                    }
                }
                y+=pack-7;
                UI.Rect(new Rect(left,y,inner,1),Rule);
                y+=7;
            }
            if(_quest)
            {
                bool done=V.World.Inventory.JawCollection==2;
                int have=Carried(Items.Jawbone);
                if(!done)
                {
                    Picture(new Rect(left,y+4,39,39),ItemStack.Of(Items.Jawbone,1));
                    UI.PixelLabel(new Rect(left+48,y,inner*.63f-49,46),"Intact Dog Jawbone   "+have+" / 5",have>=5?Bonus:Ivory,15,TextAnchor.MiddleLeft);
                }
                else UI.PixelLabel(new Rect(left,y,inner*.49f,46),"Collection complete",Bonus,15,TextAnchor.MiddleLeft);
                UI.PixelLabel(new Rect(left+inner*.63f,y,inner*.37f-49,46),done?"Paid  $5":"Reward  $5",Gold,15,TextAnchor.MiddleRight);
                Picture(new Rect(left+inner-39,y+4,39,39),ItemStack.Of(Items.Dollars,1));
                y+=54;
            }
            if(!last || n==0)
            {
                if(LootButton(new Rect(left,y,inner,row-3),Reading?"Finish reading":More?"Continue":"Leave",false,false))Advance();
                return;
            }
            if(n>visible && Event.current.type==EventType.ScrollWheel && _dialogRect.Contains(_panelPointer))
            {
                _choice=Mathf.Clamp(_choice+(Event.current.delta.y>0?1:-1),0,n-1);
                Event.current.Use();
            }
            for(int i=first;i<first+visible;i++)
            {
                Rect button=new Rect(left,y,inner,row-3);
                bool hot=button.Contains(_panelPointer);
                UI.Rect(button,hot?TilePalette.FromHex(0x42201b):TilePalette.FromHex(0x241414));
                UI.Frame(button,hot || i==_choice ? Bronze:Rule,1);
                UI.Frame(InsetBox(button,2),Rule,1);
                float offset=14;
                if(!_quest && i<d.Offers.Length && !d.Offers[i].IsEmpty)
                {
                    Picture(new Rect(left+5,y+4,39,39),d.Offers[i]);
                    offset=55;
                }
                UI.PixelLabel(new Rect(left+offset,y,inner-offset-(_selling?62:12),row-3),d.Options[i],hot?Ivory:Gold,16,
                    offset==14?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft,bold:true);
                if(_selling)UI.PixelLabel(new Rect(left+inner-65,y,50,row-3),"$3",Carried(Items.Dollars)>=3?Gold:Blood,17,TextAnchor.MiddleRight,bold:true);
                if(LootClick(button)){_g.ChooseDialog(i);return;}
                y+=row;
            }
        }
    }
}
