using System.Text;
using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>Talking to faction NPCs and looting bags. Dialogs are driven entirely by the server.</summary>
public sealed partial class Instance
{
    const float DialogRange = Balance.InteractRange + 1.5f;
    const int LumberPerSaw = 2;

    public void Interact(PlayerEntity p, int targetId)
    {
        if (!p.Alive) return;
        if (targetId==HousePlan.AtmTarget)
        {
            if(AtMachine(p)) MachineMenu(p);
            return;
        }
        if (targetId == HousePlan.CanTarget)
        {
            var house = HousePlan.HoardHouse(Layout.Buildings);
            if (!HousePlan.CanInReach(house,p.Space,p.X,p.Z)) return;
            foreach (var e in Entities.Values)
            {
                if (e is not NpcEntity keeper || keeper.TypeId!=EntityTypes.Hoarder ||
                    keeper.Space!=p.Space || keeper.Removed || !keeper.Alive) continue;
                ShowDialog(p,keeper,keeper.Def.Name,
                    "DON'T TOUCH IT!\n\nI couldn't bear to see anyone lay their greedy hands on my precious, highly collectable can of yellowfin tuna.\n\nIt was only on sale for three weeks before they pulled it off the shelves for containing alarmingly high levels of mercury.",
                    new() { ("Leave it alone", () => CloseDialog(p)) });
                p.Dialog.AtCan = true;
                break;
            }
            return;
        }
        if (targetId == Arcade.Target)
        {
            if (AtConsole(p)) ConsoleMenu(p);
            return;
        }
        if (targetId == BenchTarget)
        {
            if (FindSawBench(p, out int bx, out int bz)) BenchDialog(p, bx, bz);
            else p.Session.Notice("There is nothing here to interact with.");
            return;
        }
        ServerEntity t = null;
        if (targetId != 0)
        {
            if (Entities.TryGetValue(targetId, out ServerEntity e) && e.Space == p.Space && Dist(p, e) <= Balance.InteractRange + 0.75f) t = e;
        }
        else
        {
            float best = Balance.InteractRange + 0.25f;
            QueryNear(p.X, p.Z, best + 1f, _query);
            foreach (ServerEntity e in _query)
            {
                if (e.Space != p.Space || e.Removed || !e.Alive) continue;
                bool interactable = e is LootBagEntity || (e is NpcEntity n && n.Def.Role != NpcRole.None);
                if (!interactable) continue;
                float d = Dist(p, e);
                if (d < best)
                {
                    best = d;
                    t = e;
                }
            }
        }
        if (t == null)
        {
            p.Session.Notice("There is nothing here to interact with.");
            return;
        }
        if (t is LootBagEntity bag) OpenBag(p, bag);
        else if (t is NpcEntity npc) OpenNpc(p, npc);
    }

    int _lootRevision;

    void ShowDialog(PlayerEntity p, ServerEntity source, string title, string text, List<(string Label, Action Handler)> options, params ItemStack[] offers)
    {
        DialogState d = new() { EntityId = source.Id };
        DialogMsg m = new() { NpcId = source.Id, Title = title, Text = text };
        if (source is NpcEntity speaker)
        {
            m.Speaker = speaker.TypeId;
            m.Offers = offers;
            d.Revision = m.Revision = ++_lootRevision;
        }
        if (source is LootBagEntity bag)
        {
            // A previous row click must never take a different item after another looter changes the list.
            d.Revision = m.Revision = ++_lootRevision;
            m.Loot = bag.TypeId == EntityTypes.Timber ? LootSource.Timber : bag.TypeId == EntityTypes.Corpse ? LootSource.Remains :
                bag.Spawn != null || bag.Reward ? LootSource.Reward : LootSource.Dropped;
            m.Contents = bag.Items.GetRange(0, options.Count - 2);
        }
        foreach ((string label, Action handler) in options)
        {
            d.Handlers.Add(handler);
            m.Options.Add(label);
        }
        p.Dialog = d;
        p.Session.Send(m);
    }

