using HotW.Shared;
using HotW.Server.Data;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    // One ledger per physical shop, saved with this instance. Keep loaded weapons separate.
    List<ItemRecord> Ledger(NpcEntity n)
    {
        if(!State.PawnStock.TryGetValue(n.Space,out var stock))
            State.PawnStock[n.Space]=stock=new();
        return stock;
    }

    int Bid(ItemDef item, int quantity)
    {
        if(item.PawnValue==0)return 0;
        double market=.86+.28*MathUtil.Hash01(State.Seed,item.Id,(int)(Time/240));
        double scarcity=.34+.66/(1+quantity/(item.Stackable?30.0:4.0));
        return Math.Max(1,(int)Math.Round(item.PawnValue*market*scarcity));
    }

    int Price(List<ItemRecord> stock, ItemDef item,int amount,bool buy)
    {
        int supply=stock.Where(x=>x.Id==item.Id).Sum(x=>(int)x.Count);
        int total=0;
        for(int i=0;i<amount;i++)
        {
            int bid=Bid(item,buy?supply-i-1:supply+i);
            total+=buy ? Math.Max(9,bid*5) : bid;
        }
        return total;
    }

    void PawnPage(PlayerEntity p,NpcEntity n,string text,List<(string,Action)> buttons,params ItemStack[] icons)
    {
        bool Allowed()=>n.TargetId!=p.Id && (p.Faction==n.Faction || (!n.Aggro.ContainsKey(p.Id) && Rep.Level(n.Faction,p.Faction)>=n.Def.RequiredRep));
        ShowDialog(p,n,n.Def.Name,text,buttons.Select(b=>(b.Item1,(Action)(()=>{ if(Allowed()) b.Item2(); else CloseDialog(p); }))).ToList(),icons);
        var pack=(ItemStack[])p.Inv.Clone();
        p.Dialog.Target=(op,slot)=>{
            if(!Allowed() || op!=0 || !InventoryLayout.IsItemSlot(slot) || !InventoryLayout.ItemSlotOpen(p.Inv,slot))return;
            if(!pack[slot].Equals(p.Inv[slot]) || pack[slot].IsEmpty)return;
            PawnQuote(p,n,slot,null);
        };
    }

    void PawnWelcome(PlayerEntity p,NpcEntity n,string line="")
    {
        PawnPage(p,n,(line==""?"Everything in here belonged to somebody. Even the sign.":line)+
            "\nPick something in your bag for an offer.",
            new(){("Browse the shelves",()=>PawnShelf(p,n)),("Leave",()=>CloseDialog(p))});
    }

    // Lots age separately, even when a matching stack is already on display.
    List<ItemRecord> Window(List<ItemRecord> stock)
    {
        var ready=stock.Where(x=>x.PawnReady<=Time && x.Count>0 && Items.Get(x.Id)?.PawnValue>0)
            .DistinctBy(x=>(x.Id,x.Ammo)).ToList();
        if(ready.Count<=4)return ready;
        int first=Day%ready.Count;
        return ready.Skip(first).Concat(ready.Take(first)).Take(4).ToList();
    }

    void PawnShelf(PlayerEntity p,NpcEntity n)
    {
        var stock=Ledger(n);
        var goods=Window(stock);
        if(goods.Count==0){PawnWelcome(p,n,"Bare shelves. Try me another day.");return;}
        List<(string,Action)> opts=new();
        List<ItemStack> icons=new();
        foreach(var entry in goods)
        {
            var item=entry.ToStack();
            int price=Price(stock,item.Def,1,true);
            opts.Add(($"{item.Def.Name}    {price}¢",()=>PawnQuote(p,n,-1,entry)));
            icons.Add(item);
        }
        opts.Add(("Back to the counter",()=>PawnWelcome(p,n)));
        PawnPage(p,n,$"Prices per piece.",opts,icons.ToArray());
    }

    void PawnQuote(PlayerEntity p,NpcEntity n,int slot,ItemRecord lot)
    {
        var stock=Ledger(n);
        bool buy=lot!=null;
        if(buy && !Window(stock).Contains(lot)){PawnShelf(p,n);return;}
        ItemStack item=buy?lot.ToStack():p.Inv[slot];
        if(item.IsEmpty || item.Def.PawnValue==0){PawnWelcome(p,n,"Keep that one. I couldn’t put a price on it.");return;}
        var opts=new List<(string,Action)>();
        var icons=new List<ItemStack>();
        void Offer(int count)
        {
            int price=Price(stock,item.Def,count,buy);
            int amount=buy?count:price;
            var shown=item;
            shown.Count=(ushort)count;
            icons.Add(shown);
            opts.Add(($"{(buy?"Buy":"Sell")} x{count}   ·   {price}¢",()=>{
                if((buy ? !Window(stock).Contains(lot)||!lot.ToStack().Equals(item) : !p.Inv[slot].Equals(item)) ||
                    Price(stock,item.Def,count,buy)!=price)
                { PawnWelcome(p,n,"That offer’s gone. Let me check again.");return; }
                ItemStack[] before=(ItemStack[])p.Inv.Clone();
                if(buy)
                {
                    if(!TakeItem(p,Items.Cent,price)){PawnWelcome(p,n,"I’ll need that in cents.");return;}
                }
                else
                {
                    var rest=item;
                    rest.Count-=(ushort)count;
                    p.SetSlot(slot,rest.IsEmpty?default:rest);
                }
                if(amount>65535 || !Insert(p,buy?shown:ItemStack.Of(Items.Cent,price)).IsEmpty)
                {
                    before.CopyTo(p.Inv,0);
                    PawnWelcome(p,n,"No room for the trade. Try a smaller lot.");return;
                }
                if(buy)
                {
                    lot.Count-=(ushort)count;
                    if(lot.Count==0)stock.Remove(lot);
                }
                else
                {
                    var intake=ItemRecord.From(shown);
                    intake.PawnReady=Time+Clock.CycleLength*_rng.Next(1,3);
                    stock.Add(intake);
                }
                StoreCharacter(p);
                SendInventory(p);
                PawnWelcome(p,n,$"{(buy?"Bought":"Sold")} {count} × {item.Def.Name} for {price}¢.");
            }));
        }
        Offer(1);
        if(item.Count>1)Offer(item.Count);
        opts.Add(("Back",()=>{if(buy)PawnShelf(p,n);else PawnWelcome(p,n);}));
        PawnPage(p,n,item.Def.Name,opts,icons.ToArray());
    }
}
