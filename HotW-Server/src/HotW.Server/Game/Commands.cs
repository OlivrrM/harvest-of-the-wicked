using System.Globalization;
using System.Text;
using HotW.Server.Core;
using HotW.Server.Data;
using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>Chat, slash commands for players and admins, and the server console.</summary>
public static class Commands
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static string Clean(string text)
    {
        StringBuilder sb = new(text.Length);
        foreach (char c in text)
            if (!char.IsControl(c)) sb.Append(c);
        return sb.ToString().Trim();
    }

    public static void Chat(GameServer server, Instance inst, PlayerEntity p, string text)
    {
        text = Clean(text ?? "");
        if (text.Length == 0) return;
        if (text.Length > Protocol.MaxChatLength) text = text[..Protocol.MaxChatLength];
        if (text[0] == '/')
        {
            try
            {
                Command(server, inst, p, text);
            }
            catch (Exception e)
            {
                Log.Error($"Command '{text}' from {p.Name} failed: {e}");
                p.Session.System("That command failed.");
            }
            return;
        }
        if (!RateOk(inst, p)) return;
        ChatMsg m = new() { Channel = ChatChannel.Instance, Sender = p.Name, SenderFaction = (byte)p.Faction, Text = text };
        foreach (PlayerEntity other in inst.Players) other.Session.Send(m);
    }

    static bool RateOk(Instance inst, PlayerEntity p)
    {
        if (inst.Time < p.NextChatAt)
        {
            p.Session.System("You are talking too fast.");
            return false;
        }
        p.NextChatAt = inst.Time + 0.6;
        return true;
    }

    /// <summary>/help, one command per line so nothing is cut off.</summary>
    static readonly string[] HelpLines =
    {
        "Commands:",
        "  /f <message> - faction chat",
        "  /w <name> <message> - whisper",
        "  /who - who is in this realm",
        "  /time - day, night and the moon",
        "  /pos - your position",
        "  /rep - how the factions regard you",
        "  /realm - the state of the factions",
        "  /stuck - return to your base (every 2 minutes)",
        "  /roll - roll 1-100",
        "  /fog on|off|reset, /fog <start> <end> [strength] - your own fog settings (kept on your computer)"
    };

    static readonly string[] AdminHelpLines =
    {
        "Admin commands:",
        "  /give <item> [count]",
        "  /corpse, /testitem <id>   F3 animation tests",
        "  /equip <item> - wear it at once",
        "  /unequip <weapon|armour|ability|chain> - take it off",
        "  /place <item> <dx> <dz> - put a wall, door or torch next to you",
        "  /chop - fell the nearest tree, leaving a stump",
        "  /buildinghp <percent> - set the nearest building's health (fire below 50)",
        "  /tpb <building> - go to your faction's building (e.g. medic)",
        "  /items - list items",
        "  /spawn <type> [count]",
        "  /types - list creatures",
        "  /tp <x> <z>",
        "  /tpto <player>",
        "  /summon <player>",
        "  /level <n>",
        "  /xp <n>",
        "  /prof <melee|firearm|orb> <points>",
        "  /heal",
        "  /god",
        "  /kill - kill the nearest creature",
        "  /die - fall dead on the spot (to test death and waking up)",
        "  /settime <day|dusk|night|fullmoon|seconds>",
        "  /eliminate <faction>",
        "  /ruin <faction> [people] - destroy all its buildings and empty its population (people: kill them all too)",
        "  /setrep <observer> <subject> <value>",
        "  /reset [winner]",
        "  /save",
        "  /announce <message>",
        "  /kick <name>"
    };

    /// <summary>Sends a long list a few entries per line.</summary>
    static void SystemList(Session s, string title, IEnumerable<string> entries, int perLine)
    {
        s.System(title);
        List<string> line = new();
        foreach (string e in entries)
        {
            line.Add(e);
            if (line.Count < perLine) continue;
            s.System("  " + string.Join(", ", line));
            line.Clear();
        }
        if (line.Count > 0) s.System("  " + string.Join(", ", line));
    }

    static void Command(GameServer server, Instance inst, PlayerEntity p, string text)
    {
        string[] parts = text[1..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return;
        string cmd = parts[0].ToLowerInvariant();
        string rest = parts.Length > 1 ? text[(text.IndexOf(' ') + 1)..].Trim() : "";
        Session s = p.Session;
        switch (cmd)
        {
            case "help":
            case "?":
                foreach (string line in HelpLines) s.System(line);
                if (s.IsAdmin)
                    foreach (string line in AdminHelpLines) s.System(line);
                return;
            case "f":
            case "faction":
            {
                if (rest.Length == 0 || !RateOk(inst, p)) return;
                ChatMsg m = new() { Channel = ChatChannel.Faction, Sender = p.Name, SenderFaction = (byte)p.Faction, Text = rest };
                foreach (PlayerEntity other in inst.Players)
                    if (other.Faction == p.Faction) other.Session.Send(m);
                return;
            }
            case "w":
            case "whisper":
            case "tell":
            {
                if (parts.Length < 3 || !RateOk(inst, p)) return;
                PlayerEntity target = server.FindPlayer(parts[1]);
                if (target == null)
                {
                    s.System($"{parts[1]} is not online.");
                    return;
                }
                string msg = rest[(rest.IndexOf(' ') + 1)..];
                target.Session.Send(new ChatMsg { Channel = ChatChannel.Whisper, Sender = p.Name, SenderFaction = (byte)p.Faction, Text = msg });
                s.Send(new ChatMsg { Channel = ChatChannel.Whisper, Sender = "to " + target.Name, SenderFaction = (byte)target.Faction, Text = msg });
                return;
            }
            case "who":
                SystemList(s, $"{inst.Players.Count} in {inst.Name}:",
                    inst.Players.Select(o => $"{o.Name} ({Factions.NameOf(o.Faction)}, lv {o.Level})"), 3);
                return;
            case "time":
            {
                double left = inst.Clock.SecondsUntilChange(inst.Time);
                string phase = inst.IsFullMoon ? "full moon night" : inst.IsNight ? "night" : "day";
                s.System($"Day {inst.Day}, {phase}. {(inst.IsNight ? "Dawn" : "Dusk")} in {(int)left / 60}:{(int)left % 60:00}.");
                return;
            }
            case "pos":
                s.System($"Position {p.X.ToString("0.0", Inv)}, {p.Z.ToString("0.0", Inv)} (space {p.Space})");
                return;
            case "rep":
            {
                s.System("How others regard you:");
                for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
                {
                    if (f == p.Faction) continue;
                    int v = inst.Rep.Get(f, p.Faction);
                    s.System($"  {Factions.NameOf(f)}: {ReputationTable.LevelName(ReputationTable.LevelOf(v))} ({v})");
                }
                return;
            }
            case "realm":
                foreach (string line in inst.DescribeFactions()) s.System(line);
                return;
            case "stuck":
                if (inst.Time < p.NextStuckAllowed)
                {
                    s.System($"You can use /stuck again in {(int)(p.NextStuckAllowed - inst.Time)} seconds.");
                    return;
                }
                p.NextStuckAllowed = inst.Time + 120;
                inst.AdminTeleport(p, inst.Layout.PlayerSpawnX[p.Faction], inst.Layout.PlayerSpawnZ[p.Faction]);
                s.System("You were returned to your faction's base.");
                return;
            case "roll":
            {
                if (!RateOk(inst, p)) return;
                int roll = Random.Shared.Next(1, 101);
                ChatMsg m = new() { Channel = ChatChannel.System, Sender = "", Text = $"{p.Name} rolls {roll} (1-100)." };
                foreach (PlayerEntity other in inst.Players)
                    if (other.Space == p.Space && MathF.Abs(other.X - p.X) < 30 && MathF.Abs(other.Z - p.Z) < 30) other.Session.Send(m);
                return;
            }
        }

        if (!s.IsAdmin)
        {
            s.System("Unknown command. Type /help.");
            return;
        }
        Log.Info($"Admin {s.Name}: {text}");
        switch (cmd)
        {
            case "resetmyprogress":
                if(rest.Length!=0)return;
                long now=Environment.TickCount64;
                if(p.ResetRequestedAt==0 || now-p.ResetRequestedAt>7000)
                {
                    p.ResetRequestedAt=now;
                    s.Notice("Erase ALL characters, storage, rewards and local cartridge progress? Ctrl + Delete again within 7s.",NoticeKind.Warning);
                }
                else if(now-p.ResetRequestedAt>=450) server.ResetOwnProgress(s);
                return;
            case "corpse":
            {
                // No NPC death, rewards or kill credit. Use a fresh, normally expiring drop.
                inst.DropBag(p.X, p.Z, p.Space, new List<ItemStack> { ItemStack.Of(Items.LightAmmo, 1) },
                    0, fresh: true, corpse: true);
                s.System("Remains spawned. Step aside to inspect them.");
                return;
            }
            case "arcade":
            {
                var house = Arcade.House(inst.Layout.Buildings);
                if (house == null || house.Destroyed || house.OnFire) { s.System("The console house is unavailable."); return; }
                Arcade.Television(house, out int tvX, out int tvZ);
                int turn = HouseStyle.Turns(house);
                inst.AdminTeleport(p, tvX + .5f + (turn < 2 ? 1 : -1),
                    tvZ + .5f + (turn == 0 || turn == 3 ? 1 : -1));
                return;
            }
            case "testitem":
            {
                ItemDef item = ushort.TryParse(rest, out ushort key) ? Items.Get(key) : null;
                if (item == null || item.NpcOnly) { s.System("Choose a player item."); return; }
                ItemStack stack = new(item.Id, 1, (ushort)item.AmmoCapacity);
                s.System(inst.Insert(p, stack).IsEmpty ? $"Added {item.Name}." : "Inventory full. Free a slot or add a bag.");
                return;
            }
            case "give":
            {
                if (parts.Length < 2)
                {
                    s.System("Usage: /give <item name or id> [count]");
                    return;
                }
                int count = 1;
                string name = rest;
                if (parts.Length > 2 && int.TryParse(parts[^1], out int c))
                {
                    count = Math.Clamp(c, 1, 9999);
                    name = rest[..rest.LastIndexOf(' ')];
                }
                ItemDef d = ushort.TryParse(name, out ushort id) ? Items.Get(id) : Items.FindByName(name);
                if (d == null)
                {
                    s.System($"No item called '{name}'. Try /items.");
                    return;
                }
                if (d.IsWeapon)
                {
                    for (int i = 0; i < Math.Min(count, 4); i++) inst.AddStack(p, new ItemStack(d.Id, 1, (ushort)d.AmmoCapacity));
                }
                else
                {
                    inst.AddStack(p, ItemStack.Of(d.Id, count));
                }
                s.System($"Gave {count} x {d.Name}.");
                return;
            }
            case "equip":
            {
                ItemDef d = rest.Length == 0 ? null : (ushort.TryParse(rest, out ushort eid) ? Items.Get(eid) : Items.FindByName(rest));
                if (d == null)
                {
                    s.System("Usage: /equip <item name or id> (a weapon, armour, ability item or chain)");
                    return;
                }
                if (!inst.AdminEquip(p, d))
                {
                    s.System($"{d.Name} is not something you wear.");
                    return;
                }
                s.System($"Equipped {d.Name}.");
                return;
            }
            case "unequip":
            {
                int slot = rest.ToLowerInvariant() switch
                {
                    "weapon" => InventoryLayout.Weapon,
                    "armour" or "armor" => InventoryLayout.Armour,
                    "ability" => InventoryLayout.Ability,
                    "chain" => InventoryLayout.Chain,
                    _ => -1
                };
                if (slot < 0)
                {
                    s.System("Usage: /unequip weapon|armour|ability|chain");
                    return;
                }
                s.System(inst.AdminUnequip(p, slot) ? "Taken off and put in your bags." : "Nothing is worn there.");
                return;
            }
            case "chop":
                if (!inst.AdminChop(p)) s.System("No tree within 8 tiles.");
                return;
            case "buildinghp":
            {
                if (parts.Length < 2 || !float.TryParse(parts[1], NumberStyles.Float, Inv, out float pct))
                {
                    s.System("Usage: /buildinghp <percent> (the building you are in, or the nearest one)");
                    return;
                }
                BuildingInfo b = inst.AdminNearestBuilding(p);
                if (b == null)
                {
                    s.System("No building nearby.");
                    return;
                }
                inst.AdminSetBuildingHp(b, pct / 100f);
                s.System($"{b.Name} now has {b.Hp}/{b.MaxHp} health.");
                return;
            }
            case "tpb":
            {
                BuildingInfo b = inst.Layout.Buildings
                    .Where(x => x.Name.Equals(rest.Trim(), StringComparison.OrdinalIgnoreCase))
                    .OrderBy(x => x.Faction == p.Faction ? 0 : 1).FirstOrDefault();
                if (b == null)
                {
                    s.System("Usage: /tpb <building name>, e.g. /tpb medic (your faction's first)");
                    return;
                }
                inst.AdminTeleport(p, b.OutX + 0.5f, b.OutZ + 0.5f);
                return;
            }
            case "place":
            {
                // /place <item> <dx> <dz>: drops a placeable item's block next to you, ignoring the build rules.
                if (parts.Length < 4 || !int.TryParse(parts[^2], out int dx) || !int.TryParse(parts[^1], out int dz))
                {
                    s.System("Usage: /place <item name or id> <dx> <dz> (tiles from where you stand)");
                    return;
                }
                string name = string.Join(' ', parts[1..^2]);
                ItemDef d = ushort.TryParse(name, out ushort pid) ? Items.Get(pid) : Items.FindByName(name);
                if (d == null || d.PlacesBlock == BlockType.None)
                {
                    s.System($"'{name}' is not something you can place. Try lumber, door or torch.");
                    return;
                }
                int px = (int)MathF.Floor(p.X) + dx, pz = (int)MathF.Floor(p.Z) + dz;
                if (!inst.AdminPlace(p, d, px, pz)) s.System("You can only place things outdoors in the world.");
                return;
            }
            case "items":
                SystemList(s, "Items (id name):", Items.All.Where(i => !i.NpcOnly).Select(i => $"{i.Id} {i.Name}"), 4);
                return;
            case "types":
                SystemList(s, "Creatures (id name):", EntityTypes.All.Where(t => t.Kind != EntityKind.Player).Select(t => $"{t.Id} {t.Name}"), 4);
                return;
            case "spawn":
            {
                if (parts.Length < 2)
                {
                    s.System("Usage: /spawn <type name or id> [count]");
                    return;
                }
                int count = 1;
                string name = rest;
                if (parts.Length > 2 && int.TryParse(parts[^1], out int c))
                {
                    count = Math.Clamp(c, 1, 50);
                    name = rest[..rest.LastIndexOf(' ')];
                }
                EntityTypeDef def = ushort.TryParse(name, out ushort id) ? EntityTypes.Get(id) : EntityTypes.FindByName(name);
                if (def == null || def.Kind == EntityKind.Player || def.Kind == EntityKind.LootBag)
                {
                    s.System($"No creature called '{name}'. Try /types.");
                    return;
                }
                int faction = def.Faction != 0 ? def.Faction : FactionId.Hollow;
                int spawned = 0;
                for (int i = 0; i < count; i++)
                {
                    float a = i * 2.4f;
                    float x = p.X + MathF.Cos(a) * 3f, z = p.Z + MathF.Sin(a) * 3f;
                    if (Collision.Overlaps(inst.Map, x, z, Math.Max(def.Radius, def.RadiusTo), faction)) { x = p.X; z = p.Z; }
                    if (inst.SpawnNpc(def.Id, faction, x, z, null) != null) spawned++;
                }
                s.System($"Spawned {spawned} x {def.Name}.");
                return;
            }
            case "tp":
                if (parts.Length >= 3 && float.TryParse(parts[1], NumberStyles.Float, Inv, out float tx) && float.TryParse(parts[2], NumberStyles.Float, Inv, out float tz))
                {
                    inst.AdminTeleport(p, tx, tz);
                    s.System($"Teleported to {tx}, {tz}.");
                }
                else s.System("Usage: /tp <x> <z>");
                return;
            case "tpto":
            {
                PlayerEntity t = parts.Length >= 2 ? server.FindPlayer(parts[1]) : null;
                if (t == null || t.Session.Selected != inst)
                {
                    s.System("No such player in this realm.");
                    return;
                }
                inst.AdminTeleport(p, t.X, t.Z);
                return;
            }
            case "summon":
            {
                PlayerEntity t = parts.Length >= 2 ? server.FindPlayer(parts[1]) : null;
                if (t == null || t.Session.Selected != inst)
                {
                    s.System("No such player in this realm.");
                    return;
                }
                inst.AdminTeleport(t, p.X, p.Z);
                return;
            }
            case "level":
                if (parts.Length >= 2 && int.TryParse(parts[1], out int lv))
                {
                    inst.SetLevel(p, lv);
                    s.System($"Level set to {p.Level}.");
                }
                return;
            case "xp":
                if (parts.Length >= 2 && long.TryParse(parts[1], out long xp)) inst.AddXp(p, xp);
                return;
            case "prof":
            {
                if (parts.Length < 3 || !int.TryParse(parts[2], out int pts))
                {
                    s.System("Usage: /prof <melee|firearm|orb> <points>");
                    return;
                }
                WeaponType t = parts[1].ToLowerInvariant() switch
                {
                    "melee" or "finesse" => WeaponType.Melee,
                    "firearm" or "gun" or "precision" => WeaponType.Firearm,
                    "orb" or "invocation" => WeaponType.Orb,
                    _ => WeaponType.None
                };
                if (t == WeaponType.None) return;
                p.Character.ProfPoints[(int)t] = Math.Max(0, pts);
                inst.RecalcStats(p);
                s.System($"{Balance.StatName(t)} is now {p.StatFor(t)}.");
                return;
            }
            case "heal":
                p.Hp = p.MaxHp;
                p.SlowTimer = 0;
                return;
            case "god":
                p.GodMode = !p.GodMode;
                s.System(p.GodMode ? "God mode on." : "God mode off.");
                return;
            case "die":
                inst.AdminKill(p, null);
                return;
            case "kill":
            {
                ServerEntity t = inst.Nearest(p, 8f, e => e != p && e.Targetable && !(e is PlayerEntity));
                if (t == null)
                {
                    s.System("Nothing to kill nearby.");
                    return;
                }
                inst.AdminKill(t, p);
                return;
            }
            case "settime":
            {
                if (parts.Length < 2) return;
                DayNightCycle c = inst.Clock;
                double cycleStart = Math.Floor(inst.Time / c.CycleLength) * c.CycleLength;
                double t;
                switch (parts[1].ToLowerInvariant())
                {
                    // Past the dawn fade (at most a minute), so the world shows in full daylight at once.
                    case "day": t = cycleStart + c.CycleLength + 65; break;
                    case "dusk": t = cycleStart + c.DayLength - 20; break;
                    case "night": t = cycleStart + c.DayLength + 30; break;
                    case "fullmoon":
                    {
                        long cycle = c.CycleIndex(inst.Time);
                        int guard = 0;
                        while (!c.IsFullMoonNight(cycle) && guard++ < 10000) cycle++;
                        t = cycle * c.CycleLength + c.DayLength + 30;
                        break;
                    }
                    default:
                        if (!double.TryParse(parts[1], NumberStyles.Float, Inv, out t)) return;
                        break;
                }
                inst.SetTime(t);
                s.System($"Time set: day {inst.Day}, {(inst.IsFullMoon ? "full moon" : inst.IsNight ? "night" : "day")}.");
                return;
            }
            case "ruin":
                if (parts.Length >= 2 && int.TryParse(parts[1], out int rf) && Factions.IsPlayable(rf))
                    s.System(inst.Ruin(rf, parts.Length >= 3 && parts[2] == "people"));
                else s.System("Usage: /ruin <faction 1-5> [people]");
                return;
            case "eliminate":
                if (parts.Length >= 2 && int.TryParse(parts[1], out int ef) && Factions.IsPlayable(ef)) inst.Eliminate(ef);
                else s.System("Usage: /eliminate <faction 1-5>");
                return;
            case "setrep":
                if (parts.Length >= 4 && int.TryParse(parts[1], out int ob) && int.TryParse(parts[2], out int sb2) && int.TryParse(parts[3], out int val))
                {
                    inst.Rep.Set(ob, sb2, val);
                    inst.MarkRepDirty();
                    s.System($"{Factions.NameOf(ob)} now regard {Factions.NameOf(sb2)} at {inst.Rep.Get(ob, sb2)}.");
                }
                else s.System("Usage: /setrep <observer faction> <subject faction> <value>");
                return;
            case "reset":
            {
                int winner = parts.Length >= 2 && int.TryParse(parts[1], out int w) ? w : 0;
                inst.ForceReset(winner);
                return;
            }
            case "save":
                server.SaveAll();
                s.System("Saved.");
                return;
            case "announce":
                server.BroadcastAll(new NoticeMsg { Kind = NoticeKind.Broadcast, Text = rest });
                return;
            case "kick":
            {
                Session t = parts.Length >= 2 ? (server.FindOnline(parts[1]) ?? server.FindPlayer(parts[1])?.Session) : null;
                if (t == null)
                {
                    s.System("Not online.");
                    return;
                }
                t.Conn.Kick(parts.Length > 2 ? rest[(rest.IndexOf(' ') + 1)..] : "Kicked by an admin.");
                return;
            }
            default:
                s.System("Unknown command. Type /help.");
                return;
        }
    }

    // ------------------------------------------------------------------ server console

    public static IEnumerable<string> Console(GameServer server, string line)
    {
        string[] parts = (line ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) yield break;
        string cmd = parts[0].ToLowerInvariant();
        string rest = parts.Length > 1 ? line.Trim()[(line.Trim().IndexOf(' ') + 1)..] : "";
        switch (cmd)
        {
            case "help":
                yield return "Commands: status, players, instances, save, say <text>, kick <user>, ban <user>, unban <user>, admin <user>, " +
                             "eliminate <instance> <faction>, reset <instance> [winner], history <instance>, debug on|off, stop";
                break;
            case "status":
                yield return $"{server.SessionCount} connections, {server.Sessions.Count(s => s.State == SessionState.InWorld)} playing, " +
                             $"{server.Accounts.Count} accounts, average tick {server.AverageTickMs:0.00} ms";
                break;
            case "players":
                foreach (Instance inst in server.Instances)
                    foreach (PlayerEntity p in inst.Players)
                        yield return $"{inst.Name}: {p.Name} ({p.Session.Name}, {Factions.NameOf(p.Faction)}, lv {p.Level}, {p.Session.Conn.Ip})";
                break;
            case "instances":
                foreach (Instance inst in server.Instances)
                {
                    yield return $"[{inst.Id}] {inst.Name}: {inst.StatusText} {inst.Players.Count} players, seed {inst.State.Seed}";
                    foreach (string l in inst.DescribeFactions()) yield return "    " + l;
                }
                break;
            case "save":
                server.SaveAll();
                yield return "Saved.";
                break;
            case "say":
            case "broadcast":
                server.BroadcastAll(new NoticeMsg { Kind = NoticeKind.Broadcast, Text = rest });
                server.BroadcastAll(new ChatMsg { Channel = ChatChannel.System, Sender = "", Text = "[Server] " + rest });
                yield return "Sent.";
                break;
            case "kick":
            {
                Session s = parts.Length > 1 ? server.FindOnline(parts[1]) : null;
                if (s == null) { yield return "Not online."; break; }
                s.Conn.Kick("Kicked by the server.");
                yield return "Kicked.";
                break;
            }
            case "ban":
            case "unban":
            case "admin":
            {
                AccountRecord a = parts.Length > 1 ? server.Accounts.Find(parts[1]) : null;
                if (a == null) { yield return "No such account."; break; }
                if (cmd == "admin") a.IsAdmin = !a.IsAdmin;
                else a.Banned = cmd == "ban";
                server.Accounts.Save(a);
                if (cmd == "ban") server.FindOnline(a.Username)?.Conn.Kick("You have been banned.");
                yield return $"{a.Username}: admin={a.IsAdmin} banned={a.Banned}";
                break;
            }
            case "eliminate":
            {
                Instance inst = parts.Length > 2 && int.TryParse(parts[1], out int id) ? server.FindInstance(id) : null;
                if (inst == null || !int.TryParse(parts[2], out int f)) { yield return "Usage: eliminate <instance id> <faction 1-5>"; break; }
                inst.Eliminate(f);
                yield return "Done.";
                break;
            }
            case "reset":
            {
                Instance inst = parts.Length > 1 && int.TryParse(parts[1], out int id) ? server.FindInstance(id) : null;
                if (inst == null) { yield return "Usage: reset <instance id> [winning faction]"; break; }
                inst.ForceReset(parts.Length > 2 && int.TryParse(parts[2], out int w) ? w : 0);
                yield return "Resetting.";
                break;
            }
            case "history":
            {
                Instance inst = parts.Length > 1 && int.TryParse(parts[1], out int id) ? server.FindInstance(id) : null;
                if (inst == null) { yield return "Usage: history <instance id>"; break; }
                foreach (HistoryEntry h in inst.State.History) yield return $"{h.Utc:yyyy-MM-dd HH:mm} age {h.Generation}: {h.Text}";
                break;
            }
            case "debug":
                Log.DebugEnabled = parts.Length > 1 && parts[1] == "on";
                yield return "Debug logging " + (Log.DebugEnabled ? "on" : "off");
                break;
            default:
                yield return "Unknown command. Type 'help'.";
                break;
        }
    }
}