    public void CloseDialog(PlayerEntity p)
    {
        if (p.Dialog == null) return;
        EndArcade(p);
        int id = p.Dialog.EntityId;
        p.Dialog = null;
        p.Session.Send(new DialogMsg { NpcId = id, Title = "", Text = "" });
    }

    public void DialogChoice(PlayerEntity p, int npcId, int option, int revision, byte target=0)
    {
        if (p.Dialog == null || p.Dialog.EntityId != npcId || !p.Alive) return;
        if (!DialogSourceValid(p))
        {
            CloseDialog(p);
            return;
        }
        if (p.Dialog.Revision != revision) return;
        if (option==255 && Entities.TryGetValue(npcId,out var speaker) && speaker is NpcEntity)
        {
            CloseDialog(p);
            return;
        }
        if (target!=0)
        {
            p.Dialog.Target?.Invoke(option,target-1);
            return;
        }
        if (option < 0 || option >= p.Dialog.Handlers.Count) return;
        p.Dialog.Handlers[option]();
    }

    void TickDialogs()
    {
        foreach (PlayerEntity p in Players)
        {
            if (p.Dialog == null) continue;
            if (!DialogSourceValid(p)) CloseDialog(p);
        }
    }

    // ------------------------------------------------------------------ loot bags

    void OpenBag(PlayerEntity p, LootBagEntity bag)
    {
        if (bag.ReservedFor != null && bag.ReservedFor != p.Session.Name)
        {
            p.Session.Notice("The bag belongs to another player.");
            return;
        }
        if (bag.ForbiddenFaction != 0 && bag.ForbiddenFaction == p.Faction)
        {
            p.Session.Notice("These spoils were taken from your own people. You cannot claim them.", NoticeKind.Warning);
            return;
        }
        if (bag.Items.Count == 0)
        {
            CloseDialog(p);
            return;
        }
        List<(string, Action)> options = new();
        // Leave room for both actions in the byte-sized option count, even for custom drops.
        int rows = Math.Min(bag.Items.Count, byte.MaxValue - 2);
        for (int i = 0; i < rows; i++)
        {
            int index = i;
            options.Add((bag.Items[i].Def?.Name ?? "Item", () => TakeFromBag(p, bag, index)));
        }
        options.Add(("Take all", () => TakeAllFromBag(p, bag)));
        options.Add(("Close", () => CloseDialog(p)));
        ShowDialog(p, bag, bag.Spawn != null || bag.Reward ? "Reward" : bag.Name, "", options);
    }

    void TakeFromBag(PlayerEntity p, LootBagEntity bag, int index)
    {
        if (bag.Removed || index >= bag.Items.Count) return;
        ItemStack s = bag.Items[index];
        ItemStack rest = Insert(p, s);
        if (!rest.IsEmpty)
        {
            p.Session.Notice("Inventory full. Make room in your bags.", NoticeKind.Warning);
        }
        if (rest.IsEmpty) bag.Items.RemoveAt(index);
        else bag.Items[index] = rest;
        AfterBagChange(bag);
    }

    void TakeAllFromBag(PlayerEntity p, LootBagEntity bag)
    {
        if (bag.Removed) return;
        bool full = false;
        for (int i = bag.Items.Count - 1; i >= 0; i--)
        {
            ItemStack rest = Insert(p, bag.Items[i]);
            if (rest.IsEmpty) bag.Items.RemoveAt(i);
            else
            {
                bag.Items[i] = rest;
                full = true;
            }
        }
        if (full) p.Session.Notice("Inventory full. Make room in your bags.", NoticeKind.Warning);
        AfterBagChange(bag);
    }

    void AfterBagChange(LootBagEntity bag)
    {
        BagChanged(bag);
        if (bag.Items.Count == 0)
        {
            if (bag.Spawn != null)
            {
                bag.Spawn.EntityId = 0;
                bag.Spawn.RespawnAt = Time + RespawnDelay(bag.Spawn);
            }
            RemoveEntity(bag, DespawnReason.Removed);
        }
    }

