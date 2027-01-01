using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    bool AtConsole(PlayerEntity p)
    {
        var house = Arcade.House(Layout.Buildings);
        if (!p.Alive || !Arcade.InReach(house, p.Space, p.X, p.Z)) return false;
        Arcade.Television(house, out int x, out int z);
        return Map.BlockAt(x, z) == BlockType.Crate;
    }

    // The machine is shared scenery. Each character owns their own persistent slot.
    void ConsoleMenu(PlayerEntity p, bool playing = false, string status = "")
    {
        EndArcade(p);
        ushort loaded = p.Character.ConsoleCartridge;
        var state = new DialogState { EntityId = Arcade.Target };
        var msg = new DialogMsg { NpcId = Arcade.Target, Title = "West Wood   /   Video console",
            Text = status, Cartridge = loaded, Playing = playing && loaded != 0 };
        if (msg.Playing && loaded == Items.CubeFall)
        {
            p.Game = new ArcadeSession { Seed = _rng.Next(1,int.MaxValue) };
            msg.ArcadeSeed = p.Game.Seed;
        }
        state.Revision = msg.Revision = ++_lootRevision;
        List<ItemStack> offers = new();
        void Option(string label, Action handler, ushort item = 0)
        {
            msg.Options.Add(label);
            offers.Add(item == 0 ? default : ItemStack.Of(item, 1));
            state.Handlers.Add(handler);
        }
        if (msg.Playing)
            Option("Stop playing", () => ConsoleMenu(p));
        else
        {
            if (loaded != 0)
            {
                Option("Play", () => ConsoleMenu(p, true));
                Option("Eject", () => ChangeCartridge(p, -1, 0));
            }
            HashSet<ushort> listed = new();
            for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total; i++)
            {
                int slot = i;
                ItemStack cart = p.Inv[i];
                if (cart.IsEmpty || cart.Def.Category != ItemCategory.Cartridge ||
                    !InventoryLayout.ItemSlotOpen(p.Inv, slot) || !listed.Add(cart.Id)) continue;
                Option((loaded == 0 ? "Insert   " : "Swap for   ") + cart.Def.Name,
                    () => ChangeCartridge(p, slot, cart.Id), cart.Id);
            }
        }
        Option("Leave console", () => CloseDialog(p));
        msg.Offers = offers.ToArray();
        p.Dialog = state;
        p.Session.Send(msg);
    }

    // Called only through the current, range-checked dialog. A swap reuses the
    // incoming item's slot, so even a full pack can never lose either cartridge.
    void ChangeCartridge(PlayerEntity p, int slot, ushort incoming)
    {
        ushort old = p.Character.ConsoleCartridge;
        if (slot >= 0)
        {
            ItemStack item = p.Inv[slot];
            if (item.Id != incoming || item.Count != 1 || item.Def.Category != ItemCategory.Cartridge ||
                !InventoryLayout.ItemSlotOpen(p.Inv, slot))
            {
                ConsoleMenu(p, false, "Your inventory changed. Select a cartridge again.");
                return;
            }
            p.SetSlot(slot, old == 0 ? default : ItemStack.Of(old, 1));
        }
        else if (old == 0 || !Insert(p, ItemStack.Of(old, 1)).IsEmpty)
        {
            ConsoleMenu(p, false, "Free one inventory slot to eject the cartridge.");
            return;
        }
        p.Character.ConsoleCartridge = incoming;
        StoreCharacter(p);
        Server.Accounts.Save(p.Session.Account);
        ConsoleMenu(p, false, incoming == 0 ? "Cartridge returned to your bag." : Arcade.Seated);
    }
}
