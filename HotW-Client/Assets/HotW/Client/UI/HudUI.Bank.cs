using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public sealed partial class HudUI
    {
        DialogMsg _previousBank;
        int _bankFocus=-1, _shelfDrag=-1;
        DialogMsg _dragPage;

        bool ShopBagInput(Event e, InventoryMsg inv)
        {
            DialogMsg d=_g.Dialog;
            if(d==null || d!=_dragPage) _shelfDrag=-1;
            if(d==null)return false;
            bool pocket=_hoverSlot>=InventoryLayout.FirstItem && InventoryLayout.ItemSlotOpen(inv.Slots,_hoverSlot);
            if(d.Speaker==EntityTypes.Broker && pocket && !inv.Get(_hoverSlot).IsEmpty && e.type==EventType.MouseDown && e.button==0)
            {
                _g.ChooseDialog(0,_hoverSlot);
                e.Use();return true;
            }
            if(d.BankStart<0)return false;
            int cell=ShelfAt();
            if(e.type==EventType.MouseUp && e.button==0)
            {
                if(_shelfDrag>=0)
                {
                    if(pocket)_g.ChooseDialog(_shelfDrag,DialogMsg.Pack+_hoverSlot-InventoryLayout.FirstItem);
                    else if(cell==_shelfDrag)_g.ChooseDialog(cell);
                    else if(cell>=0 && BankOpen(d,cell))_g.ChooseDialog(_shelfDrag,cell);
                    _shelfDrag=-1;e.Use();return true;
                }
                if(_dragFrom>=InventoryLayout.FirstItem)
                {
                    int op=DialogMsg.Pack+_dragFrom-InventoryLayout.FirstItem;
                    if(cell>=0 && BankOpen(d,cell))_g.ChooseDialog(op,cell);
                    else if(_dragFrom==_hoverSlot)_g.ChooseDialog(op);
                    else if(pocket)return false;
                    _dragFrom=-1;e.Use();return true;
                }
            }
            return false;
        }

        bool BankOpen(DialogMsg d,int i)
        {
            if (i<DialogMsg.Pack) return d.BankStart+i<d.BankSize;
            return InventoryLayout.ItemSlotOpen(V.World.Inventory.Slots,InventoryLayout.FirstItem+i-DialogMsg.Pack);
        }

        ItemStack BankItem(DialogMsg d,int i)
        {
            return i<DialogMsg.Pack ? d.Offers[i] : V.World.Inventory.Get(InventoryLayout.FirstItem+i-DialogMsg.Pack);
        }

        void BankAction(DialogMsg d,int i)
        {
            if (i<DialogMsg.Rent)
            {
                if (!BankOpen(d,i) || BankItem(d,i).IsEmpty) return;
                V.LiftItem(BankItem(d,i));
            }
            _g.ChooseDialog(i);
        }

        void BankKeys(DialogMsg d)
        {
            int step=Pad.Read().Side;
            if (Input.GetKeyDown(KeyCode.UpArrow)) step=-4;
            if (Input.GetKeyDown(KeyCode.DownArrow)) step=4;
            if (step!=0)
            {
                if (_bankFocus<0) _bankFocus=d.BankSize==0?DialogMsg.Rent:0;
                else
                {
                    for(int i=0;i<=DialogMsg.Rent;i++)
                    {
                        _bankFocus=(_bankFocus+step+DialogMsg.Rent+1)%(DialogMsg.Rent+1);
                        if(_bankFocus==DialogMsg.Rent || BankOpen(d,_bankFocus))break;
                    }
                    if(_bankFocus>=DialogMsg.Pack+8 && _bankFocus<DialogMsg.Rent)V.ShowAllBags=true;
                }
            }
            if (Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.JoystickButton2)) _g.ChooseDialog(DialogMsg.Previous);
            if (Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.JoystickButton3)) _g.ChooseDialog(DialogMsg.Next);
            if (_bankFocus>=0 && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ||
                Input.GetKeyDown(KeyCode.JoystickButton0))) BankAction(d,_bankFocus);
        }

        Rect BankLayout(out float unit)
        {
            unit=Mathf.Clamp(Mathf.Floor((GameBottom-171)/4),26,54);
            float w=324,h=unit*4+159;
            return new Rect(Mathf.Round((UI.Width-w)*.36f),Mathf.Round(GameBottom-h-6),w,h);
        }

        static Rect BankCell(Rect panel,float unit,int i)
        {
            float x=panel.center.x-unit*2;
            return new Rect(x+(i%4)*unit,panel.y+80+((i%16)/4)*unit,unit-3,unit-3);
        }

        // Slot input is handled before the window draws. Hit-test the same cells on release.
        int ShelfAt()
        {
            float unit;
            Rect panel=BankLayout(out unit);
            for(int i=0;i<DialogMsg.Pack;i++)
                if (BankCell(panel,unit,i).Contains(_panelPointer)) return i;
            return -1;
        }

        void BankWindow(DialogMsg d)
        {
            float unit;
            _dialogRect=BankLayout(out unit);
            float x=_dialogRect.x,y=_dialogRect.y,w=_dialogRect.width,h=_dialogRect.height;
            UI.Rect(new Rect(x+3,y+4,w,h),new Color(0,0,0,.6f));
            GUI.DrawTexture(_dialogRect,Skin.Bags);
            UI.Rect(InsetBox(_dialogRect,9),new Color(.042f,.025f,.029f,.92f));
            UI.Frame(InsetBox(_dialogRect,7),Rule,1);
            UI.PixelLabel(new Rect(x+23,y+12,w-64,26),d.Title,Gold,20,TextAnchor.MiddleLeft,bold:true,outline:true);
            UI.PixelLabel(new Rect(x+w/2,y+13,w/2-53,25),"Carrying  "+CashOnHand(),Ivory,15,TextAnchor.MiddleRight);
            if (LootButton(new Rect(x+w-41,y+14,24,24),"X",false,true)) { EndConversation(); return; }
            UI.Rect(new Rect(x+21,y+43,w-42,1),Rule);
            float left=x+w/2-unit*2,top=y+80;
            bool prev=d.BankStart>0,next=d.BankStart+DialogMsg.ShelfSize<d.BankSize;
            string label=d.BankSize>16 ? "Shelf "+(d.BankStart/16+1)+" / "+((d.BankSize+15)/16) : "Storage   "+d.BankSize;
            UI.PixelLabel(new Rect(left,y+49,unit*4,25),label,Gold,16,bold:true);
            if (prev && LootButton(new Rect(left,y+49,24,24),"<",false,false)) _g.ChooseDialog(DialogMsg.Previous);
            if (next && LootButton(new Rect(left+4*unit-25,y+49,24,24),">",false,false)) _g.ChooseDialog(DialogMsg.Next);
            if (Event.current.type==EventType.ScrollWheel && _dialogRect.Contains(_panelPointer))
            {
                bool back=Event.current.delta.y<0;
                if (back?prev:next) _g.ChooseDialog(back?DialogMsg.Previous:DialogMsg.Next);
                Event.current.Use();
            }
            for (int i=0; i<DialogMsg.Pack; i++)
            {
                Rect r=BankCell(_dialogRect,unit,i);
                bool open=BankOpen(d,i),hot=r.Contains(_panelPointer);
                Tint(r,Skin.Socket,open ? Color.white : new Color(.83f,.33f,.31f));
                ItemStack item=BankItem(d,i);
                if (!item.IsEmpty)
                {
                    UI.Item(r,item);
                    if (hot || i==_bankFocus && _hoverItem.IsEmpty) _hoverItem=item;
                }
                else StorageMark(InsetBox(r,3),open?6:7,new Color(.88f,.88f,.88f));
                if (i==_bankFocus || hot && open) UI.Frame(r,Gold,1f);
                if (LootClick(r) && open && !item.IsEmpty)
                {
                    _bankFocus=-1; _dragPage=d; _shelfDrag=i; V.LiftItem(item); return;
                }
            }
            float footer=top+unit*4;
            string line=string.IsNullOrEmpty(d.Text) ? "" : d.Text;
            UI.PixelLabel(new Rect(x+22,footer,w-44,25),line,Muted,12);
            if (LootButton(new Rect(x+22,footer+28,w-44,32),d.Options[DialogMsg.Rent],_bankFocus==DialogMsg.Rent,false))
                BankAction(d,DialogMsg.Rent);
        }
    }
}
