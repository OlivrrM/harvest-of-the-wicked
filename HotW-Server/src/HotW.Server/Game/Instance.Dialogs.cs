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

    void ShowDialog(PlayerEntity p, ServerEntity source, string title, string text, List<(string Label, Action Handler)> options)
    {
        DialogState d = new() { EntityId = source.Id };
        DialogMsg m = new() { NpcId = source.Id, Title = title, Text = text };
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
        int id = p.Dialog.EntityId;
        p.Dialog = null;
        p.Session.Send(new DialogMsg { NpcId = id, Title = "", Text = "" });
    }

    public void DialogChoice(PlayerEntity p, int npcId, int option)
    {
        if (p.Dialog == null || p.Dialog.EntityId != npcId || !p.Alive) return;
        if (!DialogSourceValid(p))
        {
            CloseDialog(p);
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
        for (int i = 0; i < bag.Items.Count && i < 8; i++)
        {
            int index = i;
            ItemStack s = bag.Items[i];
            options.Add(($"Take {Label(s)}", () => TakeFromBag(p, bag, index)));
        }
        options.Add(("Take everything", () => TakeAllFromBag(p, bag)));
        options.Add(("Close", () => CloseDialog(p)));
        StringBuilder sb = new();
        foreach (ItemStack s in bag.Items) sb.Append("- ").Append(Label(s)).Append('\n');
        ShowDialog(p, bag, "Loot", sb.ToString().TrimEnd(), options);
    }

    static string Label(ItemStack s)
    {
        ItemDef d = s.Def;
        if (d == null) return "?";
        if (d.IsWeapon) return $"{d.Name} (T{d.Tier} {Items.WeaponTypeName(d.Weapon)})";
        return s.Count > 1 ? $"{s.Count} {d.Name}" : d.Name;
    }

    void TakeFromBag(PlayerEntity p, LootBagEntity bag, int index)
    {
        if (bag.Removed || index >= bag.Items.Count) return;
        ItemStack s = bag.Items[index];
        ItemStack rest = Insert(p, s);
        if (rest.Count == s.Count && !rest.IsEmpty)
        {
            p.Session.Notice("Your bags are full.", NoticeKind.Warning);
        }
        if (rest.IsEmpty) bag.Items.RemoveAt(index);
        else bag.Items[index] = rest;
        AfterBagChange(p, bag);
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
        if (full) p.Session.Notice("Your bags are full.", NoticeKind.Warning);
        AfterBagChange(p, bag);
    }

    void AfterBagChange(PlayerEntity p, LootBagEntity bag)
    {
        if (bag.Items.Count == 0)
        {
            CloseDialog(p);
            if (bag.Spawn != null)
            {
                bag.Spawn.EntityId = 0;
                bag.Spawn.RespawnAt = Time + RespawnDelay(bag.Spawn);
            }
            RemoveEntity(bag, DespawnReason.Removed);
        }
        else
        {
            OpenBag(p, bag);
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
        if (id < 0)
        {
            // A tile (an outdoor saw bench): id is -(tile index + 1).
            int index = -id - 1;
            int x = index % Map.Width, z = index / Map.Width;
            return p.Space == 0 && Map.BlockAt(x, z) == BlockType.SawBench && Dist(p.X, p.Z, x + 0.5f, z + 0.5f) <= DialogRange;
        }
        return Entities.TryGetValue(id, out ServerEntity e) && e.Space == p.Space && Dist(p, e) <= DialogRange && e.Alive;
    }

    // ------------------------------------------------------------------ outdoor saw bench

    /// <summary>InteractMsg target meaning "the saw bench next to me" (benches are tiles, not entities).</summary>
    public const int BenchTarget = -1;

    /// <summary>The nearest saw bench on a standing building's deck within reach, outdoors.</summary>
    bool FindSawBench(PlayerEntity p, out int bx, out int bz)
    {
        bx = bz = 0;
        if (p.Space != 0) return false;
        float best = Balance.InteractRange + 0.5f;
        bool found = false;
        int px = (int)MathF.Floor(p.X), pz = (int)MathF.Floor(p.Z);
        for (int z = pz - 3; z <= pz + 3; z++)
            for (int x = px - 3; x <= px + 3; x++)
            {
                if (Map.BlockAt(x, z) != BlockType.SawBench) continue;
                if (!Layout.TileToBuilding.TryGetValue(Map.Index(x, z), out BuildingInfo b)) continue;
                if (b.Destroyed || !BuildingKind.HasOpenDeck(b.Kind, b.Faction)) continue;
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
        string text = $"A circular saw on a heavy bench, its blade dark with sap. {LumberPerSaw} logs make 1 lumber.\n\nYou carry {logs} log{(logs == 1 ? "" : "s")}.";
        int id = -(Map.Index(x, z) + 1);
        DialogState d = new() { EntityId = id };
        DialogMsg m = new() { NpcId = id, Title = "Saw Bench", Text = text };
        d.Handlers.Add(() =>
        {
            SawLogs(p);
            BenchDialog(p, x, z);
        });
        m.Options.Add("Saw all my logs");
        d.Handlers.Add(() => CloseDialog(p));
        m.Options.Add("Leave");
        p.Dialog = d;
        p.Session.Send(m);
    }

    /// <summary>Turns a player's logs into lumber (the sawyer and the outdoor saw bench share this).</summary>
    void SawLogs(PlayerEntity p)
    {
        int have = CountItem(p, Items.Log);
        int lumber = have / LumberPerSaw;
        if (lumber == 0)
        {
            p.Session.Notice($"You need at least {LumberPerSaw} logs.", NoticeKind.Warning);
            return;
        }
        TakeItem(p, Items.Log, lumber * LumberPerSaw);
        AddStack(p, ItemStack.Of(Items.Lumber, lumber));
        p.Session.Notice($"+{lumber} Lumber");
    }

    void SawyerDialog(PlayerEntity p, NpcEntity n, string title)
    {
        int logs = CountItem(p, Items.Log);
        string text = $"\"Bring me logs from the wild and I'll saw them into lumber. {LumberPerSaw} logs make 1 lumber.\"\n\nYou carry {logs} log{(logs == 1 ? "" : "s")}.";
        ShowDialog(p, n, title, text, new List<(string, Action)>
        {
            ("Saw all my logs", () =>
            {
                SawLogs(p);
                SawyerDialog(p, n, title);
            }),
            ("Lend me an axe", () =>
            {
                bool hasAxe = CountItem(p, Items.LumberjackAxe) > 0 || p.WeaponStack.Id == Items.LumberjackAxe;
                if (hasAxe) p.Session.Notice("\"You already have one. Go and use it.\"");
                else
                {
                    AddStack(p, new ItemStack(Items.LumberjackAxe, 1, 0));
                    p.Session.Notice("Received a Lumberjack Axe. Equip it to fell trees.", NoticeKind.Achievement);
                }
                SawyerDialog(p, n, title);
            }),
            ("Leave", () => CloseDialog(p))
        });
    }

    void CarpenterDialog(PlayerEntity p, NpcEntity n, string title)
    {
        int lumber = CountItem(p, Items.Lumber);
        string text = $"\"Lumber makes walls, but I can make you something better.\"\n\nYou carry {lumber} lumber.";
        ShowDialog(p, n, title, text, new List<(string, Action)>
        {
            ("Build a Door (4 Lumber)", () => { Craft(p, Items.Lumber, 4, Items.Door, 1); CarpenterDialog(p, n, title); }),
            ("Make 2 Torches (1 Lumber)", () => { Craft(p, Items.Lumber, 1, Items.Torch, 2); CarpenterDialog(p, n, title); }),
            ("Leave", () => CloseDialog(p))
        });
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
        foreach ((ushort item, int cost) in QuartermasterStock[f])
        {
            ItemDef d = Items.Get(item);
            options.Add(($"Requisition {d.Name} (T{d.Tier}) for {cost} Lumber", () =>
            {
                if (!TakeItem(p, Items.Lumber, cost))
                    p.Session.Notice($"You need {cost} lumber.", NoticeKind.Warning);
                else
                {
                    AddStack(p, Loot.MakeWeapon(d, _rng));
                    p.Session.Notice($"Received {d.Name}.", NoticeKind.Achievement);
                }
                QuartermasterDialog(p, n, title);
            }));
        }
        options.Add(("Leave", () => CloseDialog(p)));
        ShowDialog(p, n, title, $"\"Arms for those we trust. Pay in lumber; it keeps our walls standing.\"\n\nYou carry {lumber} lumber.", options);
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
            options.Add(("Offer 10 Logs (+20 reputation)", () => { Donate(p, n, Items.Log, 10, 20); ElderDialog(p, n, title); }));
            options.Add(("Offer 5 Lumber (+35 reputation)", () => { Donate(p, n, Items.Lumber, 5, 35); ElderDialog(p, n, title); }));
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
        "Whatever you wear is always in use: a weapon, armour, a hat that favours one kind of weapon, and a chain. You start with one " +
        "bag; more bags and pouch belts drop from enemies and give you more room.\n\n" +
        "Civilians are ignored by faction guards unless their people are hated. Hurt anyone of the five factions and you stop being " +
        "a civilian until five minutes pass without it.\n\n" +
        "Ask the sawyer for a lumberjack axe, chop trees, have logs sawn into lumber at the Sawmill, and build shelters in the wild. " +
        "Pests swarm at night, and worse things walk under a full moon.\n\n" +
        "Destroy every building of a faction and wipe out its people to remove it from the realm: with its buildings in ruins it " +
        "cannot raise new people. Buildings are rebuilt after a while, so bring them down together. The last faction standing conquers the realm, " +
        "earns rewards, and the realm is reborn.";
}