    // ------------------------------------------------------------------ faction NPCs

    void OpenNpc(PlayerEntity p, NpcEntity n)
    {
        EntityTypeDef def = n.Def;
        if (def.Role == NpcRole.None) return;
        string title = $"{def.Name} of {Factions.NameOf(n.Faction)}";
        bool own = n.Faction == p.Faction;
        if (n.TargetId == p.Id || (n.Aggro.ContainsKey(p.Id) && !own))
        {
            p.Session.Notice($"The {def.Name} is in no mood to talk.", NoticeKind.Warning);
            return;
        }
        RepLevel level = Rep.Level(n.Faction, p.Faction);
        if (!own && level < def.RequiredRep)
        {
            ShowDialog(p, n, title,
                $"The {def.Name} eyes you with suspicion.\n\n{Factions.NameOf(n.Faction)} only deal with outsiders they at least " +
                $"{ReputationTable.LevelName(def.RequiredRep)}. They regard {Factions.NameOf(p.Faction)} as " +
                $"{ReputationTable.LevelName(level)} ({Rep.Get(n.Faction, p.Faction)}).",
                new List<(string, Action)> { ("Leave", () => CloseDialog(p)) });
            return;
        }
        switch (def.Role)
        {
            case NpcRole.Broker: PawnWelcome(p,n); break;
            case NpcRole.Stoker:
                ShowDialog(p,n,n.Def.Name,"We call it the Cinder Maw. Every light on the block eats out of that mouth. Stand by the fire and drop a stack from your bag. You get experience, we get power. No fishing it back out.",new(){("Leave",()=>CloseDialog(p))}); break;
            case NpcRole.Banker: BankGreeting(p,n); break;
            case NpcRole.Collector: JawDialog(p,n); break;
            case NpcRole.Sawyer: SawyerDialog(p, n, title); break;
            case NpcRole.Carpenter: CarpenterDialog(p, n, title); break;
            case NpcRole.Quartermaster: QuartermasterDialog(p, n, title); break;
            case NpcRole.Elder: ElderDialog(p, n, title); break;
        }
    }

    /// <summary>Whether whatever a player's dialog came from is still there and in reach.</summary>
    bool DialogSourceValid(PlayerEntity p)
    {
        int id = p.Dialog.EntityId;
        if (id==HousePlan.AtmTarget) return AtMachine(p);
        if (id == Arcade.Target) return AtConsole(p);
        if (p.Dialog.AtCan)
            return HousePlan.CanInReach(HousePlan.HoardHouse(Layout.Buildings),p.Space,p.X,p.Z) &&
                Entities.TryGetValue(id,out var keeper) && keeper.Alive && !keeper.Removed && keeper.Space==p.Space;
        if (id < 0)
        {
            // A tile (an outdoor saw bench): id is -(tile index + 1).
            int index = -id - 1;
            int x = index % Map.Width, z = index / Map.Width;
            return UsableBench(p,x,z) && Dist(p.X, p.Z, x + .5f, z + .5f) <= DialogRange;
        }
        return Entities.TryGetValue(id, out ServerEntity e) && e.Space == p.Space && Dist(p, e) <= DialogRange && e.Alive;
    }

    // ------------------------------------------------------------------ outdoor saw bench

    /// <summary>InteractMsg target meaning "the saw bench next to me" (benches are tiles, not entities).</summary>
    public const int BenchTarget = -1;

    bool UsableBench(PlayerEntity p,int x,int z)
    {
        if (p.Space >= 0)
        {
            BuildingInfo mill = HousePlan.Workshop(Layout.Buildings);
            return mill != null && p.Space == mill.Id && Map.BlockAt(x,z) == BlockType.Table && HousePlan.Mill(mill,x,z);
        }
        return Map.BlockAt(x,z) == BlockType.SawBench &&
            Layout.TileToBuilding.TryGetValue(Map.Index(x,z),out BuildingInfo b) &&
            !b.Destroyed && BuildingKind.HasOpenDeck(b.Kind,b.Faction);
    }

