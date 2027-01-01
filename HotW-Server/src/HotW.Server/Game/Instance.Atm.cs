using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    int _atmX, _atmZ, _queueX, _queueZ;
    double _nextCustomer;

    bool AtMachine(PlayerEntity p) => p.Space<0 && HousePlan.AtMachine(Map,p.X,p.Z);

    enum CashOp { Home, Change, Bill, PayBills, PayCoins, GetBills, GetCoins }

    void MachineMenu(PlayerEntity p, CashOp op=CashOp.Home, string receipt="")
    {
        if(!AtMachine(p) || !p.Alive) { CloseDialog(p); return; }
        var bank=p.Session.Account.Bank;
        var d=new DialogState{EntityId=HousePlan.AtmTarget,Revision=++_lootRevision};
        var page=new DialogMsg{NpcId=d.EntityId,Revision=d.Revision,
            Title=$"${bank.CashCents/100}.{bank.CashCents%100:00}",Text=receipt};
        void Button(string label,Action action)
        {
            page.Options.Add(label);
            d.Handlers.Add(action);
        }
        if(op==CashOp.Home)
        {
            Button("Bills to cents",()=>MachineMenu(p,CashOp.Change));
            Button("Cents to bills",()=>MachineMenu(p,CashOp.Bill));
            Button("Bills",()=>MachineMenu(p,CashOp.PayBills));
            Button("Cents",()=>MachineMenu(p,CashOp.PayCoins));
            Button("Bills",()=>MachineMenu(p,CashOp.GetBills));
            Button("Cents",()=>MachineMenu(p,CashOp.GetCoins));
        }
        else
        {
            bool coins=op is CashOp.PayCoins or CashOp.GetCoins;
            int max=op switch {
                CashOp.Bill=>CountItem(p,Items.Cent)/100,
                CashOp.Change or CashOp.PayBills=>CountItem(p,Items.Dollars),
                CashOp.PayCoins=>CountItem(p,Items.Cent),
                CashOp.GetBills=>(int)Math.Min(200,bank.CashCents/100),
                _=>(int)Math.Min(999,bank.CashCents)
            };
            if(op==CashOp.Change)max=Math.Min(655,max);
            string verb=op is CashOp.Bill or CashOp.Change?"Exchange":op is CashOp.GetBills or CashOp.GetCoins?"Withdraw":"Deposit";
            page.Text=max==0 ? "Insufficient funds" : op==CashOp.Bill ? "Exchange cents for bills" :
                op==CashOp.Change ? "Exchange bills for cents" : verb+(coins?" cents":" bills");
            foreach(int amount in new[]{1,5,10,25,100,max}.Distinct())
            {
                if(amount<=0 || amount>max) continue;
                string label=op==CashOp.Bill ? (amount*100)+"¢ for $"+amount :
                    op==CashOp.Change ? "$"+amount+" for "+(amount*100)+"¢" : coins?amount+"¢":"$"+amount;
                Button(label,()=>TransferCash(p,op,amount));
            }
            Button("Back",()=>MachineMenu(p));
        }
        Button("Leave",()=>CloseDialog(p));
        d.InventoryChanged=()=>MachineMenu(p,op);
        p.Dialog=d;
        p.Session.Send(page);
    }

    // Amounts and operations come only from the last server-issued page.
    // Work on a snapshot so even a partial stack insertion can be undone.
    void TransferCash(PlayerEntity p,CashOp op,int amount)
    {
        var bank=p.Session.Account.Bank;
        long delta=op switch {
            CashOp.PayBills=>100L*amount, CashOp.PayCoins=>amount,
            CashOp.GetBills=>-100L*amount, CashOp.GetCoins=>-amount, _=>0L
        };
        if(bank.CashCents < -delta || delta>0 && bank.CashCents>long.MaxValue-delta)
        { MachineMenu(p,receipt:"Balance changed");return; }
        bool wasDirty=p.InventoryDirty;
        var before=(ItemStack[])p.Inv.Clone();
        bool ok=op switch {
            CashOp.PayBills or CashOp.Change=>TakeItem(p,Items.Dollars,amount),
            CashOp.PayCoins=>TakeItem(p,Items.Cent,amount),
            CashOp.Bill=>TakeItem(p,Items.Cent,100*amount),
            _=>true
        };
        if(!ok){MachineMenu(p,receipt:"Insufficient funds");return;}
        ItemStack output=op switch {
            CashOp.Bill or CashOp.GetBills=>ItemStack.Of(Items.Dollars,amount),
            CashOp.Change=>ItemStack.Of(Items.Cent,amount*100),
            CashOp.GetCoins=>ItemStack.Of(Items.Cent,amount),
            _=>default
        };
        if(!output.IsEmpty && !Insert(p,output).IsEmpty)
        {
            before.CopyTo(p.Inv,0);
            p.InventoryDirty=wasDirty;
            MachineMenu(p,receipt:"Inventory full. Make room in your bags.");
            return;
        }
        bank.CashCents+=delta;
        StoreCharacter(p);
        p.Dialog.InventoryChanged=null;
        SendInventory(p);
        string sum=op is CashOp.GetCoins or CashOp.PayCoins?amount+"¢":"$"+amount;
        MachineMenu(p,receipt:op==CashOp.Change ? $"Exchanged ${amount} for {amount*100}¢" :
            op==CashOp.Bill ? $"Exchanged {amount*100}¢ for ${amount}" : (delta>0?"Deposited ":"Withdrew ")+sum);
    }
}
