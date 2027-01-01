using System.Numerics;
using HotW.Server.Data;
using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    void BankGreeting(PlayerEntity p, NpcEntity n)
    {
        bool rented = p.Session.Account.Bank.Slots.Count != 0;
        string intro = rented
            ? "There you are. I dusted your things "+(IsNight?"last night":"this morning")+". Well, I dusted around them. I know how it feels when somebody touches mine."
            : "See that little gap between the boxes? Took me all morning to clear it for you.\n\nTwo dollars gets you four spots. Every four after that costs twice as much. I have to part with something, you see.";
        ShowDialog(p,n,n.Def.Name,intro,new()
        {
            (rented ? "Check my things" : "Show me the space", () => BankPage(p,n,0)),
            ("Leave", () => CloseDialog(p))
        });
    }

    static BigInteger BalanceDue(BankRecord bank)
    {
        BigInteger price = BigInteger.One << (1 + bank.Slots.Count / 4);
        return price - BigInteger.Parse(bank.Paid);
    }

    void BankPage(PlayerEntity p, NpcEntity n, int start, string status = "")
    {
        if (!p.Alive || !n.Alive || n.Removed || n.Space != p.Space || Dist(p,n) > DialogRange ||
            n.TargetId == p.Id || (n.Faction != p.Faction && (n.Aggro.ContainsKey(p.Id) ||
            Rep.Level(n.Faction,p.Faction) < n.Def.RequiredRep)))
        {
            CloseDialog(p);
            return;
        }
        BankRecord bank = p.Session.Account.Bank;
        const int size = DialogMsg.ShelfSize;
        int maxStart = Math.Max(0, bank.Slots.Count-1) / size * size;
        start = Math.Clamp(start,0,maxStart);
        DialogState d = new() { EntityId = n.Id, Revision = ++_lootRevision };
        DialogMsg m = new() { Speaker = n.TypeId, NpcId = n.Id, Title = n.Def.Name, Text = status,
            BankStart = start, BankSize = bank.Slots.Count, Revision = d.Revision, Offers = new ItemStack[size] };

        // A click is an index into this snapshot. The client never supplies an item, price or quantity.
        void Button(string label, Action click)
        {
            m.Options.Add(label);
            d.Handlers.Add(() =>
            {
                if (n.TargetId == p.Id || (n.Faction != p.Faction && (n.Aggro.ContainsKey(p.Id) ||
                    Rep.Level(n.Faction,p.Faction) < n.Def.RequiredRep))) { CloseDialog(p); return; }
                click();
            });
        }
        void Changed(int page, string line)
        {
            // Snapshot both sides of the exchange in the same account before any save.
            StoreCharacter(p);
            d.InventoryChanged = null; // We send the new page and receipt ourselves.
            SendInventory(p);
            BankPage(p,n,page,line);
        }
        for (int i=0; i<size; i++)
        {
            int slot = start+i;
            ItemRecord record = slot < bank.Slots.Count ? bank.Slots[slot] : null;
            ItemStack shown = record?.ToStack() ?? default;
            m.Offers[i] = shown;
            Button("", () =>
            {
                if (shown.IsEmpty || bank.Slots[slot] != record) return;
                ItemStack remaining = Insert(p,shown);
                if (remaining.Count == shown.Count) { BankPage(p,n,start,"Make room in your bags first."); return; }
                bank.Slots[slot] = ItemRecord.From(remaining);
                Changed(start,remaining.IsEmpty ? "Returned  ·  "+shown.Def.Name : "Your bags filled up. The rest is still here.");
            });
        }
        for (int i=0; i<InventoryLayout.ItemSlotCount; i++)
        {
            int slot = InventoryLayout.FirstItem+i;
            ItemStack shown = p.Inv[slot];
            Button("", () =>
            {
                if (shown.IsEmpty || !InventoryLayout.ItemSlotOpen(p.Inv,slot) || !shown.Equals(p.Inv[slot]))
                { BankPage(p,n,start,"Your bags changed. Pick the item again."); return; }
                int first = Deposit(bank,shown,out ItemStack left);
                if (first < 0) { BankPage(p,n,start,"No room. Rent four more slots or take something out."); return; }
                p.Inv[slot] = left;
                Changed(first/size*size,left.IsEmpty ? "Stored  ·  "+shown.Def.Name : "Only part of that stack would fit.");
            });
        }
        // Both endpoints refer to this shelf revision. Never interpret a drag as a world drop.
        bool Open(int i) => i>=0 && (i<size ? start+i<bank.Slots.Count :
            i<DialogMsg.Rent && InventoryLayout.ItemSlotOpen(p.Inv,InventoryLayout.FirstItem+i-size));
        ItemStack Read(int i) => i<size ? bank.Slots[start+i]?.ToStack() ?? default : p.Inv[InventoryLayout.FirstItem+i-size];
        void Write(int i,ItemStack value)
        {
            if(i<size) bank.Slots[start+i]=ItemRecord.From(value);
            else p.SetSlot(InventoryLayout.FirstItem+i-size,value);
        }
        d.Target=(from,to)=>
        {
            if(!Open(from)||!Open(to)||from==to||from>=size&&to>=size ||
                n.TargetId==p.Id || n.Faction!=p.Faction && (n.Aggro.ContainsKey(p.Id)||Rep.Level(n.Faction,p.Faction)<n.Def.RequiredRep))return;
            ItemStack a=Read(from), b=Read(to);
            if(a.IsEmpty)return;
            if(a.Id==b.Id && a.Def.Stackable)
            {
                int moved=Math.Min(a.Count,a.Def.MaxStack-b.Count);
                if(moved<=0)return;
                b.Count+=(ushort)moved;
                a.Count-=(ushort)moved;
                Write(from,a.IsEmpty?default:a); Write(to,b);
            }
            else { Write(from,b); Write(to,a); }
            Changed(start,"Moved  ·  "+a.Def.Name);
        };
        BigInteger due = BalanceDue(bank);
        int cash = CountItem(p,Items.Dollars);
        // Once a single payment exceeds even a full pack, allow explicit instalments.
        bool instalment = cash > 0 && due > cash && (bank.Paid != "0" ||
            due > InventoryLayout.OpenItemSlots(p.Inv) * Items.Get(Items.Dollars).MaxStack);
        int charge = instalment ? cash : due <= cash ? (int)due : 0;
        Button(instalment ? $"Pay ${charge} toward ${due}" : $"Rent 4 slots  ·  ${due}", () =>
        {
            if (due != BalanceDue(bank) || charge <= 0 || !TakeItem(p,Items.Dollars,charge))
            { BankPage(p,n,start,$"Bring ${due} for four more slots."); return; }
            if (charge < due)
            {
                bank.Paid = (BigInteger.Parse(bank.Paid) + charge).ToString();
                Changed(start,$"Payment kept. ${due-charge} still due.");
                return;
            }
            bank.Paid = "0";
            for (int i=0; i<4; i++) bank.Slots.Add(null);
            Changed(bank.Slots.Count-4, "Four more slots are yours.");
        });
        Button("Previous", () => BankPage(p,n,start-size));
        Button("Next", () => BankPage(p,n,start+size));
        // Equipment moves, pickups and bag changes also invalidate the choice snapshot.
        d.InventoryChanged = () => BankPage(p,n,start);
        p.Dialog = d;
        p.Session.Send(m);
    }

    static int Deposit(BankRecord bank, ItemStack item, out ItemStack left)
    {
        int first = -1, limit = item.Def.MaxStack;
        left = item;
        // Top up matching stacks before using an empty slot. Preserve loaded rounds on guns.
        for (int pass=limit>1 ? 0 : 1; pass<2 && left.Count>0; pass++)
        for (int i=0; i<bank.Slots.Count && left.Count>0; i++)
        {
            var stored = bank.Slots[i];
            if (pass==0 ? stored == null || stored.Id != item.Id || stored.Count >= limit : stored != null) continue;
            if (first<0) first=i;
            int count = Math.Min(left.Count,limit-(stored?.Count ?? 0));
            if (stored==null) bank.Slots[i]=ItemRecord.From(new ItemStack(item.Id,(ushort)count,item.Ammo));
            else stored.Count+=(ushort)count;
            left.Count-=(ushort)count;
        }
        if (left.Count==0) left=default;
        return first;
    }
}