    bool FindSawBench(PlayerEntity p, out int bx, out int bz)
    {
        bx = bz = 0;
        float best = Balance.InteractRange + 0.5f;
        bool found = false;
        int px = (int)MathF.Floor(p.X), pz = (int)MathF.Floor(p.Z);
        for (int z = pz - 3; z <= pz + 3; z++)
            for (int x = px - 3; x <= px + 3; x++)
            {
                if (!UsableBench(p,x,z)) continue;
                float d = Dist(p.X, p.Z, x + 0.5f, z + 0.5f);
                if (d >= best) continue;
                best = d;
                bx = x;
                bz = z;
                found = true;
            }
        return found;
    }

    void BenchDialog(PlayerEntity p, int x, int z)
    {
        int logs = CountItem(p, Items.Log);
        string text = $"Two pieces of wood make one plank.\nWood carried   {logs}     /     Planks possible   {logs/LumberPerSaw}";
        int id = -(Map.Index(x,z)+1);
        DialogState d = new() { EntityId = id };
        DialogMsg m = new() { NpcId = id, Title = "Sawmill", Text = text };
        void Cut(bool all)
        {
            if (SawLogs(p,all))
                SendNear(new EntityActionMsg { Id=p.Id, Action=EntityActionType.Mill, FromX=x+.5f, FromZ=z+.5f, Started=Time },
                    p.Space,p.X,p.Z,ViewRadius);
            BenchDialog(p,x,z);
        }
        if (logs >= LumberPerSaw)
        {
            d.Handlers.Add(() => Cut(false));
            m.Options.Add("Cut one plank");
            if (logs >= LumberPerSaw*2)
            {
                d.Handlers.Add(() => Cut(true));
                m.Options.Add($"Cut all ({logs/LumberPerSaw} planks)");
            }
        }
        d.Handlers.Add(() => CloseDialog(p));
        m.Options.Add("Leave");
        p.Dialog = d;
        p.Session.Send(m);
    }

    bool SawLogs(PlayerEntity p,bool all=true)
    {
        int count = CountItem(p,Items.Log)/LumberPerSaw;
        if (count == 0)
        {
            p.Session.Notice("You need two pieces of wood.",NoticeKind.Warning);
            return false;
        }
        if (!all) count = 1;
        // Account for slots the cut will free before spending any wood.
        int capacity = 0, cost = count*LumberPerSaw, limit = Items.Get(Items.Lumber).MaxStack;
        for (int i=InventoryLayout.FirstItem;i<InventoryLayout.Total;i++)
        {
            ItemStack stack = p.Inv[i];
            bool frees = stack.Id == Items.Log && cost >= stack.Count;
            if (stack.Id == Items.Log) cost = Math.Max(0,cost-stack.Count);
            if (!InventoryLayout.ItemSlotOpen(p.Inv,i)) continue;
            if (frees || stack.IsEmpty) capacity += limit;
            else if (stack.Id == Items.Lumber) capacity += limit-stack.Count;
        }
        if (capacity < count)
        {
            p.Session.Notice("Make room for planks first.",NoticeKind.Warning);
            return false;
        }
        if (!TakeItem(p,Items.Log,count*LumberPerSaw)) return false;
        AddStack(p,ItemStack.Of(Items.Lumber,count));
        p.Session.Notice(count == 1 ? "+1 Plank" : $"+{count} Planks");
        return true;
    }

    // Insert can merge stacks before discovering a full bag. Roll the entire
    // exchange back on failure, including payment and any partly added reward.
    bool Exchange(PlayerEntity p, ushort payment, int price, ushort reward, int amount)
    {
        ItemStack[] saved = (ItemStack[])p.Inv.Clone();
        if (!TakeItem(p,payment,price)) return false;
        if (Insert(p,ItemStack.Of(reward,amount)).IsEmpty) return true;
        saved.CopyTo(p.Inv,0);
        p.Session.Notice("Make room in your bags first.", NoticeKind.Warning);
        return false;
    }

