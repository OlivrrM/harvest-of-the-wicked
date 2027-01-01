using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public sealed partial class HudUI
    {
        static Texture2D _fascia;
        DialogMsg _machinePage;
        Rect TerminalRect(float x,float y,float w,float h)
        {
            float k=_dialogRect.width/448f;
            return new Rect(_dialogRect.x+x*k,_dialogRect.y+y*k,w*k,h*k);
        }
        int _atmKey;
        float _receiptAt;

        void AtmWindow(DialogMsg d)
        {
            if (_machinePage!=d)
            {
                _machinePage=d;
                _receiptAt=Time.unscaledTime;
                _atmKey=0;
            }
            int last=d.Options.Count-1;
            bool main=last==6 && d.Options[last-1]!="Back";
            float scale=Mathf.Min(1f,Mathf.Min((GameBottom-8)/344f,(UI.Width-8)/448f));
            float w=448*scale,h=344*scale;
            float x=Mathf.Floor((UI.Width-w)/2),y=Mathf.Floor((GameBottom-h)/2);
            _dialogRect=new Rect(x,y,w,h);
            Event e=Event.current;
            if(e.type==EventType.KeyDown)
            {
                int delta=e.keyCode==KeyCode.LeftArrow?-1:e.keyCode==KeyCode.RightArrow?1:
                    e.keyCode==KeyCode.DownArrow?2:e.keyCode==KeyCode.UpArrow?-2:0;
                if(delta!=0){_atmKey=Mathf.Clamp(_atmKey+delta,0,last-1);e.Use();}
                else if(e.keyCode==KeyCode.Return || e.keyCode==KeyCode.JoystickButton0)
                { _g.ChooseDialog(_atmKey);e.Use();return; }
                else if(e.keyCode==KeyCode.JoystickButton1){_g.ChooseDialog(last);e.Use();return;}
            }
            if(_fascia==null)_fascia=Resources.Load<Texture2D>("HotW/Hud/CashMachine");
            GUI.DrawTexture(_dialogRect,_fascia);
            UI.PixelLabel(TerminalRect(19,16,79,31),"ATM",Gold,20*scale,bold:true);
            if(LootButton(TerminalRect(397,19,25,25),"X",false,true)){_g.ChooseDialog(last);return;}
            float sweep=(Time.unscaledTime-_receiptAt)*165;
            if(sweep<86)UI.Rect(TerminalRect(32,65+sweep,384,2),new Color(.64f,.99f,.75f,.1f));
            Color phosphor=new Color(.71f,.93f,.75f);
            for(int line=0;line<2;line++)
            {
                Rect label=TerminalRect(46,67+25*line,356,25);
                UI.PixelLabel(label,line==0?"Cash on hand":"Account balance",phosphor,16*scale,TextAnchor.MiddleLeft);
                UI.PixelLabel(label,line==0?CashOnHand():d.Title,phosphor,18*scale,TextAnchor.MiddleRight,bold:true);
            }
            UI.Rect(TerminalRect(46,120,356,1),new Color(.22f,.32f,.23f));
            UI.PixelLabel(TerminalRect(39,122,370,27),d.Text==""?"100 cents  =  $1.00":d.Text,
                d.Text.StartsWith("Inventory") || d.Text.StartsWith("Insufficient")?Gold:phosphor,15*scale);
            int rows=main?3:(last+1)/2;
            float step=main?49:Mathf.Min(48,146f/rows);
            float first=main?137:27,cell=(421-first)/2;
            for(int i=0;i<last;i++)
            {
                bool back=!main && i==last-1;
                float top=174+(i/2)*step;
                if(main && i%2==0)
                    UI.PixelLabel(TerminalRect(33,top,102,43),i==0?"Exchange":i==2?"Deposit":"Withdraw",
                        Gold,16*scale,TextAnchor.MiddleLeft,bold:true);
                float size=back && i%2==0?cell*2:cell;
                Rect key=TerminalRect(first+i%2*cell,top,size-4,step-5);
                bool hover=key.Contains(_panelPointer);
                if(hover && e.type==EventType.MouseMove)_atmKey=i;
                bool hot=hover || i==_atmKey;
                UI.Rect(key,new Color(.04f,.032f,.029f));
                UI.Frame(InsetBox(key,1),hot?Gold:Bronze,1);
                UI.Rect(InsetBox(key,3),hot?new Color(.28f,.226f,.16f):new Color(.153f,.15f,.14f));
                UI.Rect(new Rect(key.x+3,key.y+3,key.width-6,1),new Color(.51f,.47f,.38f));
                UI.Rect(new Rect(key.x+4,key.yMax-5,key.width-8,2),new Color(.078f,.067f,.058f));
                UI.PixelLabel(key,d.Options[i],back?Gold:Ivory,16*scale,bold:true);
                if(LootClick(key)){_g.ChooseDialog(i);return;}
            }
        }
    }
}