    void SawyerDialog(PlayerEntity p, NpcEntity n, string title)
    {
        ShowDialog(p,n,title,p.Character.BoughtAxe
            ? "See that sawmill inside? Feed it two pieces of wood and you get a plank. Keep your fingers out of its way."
            : "We need more foresters in our block. I’m letting these lumber axes go cheap. Three dollars. Figured I’d get some of the youngsters into it.",
            new List<(string, Action)> { ($"Buy {Items.Get(Items.LumberjackAxe).Name}", () =>
            {
                if (CountItem(p,Items.Dollars)<3) p.Session.Notice("You need $3.", NoticeKind.Warning);
                else if (Exchange(p,Items.Dollars,3,Items.LumberjackAxe,1))
                {
                    p.Character.BoughtAxe=true;
                    p.Session.Notice("Bought a Lumber Axe for $3.",NoticeKind.Achievement);
                }
                SawyerDialog(p,n,title);
            }) }, ItemStack.Of(Items.LumberjackAxe,1));
    }

    void JawDialog(PlayerEntity p, NpcEntity n)
    {
        int count = CountItem(p, Items.Jawbone);
        string text;
        var options = new List<(string,Action)>();
        if (p.Character.JawCollection == 0)
        {
            text = "I collect jaws. See those two on the shelf? Every tooth in place.\n\n" +
                "The strays round here have a lovely bite. See?\n" +
                "<i>She rolls up her sleeve. Fresh blood trickles from a neat row of holes.</i>\n\n" +
                "I know it's naughty, but bring me five intact dog jawbones. What a treat to have the whole pack smiling at me.";
            options.Add(("Accept Jaw Collection", () =>
            {
                if (p.Character.JawCollection != 0) return;
                p.Character.JawCollection=1; p.InventoryDirty=true;
                JawDialog(p,n);
            }));
        }
        else if (p.Character.JawCollection == 1)
        {
            text = count>=5 ? "All five? Oh, lay them here, teeth up. I've been saving the top shelf. They'll have a lovely view of the door." :
                "Five whole lower jaws from the stray dogs. No gaps, mind you. A missing tooth spoils the smile.";
            if (count>=5) options.Add(("Hand over five jaws", () =>
            {
                if (p.Character.JawCollection!=1) return;
                if (Exchange(p,Items.Jawbone,5,Items.Dollars,5))
                {
                    p.Character.JawCollection=2;
                    AddXp(p, 30);
                    p.InventoryDirty=true;
                    p.Session.Notice("Jaw Collection complete   +$5",NoticeKind.Achievement);
                }
                JawDialog(p,n);
            }));
        }
        else text = "There. That one on the end. Fits the holes in my arm exactly. Here, five dollars as promised.";
        ShowDialog(p,n,"Jaw Collection",text,options,ItemStack.Of(Items.Jawbone,5),ItemStack.Of(Items.Dollars,5));
    }

    void CarpenterDialog(PlayerEntity p, NpcEntity n, string title)
    {
        int lumber = CountItem(p, Items.Lumber);
        string text = $"\"Planks make walls, but I can make you something better.\"\n\nYou carry {lumber} planks.";
        ShowDialog(p, n, title, text, new List<(string, Action)>
        {
            ("Build a Door (4 Planks)", () => { Craft(p, Items.Lumber, 4, Items.Door, 1); CarpenterDialog(p, n, title); }),
            ("Make 2 Torches (1 Plank)", () => { Craft(p, Items.Lumber, 1, Items.Torch, 2); CarpenterDialog(p, n, title); }),
            ("Leave", () => CloseDialog(p))
        },ItemStack.Of(Items.Door,1),ItemStack.Of(Items.Torch,2));
    }

    void Craft(PlayerEntity p, ushort input, int inputCount, ushort output, int outputCount)
    {
        if (!TakeItem(p, input, inputCount))
        {
            p.Session.Notice($"You need {inputCount} {Items.Get(input).Name}.", NoticeKind.Warning);
            return;
        }
        AddStack(p, ItemStack.Of(output, outputCount));
        p.Session.Notice($"+{outputCount} {Items.Get(output).Name}");
    }

    static readonly (ushort Item, int Cost)[][] QuartermasterStock =
    {
        Array.Empty<(ushort, int)>(),
        new[] { (Items.GlimmerOrb, 12), (Items.IronLongsword, 12), (Items.HexedOrb, 30) },
        new[] { (Items.ServicePistol, 12), (Items.HuntingRifle, 14), (Items.GraveCarbine, 30) },
        new[] { (Items.IronLongsword, 12), (Items.BoneCleaver, 14), (Items.ReaverScythe, 30) },
        new[] { (Items.GlimmerOrb, 12), (Items.ServicePistol, 12), (Items.HexedOrb, 30) },
        new[] { (Items.HuntingRifle, 14), (Items.ServicePistol, 12), (Items.RicochetRepeater, 30) }
    };

    void QuartermasterDialog(PlayerEntity p, NpcEntity n, string title)
    {
        int lumber = CountItem(p, Items.Lumber);
        TimeSpan wait = p.Character.QuartermasterAmmoUtc.AddMinutes(10) - DateTime.UtcNow;
        string ration = wait > TimeSpan.Zero ? $"Ammo ration (ready in {(int)wait.TotalMinutes + 1} min)" : "Collect ammo ration";
        List<(string, Action)> options = new()
        {
            (ration, () => { AmmoRation(p); QuartermasterDialog(p, n, title); })
        };
        int f = Math.Clamp(n.Faction, 0, QuartermasterStock.Length - 1);
        List<ItemStack> icons = new() { new ItemStack() };
        foreach ((ushort item, int cost) in QuartermasterStock[f])
        {
            ItemDef d = Items.Get(item);
            if (d.StarterOnly) continue;
            icons.Add(ItemStack.Of(item,1));
            options.Add(($"Requisition {d.Name} (T{d.Tier}) for {cost} Lumber", () =>
            {
                if (!TakeItem(p, Items.Lumber, cost))
                    p.Session.Notice($"You need {cost} planks.", NoticeKind.Warning);
                else
                {
                    AddStack(p, Loot.MakeWeapon(d, _rng));
                    p.Session.Notice($"Received {d.Name}.", NoticeKind.Achievement);
                }
                QuartermasterDialog(p, n, title);
            }));
        }
        options.Add(("Leave", () => CloseDialog(p)));
        ShowDialog(p, n, title, $"\"Arms for those we trust. Pay in lumber; it keeps our walls standing.\"\n\nYou carry {lumber} planks.", options, icons.ToArray());
    }

    void AmmoRation(PlayerEntity p)
    {
        if (DateTime.UtcNow < p.Character.QuartermasterAmmoUtc.AddMinutes(10))
        {
            p.Session.Notice("Come back later for another ration.", NoticeKind.Warning);
            return;
        }
        ItemDef gun = p.WeaponStack.IsEmpty ? null : p.WeaponStack.Def;
        AmmoType type = gun != null && gun.Weapon == WeaponType.Firearm && gun.Ammo != AmmoType.None ? gun.Ammo : AmmoType.Medium;
        int count = type == AmmoType.Light ? 30 : type == AmmoType.Medium ? 15 : 4;
        AddStack(p, ItemStack.Of(Items.AmmoItemFor(type), count));
        p.Character.QuartermasterAmmoUtc = DateTime.UtcNow;
        p.Session.Notice($"+{count} {Items.AmmoName(type)} Ammo");
    }

    void ElderDialog(PlayerEntity p, NpcEntity n, string title)
    {
        bool own = n.Faction == p.Faction;
        List<(string, Action)> options = new();
        string text;
        if (own)
        {
            text = $"\"Welcome home, {p.Name}. Stay close to the lamps when night falls.\"";
            options.Add(("How does this realm work?", () => ShowDialog(p, n, title, GuideText(), new List<(string, Action)>
            {
                ("Back", () => ElderDialog(p, n, title)),
                ("Leave", () => CloseDialog(p))
            })));
        }
        else
        {
            int rep = Rep.Get(n.Faction, p.Faction);
            text = $"\"Our people remember who helps us.\"\n\n{Factions.NameOf(n.Faction)} regard {Factions.NameOf(p.Faction)} as " +
                   $"{ReputationTable.LevelName(ReputationTable.LevelOf(rep))} ({rep}).";
            options.Add(("Offer 10 Wood (+20 reputation)", () => { Donate(p, n, Items.Log, 10, 20); ElderDialog(p, n, title); }));
            options.Add(("Offer 5 Planks (+35 reputation)", () => { Donate(p, n, Items.Lumber, 5, 35); ElderDialog(p, n, title); }));
            options.Add(("Offer 50 Light Ammo (+15 reputation)", () => { Donate(p, n, Items.LightAmmo, 50, 15); ElderDialog(p, n, title); }));
        }
        options.Add(("Ask about the realm", () => ShowDialog(p, n, title, RealmText(p), new List<(string, Action)>
        {
            ("Back", () => ElderDialog(p, n, title)),
            ("Leave", () => CloseDialog(p))
        })));
        options.Add(("Leave", () => CloseDialog(p)));
        ShowDialog(p, n, title, text, options);
    }

    void Donate(PlayerEntity p, NpcEntity n, ushort item, int count, int rep)
    {
        if (!TakeItem(p, item, count))
        {
            p.Session.Notice($"You need {count} {Items.Get(item).Name}.", NoticeKind.Warning);
            return;
        }
        // Hated factions are extremely hard to win back.
        if (Rep.Level(n.Faction, p.Faction) == RepLevel.Hated) rep = Math.Max(1, rep / 4);
        int v = Rep.Add(n.Faction, p.Faction, rep);
        _repDirty = true;
        p.Session.Notice($"{Factions.NameOf(n.Faction)} think better of {Factions.NameOf(p.Faction)} ({v}).", NoticeKind.Achievement);
    }

    string RealmText(PlayerEntity p)
    {
        StringBuilder sb = new();
        sb.Append($"Day {Day} of age {Generation}. ");
        double left = Clock.SecondsUntilChange(Time);
        sb.Append(IsNight ? (IsFullMoon ? "A full moon hangs overhead" : "It is night") : "It is day");
        sb.Append($"; {(IsNight ? "dawn" : "dusk")} in {(int)left / 60}:{(int)left % 60:00}.\n\n");
        foreach (string line in DescribeFactions()) sb.Append(line).Append('\n');
        sb.Append("\nHow the factions regard yours:\n");
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
        {
            if (f == p.Faction) continue;
            int v = Rep.Get(f, p.Faction);
            sb.Append($"{Factions.NameOf(f)}: {ReputationTable.LevelName(ReputationTable.LevelOf(v))} ({v})\n");
        }
        return sb.ToString().TrimEnd();
    }

    static string GuideText() =>
        "You play five characters, one per faction, in a fixed order. When one dies it is locked away and the next " +
        "faction's character must be played. When the rotation comes back round, your old character returns greatly set back.\n\n" +
        "Equip a weapon, armour, an ability and a chain. Press Shift to use your ability. Chains raise stats and gain a passive at tier 3. You start with one " +
        "bag; more bags and pouch belts drop from enemies and give you more room.\n\n" +
        "Civilians are ignored by faction guards unless their people are hated. Hurt anyone of the five factions and you stop being " +
        "a civilian until five minutes pass without it.\n\n" +
        "Buy a Lumber Axe for $3 from the sawyer, chop trees, saw wood into planks at the Sawmill, and build shelters in the wild. " +
        "Pests swarm at night, and worse things walk under a full moon.\n\n" +
        "Destroy every building of a faction and wipe out its people to remove it from the realm: with its buildings in ruins it " +
        "cannot raise new people. Buildings are rebuilt after a while, so bring them down together. The last faction standing conquers the realm, " +
        "earns rewards, and the realm is reborn.";
}
