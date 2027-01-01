using System.Collections.Concurrent;
using System.Diagnostics;
using HotW.Server.Core;
using HotW.Server.Data;
using HotW.Server.Net;
using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>
/// The heart of the server. Network threads only parse frames and queue work; everything else (sessions,
/// accounts, instances) runs on the single game thread at Protocol.TickRate ticks per second.
/// </summary>
public sealed class GameServer : INetHandler
{
    public readonly ServerConfig Config;
    public readonly DataStore Store;
    public readonly AccountService Accounts;
    public readonly CharacterService Characters;
    public readonly List<Instance> Instances = new();

    readonly ConcurrentQueue<Action> _inbox = new();
    readonly Dictionary<int, Session> _sessions = new();
    readonly Dictionary<string, Session> _online = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, (int Fails, double Since)> _ipFailures = new();
    readonly Stopwatch _clock = Stopwatch.StartNew();
    double _nextAutosave;
    double _nextHousekeeping;
    long _ticks;
    double _tickTimeAccum;
    double _tickTimeMax;
    int _tickTimeSamples;

    public GameServer(ServerConfig config, DataStore store, AccountService accounts)
    {
        Config = config;
        Store = store;
        Accounts = accounts;
        Characters = new CharacterService(accounts, config.Gameplay);
    }

    public double Now => _clock.Elapsed.TotalSeconds;
    public int SessionCount => _sessions.Count;
    public double AverageTickMs => _tickTimeSamples == 0 ? 0 : _tickTimeAccum / _tickTimeSamples;

    public void LoadInstances()
    {
        HashSet<int> ids = new();
        foreach (InstanceConfig ic in Config.Instances)
        {
            if (!ids.Add(ic.Id))
            {
                Log.Warn($"Duplicate instance id {ic.Id} in config; skipping '{ic.Name}'.");
                continue;
            }
            Instance inst = new(this, ic);
            inst.Load();
            Instances.Add(inst);
        }
        if (Instances.Count == 0) throw new InvalidOperationException("No instances configured.");
    }

    public Instance FindInstance(int id) => Instances.FirstOrDefault(i => i.Id == id);

    /// <summary>Queues work for the game thread (safe to call from any thread).</summary>
    public void Post(Action a) => _inbox.Enqueue(a);

    // ------------------------------------------------------------------ INetHandler (network threads)

    public void OnConnect(Connection c) => Post(() => _sessions[c.Id] = new Session(c, Now));

    public void OnMessage(Connection c, byte[] frame)
    {
        Message m = MessageFactory.ParseC2S(frame); // throws ProtocolException -> connection closed
        Post(() => Handle(c.Id, m));
    }

    public void OnDisconnect(Connection c) => Post(() => Disconnected(c.Id));

    // ------------------------------------------------------------------ main loop

    public void Run(CancellationToken ct)
    {
        double dt = 1.0 / Protocol.TickRate;
        double next = Now;
        while (!ct.IsCancellationRequested)
        {
            double now = Now;
            if (now < next)
            {
                double wait = next - now;
                if (wait > 0.002) Thread.Sleep(Math.Max(1, (int)(wait * 1000) - 1));
                else Thread.Yield();
                continue;
            }
            next += dt;
            if (now - next > 0.5)
            {
                // Ticks themselves are timed below, so if no slow tick was reported the process was starved of CPU.
                Log.Warn($"Server is running {(now - next) * 1000:0} ms behind; skipping ahead.");
                next = now + dt;
            }
            double start = Now;
            Tick((float)dt);
            double ms = (Now - start) * 1000;
            if (ms > 100) Log.Warn($"Slow tick: {ms:0} ms");
            _tickTimeAccum += ms;
            if (ms > _tickTimeMax) _tickTimeMax = ms;
            _tickTimeSamples++;
            if (_tickTimeSamples >= 300)
            {
                Log.Debug($"Average tick {AverageTickMs:0.00} ms, slowest {_tickTimeMax:0.00} ms");
                _tickTimeAccum = 0;
                _tickTimeSamples = 0;
                _tickTimeMax = 0;
            }
        }
    }

    void Tick(float dt)
    {
        _ticks++;
        while (_inbox.TryDequeue(out Action a))
        {
            try
            {
                a();
            }
            catch (Exception e)
            {
                Log.Error("Unhandled error: " + e);
            }
        }
        foreach (Instance inst in Instances)
        {
            try
            {
                inst.Tick(dt);
            }
            catch (Exception e)
            {
                Log.Error($"Instance {inst.Id} tick failed: {e}");
            }
        }
        foreach (Session s in _sessions.Values) s.Conn.Flush();
        double now = Now;
        if (now >= _nextHousekeeping)
        {
            _nextHousekeeping = now + 5;
            Housekeeping(now);
        }
        if (now >= _nextAutosave)
        {
            if (_nextAutosave > 0) SaveAll();
            _nextAutosave = now + Math.Max(10, Config.AutosaveSeconds);
        }
    }

    void Housekeeping(double now)
    {
        foreach (Session s in _sessions.Values.ToList())
        {
            if (s.Conn.IsClosed) continue;
            if (s.State == SessionState.Connected && now - s.ConnectedAt > 15) s.Conn.Close("No greeting");
            else if (s.Conn.IdleSeconds > 90) s.Conn.Close("Timed out");
        }
        List<string> expired = null;
        foreach (KeyValuePair<string, (int Fails, double Since)> kv in _ipFailures)
            if (now - kv.Value.Since > 600) (expired ??= new List<string>()).Add(kv.Key);
        if (expired != null) foreach (string ip in expired) _ipFailures.Remove(ip);
    }

    public void SaveAll()
    {
        foreach (Instance inst in Instances)
        {
            try
            {
                inst.Save();
            }
            catch (Exception e)
            {
                Log.Error($"Saving instance {inst.Id} failed: {e}");
            }
        }
        Accounts.SaveDirty();
    }

    /// <summary>Called on the game thread after the loop stops.</summary>
    public void Shutdown(string reason)
    {
        while (_inbox.TryDequeue(out Action a))
        {
            try { a(); } catch { }
        }
        foreach (Session s in _sessions.Values.ToList())
        {
            LeaveWorld(s);
            s.Conn.Kick(reason);
        }
        SaveAll();
    }

    // ------------------------------------------------------------------ dispatch

    void Handle(int connId, Message m)
    {
        if (!_sessions.TryGetValue(connId, out Session s) || s.Conn.IsClosed) return;
        try
        {
            Dispatch(s, m);
        }
        catch (Exception e)
        {
            Log.Error($"Error handling {m.GetType().Name} from {s.Name}: {e}");
            s.Error("The server hit an error handling that request.");
        }
    }

    void Dispatch(Session s, Message m)
    {
        if (m is PingMsg ping)
        {
            s.Send(new PongMsg { ClientTime = ping.ClientTime, ServerTime = s.Player != null && s.Selected != null ? s.Selected.Time : Now });
            return;
        }
        switch (s.State)
        {
            case SessionState.Connected:
                if (m is HelloMsg hello) OnHello(s, hello);
                else s.Conn.Close("Expected a greeting");
                break;
            case SessionState.Ready:
                if (m is RegisterMsg reg) OnRegister(s, reg);
                else if (m is LoginMsg login) OnLogin(s, login);
                break;
            case SessionState.Authenticating:
                break;
            case SessionState.LoggedIn:
                switch (m)
                {
                    case ListInstancesMsg: SendInstanceList(s); break;
                    case JoinInstanceMsg j: OnJoinInstance(s, j.InstanceId); break;
                    case CreateCharacterMsg: OnCreateCharacter(s); break;
                    case EnterWorldMsg enter:
                        if (enter.DebugWicked) RespawnWicked(s);
                        else OnEnterWorld(s);
                        break;
                    case TransferCharacterMsg t: OnTransfer(s, t); break;
                    case LogoutMsg: Logout(s); break;
                }
                break;
            case SessionState.InWorld:
                InWorld(s, m);
                break;
        }
    }

    void InWorld(Session s, Message m)
    {
        PlayerEntity p = s.Player;
        Instance inst = s.Selected;
        if (p == null || inst == null) return;
        switch (m)
        {
            case EnterWorldMsg { DebugWicked: true }: RespawnWicked(s); break;
            case CartridgeMsg cm: inst.CartridgeInput(p, cm); break;
            case InputMsg im: inst.QueueInput(p, im.Input); break;
            case InteractMsg i: inst.Interact(p, i.TargetId); break;
            case InventoryMoveMsg mv: inst.MoveItem(p, mv.From, mv.To); break;
            case PlaceBlockMsg pb: inst.PlaceBlock(p, pb.X, pb.Z, pb.Slot); break;
            case UseAbilityMsg ab: inst.UseAbility(p, ab.X, ab.Z); break;
            case DialogChoiceMsg dc: inst.DialogChoice(p, dc.NpcId, dc.Option, dc.Revision, dc.Target); break;
            case ChatSendMsg chat: Commands.Chat(this, inst, p, chat.Text); break;
            case LeaveWorldMsg: ReturnToMenu(s, null, false); break;
            case LogoutMsg: Logout(s); break;
        }
    }

    // ------------------------------------------------------------------ greeting and accounts

    void OnHello(Session s, HelloMsg h)
    {
        if (h.ProtocolVersion != Protocol.Version)
        {
            s.Send(new HelloAckMsg
            {
                Ok = false,
                ServerName = Config.ServerName,
                Motd = Config.Motd,
                Text = $"Your game (protocol {h.ProtocolVersion}) does not match this server (protocol {Protocol.Version}). Please update.",
                RegistrationOpen = Config.AllowRegistration
            });
            s.Conn.Flush();
            s.Conn.Close("Protocol mismatch");
            return;
        }
        s.Platform = h.Platform;
        s.ClientVersion = h.ClientVersion ?? "";
        s.State = SessionState.Ready;
        s.Send(new HelloAckMsg { Ok = true, ServerName = Config.ServerName, Motd = Config.Motd, Text = "", RegistrationOpen = Config.AllowRegistration });
    }

    bool Throttled(Session s)
    {
        if (_ipFailures.TryGetValue(s.Conn.Ip, out (int Fails, double Since) f) && f.Fails >= Config.LoginFailuresPerIp && Now - f.Since < 600)
        {
            s.Send(new AuthResultMsg { Ok = false, Text = "Too many failed attempts. Try again in a few minutes.", Username = "" });
            return true;
        }
        return false;
    }

    void Failed(Session s, string text)
    {
        s.State = SessionState.Ready;
        s.FailedLogins++;
        (int fails, double since) = _ipFailures.TryGetValue(s.Conn.Ip, out (int Fails, double Since) f) ? f : (0, Now);
        _ipFailures[s.Conn.Ip] = (fails + 1, since);
        s.Send(new AuthResultMsg { Ok = false, Text = text, Username = "" });
        if (s.FailedLogins >= 5)
        {
            s.Conn.Flush();
            s.Conn.Close("Too many failed logins");
        }
    }

    void OnRegister(Session s, RegisterMsg m)
    {
        if (Throttled(s)) return;
        string user = (m.Username ?? "").Trim();
        string err = !Config.AllowRegistration ? "Registration is closed on this server."
            : AccountService.ValidateUsername(user) ?? AccountService.ValidatePassword(m.Password);
        if (err == null && Accounts.Find(user) != null) err = "That username is already taken.";
        if (err != null)
        {
            s.Send(new AuthResultMsg { Ok = false, Text = err, Username = "" });
            return;
        }
        s.State = SessionState.Authenticating;
        string password = m.Password;
        int iterations = Math.Max(10_000, Config.PasswordHashIterations);
        Task.Run(() =>
        {
            (string hash, string salt) = PasswordHasher.Hash(password, iterations);
            Post(() =>
            {
                if (s.Conn.IsClosed) return;
                if (Accounts.Find(user) != null)
                {
                    s.State = SessionState.Ready;
                    s.Send(new AuthResultMsg { Ok = false, Text = "That username is already taken.", Username = "" });
                    return;
                }
                AccountRecord a = Accounts.Create(user, hash, salt, iterations);
                CompleteLogin(s, a, "Welcome! Your account has been created.");
            });
        });
    }

    void OnLogin(Session s, LoginMsg m)
    {
        if (Throttled(s)) return;
        string user = (m.Username ?? "").Trim();
        AccountRecord a = Accounts.Find(user);
        if (a == null)
        {
            Failed(s, "Unknown username or wrong password.");
            return;
        }
        if (a.Banned)
        {
            s.Send(new AuthResultMsg { Ok = false, Text = "This account has been banned.", Username = "" });
            return;
        }
        s.State = SessionState.Authenticating;
        string password = m.Password ?? "";
        Task.Run(() =>
        {
            bool ok = PasswordHasher.Verify(password, a.PasswordHash, a.Salt, a.Iterations);
            Post(() =>
            {
                if (s.Conn.IsClosed) return;
                if (!ok)
                {
                    Failed(s, "Unknown username or wrong password.");
                    return;
                }
                CompleteLogin(s, a, null);
            });
        });
    }

    void CompleteLogin(Session s, AccountRecord a, string text)
    {
        if (_online.TryGetValue(a.Username, out Session old) && old != s)
        {
            LeaveWorld(old);
            old.Account = null;
            old.State = SessionState.Ready;
            old.Conn.Kick("You logged in from somewhere else.");
            _online.Remove(a.Username);
        }
        s.Account = a;
        s.State = SessionState.LoggedIn;
        s.FailedLogins = 0;
        _online[a.Username] = s;
        a.LastLoginUtc = DateTime.UtcNow;
        Accounts.MarkDirty(a);
        s.Send(new AuthResultMsg { Ok = true, Text = text ?? $"Welcome back, {a.Username}.", Username = a.Username, IsAdmin = a.IsAdmin });
        SendInstanceList(s);
        Log.Info($"{a.Username} logged in from {s.Conn.Ip}{(s.Conn.IsWebSocket ? " (web)" : "")}");
    }

    void Logout(Session s)
    {
        LeaveWorld(s);
        if (s.Account != null)
        {
            Accounts.Save(s.Account);
            if (_online.TryGetValue(s.Account.Username, out Session cur) && cur == s) _online.Remove(s.Account.Username);
        }
        s.Account = null;
        s.Selected = null;
        s.State = SessionState.Ready;
    }

    void Disconnected(int connId)
    {
        if (!_sessions.TryGetValue(connId, out Session s)) return;
        _sessions.Remove(connId);
        LeaveWorld(s);
        if (s.Account != null)
        {
            Accounts.Save(s.Account);
            if (_online.TryGetValue(s.Account.Username, out Session cur) && cur == s) _online.Remove(s.Account.Username);
            Log.Info($"{s.Account.Username} disconnected ({s.Conn.CloseReason ?? "closed"})");
        }
    }

    // ------------------------------------------------------------------ menus

    public void SendInstanceList(Session s)
    {
        InstanceListMsg m = new();
        foreach (Instance inst in Instances) m.Instances.Add(Characters.BuildSummary(s.Account, inst));
        s.Send(m);
    }

    void OnJoinInstance(Session s, int id)
    {
        Instance inst = FindInstance(id);
        if (inst == null)
        {
            s.Error("That realm does not exist.");
            return;
        }
        s.Selected = inst;
        s.Send(Characters.BuildRoster(s.Account, inst, null));
    }

    void OnCreateCharacter(Session s)
    {
        if (s.Selected == null)
        {
            s.Error("Choose a realm first.");
            return;
        }
        string err = Characters.CreateCharacter(s.Account, s.Selected);
        if (err != null)
        {
            s.Error(err);
            return;
        }
        Accounts.Save(s.Account);
        s.Send(Characters.BuildRoster(s.Account, s.Selected, null));
    }

    void OnTransfer(Session s, TransferCharacterMsg t)
    {
        Instance from = FindInstance(t.FromInstanceId), to = FindInstance(t.ToInstanceId);
        if (from == null || to == null)
        {
            s.Error("That realm does not exist.");
            return;
        }
        string err = Characters.Transfer(s.Account, from, to);
        if (err != null)
        {
            s.Error(err);
            return;
        }
        Accounts.Save(s.Account);
        s.Selected = to;
        s.Send(Characters.BuildRoster(s.Account, to, $"Your character has travelled to {to.Name}."));
    }

    void OnEnterWorld(Session s)
    {
        Instance inst = s.Selected;
        if (inst == null)
        {
            s.Error("Choose a realm first.");
            return;
        }
        if (inst.ResetPending)
        {
            s.Error($"{inst.Name} is about to be reborn. Please wait a moment.");
            return;
        }
        CharacterRecord c = Characters.PrepareActive(s.Account, inst, out string notice);
        if (c == null)
        {
            s.Error("Create a character first.");
            s.Send(Characters.BuildRoster(s.Account, inst, null));
            return;
        }
        RosterRecord roster = Characters.GetRoster(s.Account, inst);
        s.Player = inst.AddPlayer(s, c, roster);
        s.State = SessionState.InWorld;
        if (notice != null) s.Notice(notice, NoticeKind.Warning);
        DeliverRewards(s);
        Log.Info($"{s.Account.Username} entered {inst.Name} as {c.Name} ({Factions.NameOf(c.Faction)}, level {c.Level})");
    }

    // Admin shortcut for this realm only. No death loot, account wipe or duplicate starter kit.
    void RespawnWicked(Session s)
    {
        Instance inst = s.Selected;
        if (!s.IsAdmin || inst == null || s.Account == null) return;
        if (inst.ResetPending || inst.IsEliminated(FactionId.Wicked))
        {
            s.Error("The Wicked are unavailable in this realm.");
            return;
        }
        LeaveWorld(s);
        var roster = Characters.GetRoster(s.Account, inst);
        roster.ActiveFaction = FactionId.Wicked;
        if (!roster.Characters.TryGetValue(FactionId.Wicked, out var c))
        {
            string error = Characters.CreateCharacter(s.Account, inst);
            if (error != null) { s.Error(error); return; }
        }
        else
        {
            // A dead character still uses the usual revival rules on entry.
            c.HasPosition = false;
            c.Hp = 0;
        }
        OnEnterWorld(s);
        Accounts.MarkDirty(s.Account);
    }

    internal void ResetOwnProgress(Session s)
    {
        if (!s.IsAdmin || s.State!=SessionState.InWorld || s.Player==null || s.Selected==null) return;
        LeaveWorld(s);
        AccountRecord account=s.Account;
        account.Rosters.Clear();
        account.Bank = new();
        account.PendingRewards.Clear();
        account.Victories=0;
        ReturnToMenu(s,"Progress reset. Create a fresh character.",true);
    }

    void LeaveWorld(Session s)
    {
        if (s.State != SessionState.InWorld || s.Player == null) return;
        PlayerEntity p = s.Player;
        s.Selected?.RemovePlayer(p);
        s.Player = null;
        s.State = s.Account != null ? SessionState.LoggedIn : SessionState.Ready;
        if (s.Account != null) Accounts.MarkDirty(s.Account);
    }

    /// <summary>Takes a player out of the world back to the roster (or instance list) with a message.</summary>
    public void ReturnToMenu(Session s, string text, bool showRoster)
    {
        Instance inst = s.Selected;
        LeaveWorld(s);
        if (s.Account == null) return;
        if (inst != null)
        {
            Characters.SkipEliminated(s.Account, inst);
            Accounts.Save(s.Account);
        }
        if (showRoster && inst != null) s.Send(Characters.BuildRoster(s.Account, inst, text));
        else
        {
            SendInstanceList(s);
            if (text != null) s.Notice(text, NoticeKind.Broadcast);
        }
    }

    public void OnPlayerDied(Session s, Instance inst, PlayerEntity p, string killerName)
    {
        int next = Characters.OnDeath(s.Account, inst, p.Character);
        Accounts.Save(s.Account);
        s.Player = null;
        s.State = SessionState.LoggedIn;
        string text = $"{p.Name} has fallen to {killerName} and is locked away. " +
                      $"Your rotation moves on to {Factions.NameOf(next)}.";
        s.Send(new DiedMsg { KillerName = killerName, Text = text, NextFaction = (byte)next });
    }

    void DeliverRewards(Session s)
    {
        AccountRecord a = s.Account;
        if (a.PendingRewards.Count == 0 || s.Player == null) return;
        List<ItemRecord> left = new();
        foreach (ItemRecord r in a.PendingRewards)
        {
            ItemStack st = r.ToStack();
            if (st.IsEmpty) continue;
            ItemStack rest = s.Selected != null ? s.Selected.Insert(s.Player, st) : st;
            bool placed = rest.IsEmpty;
            if (!placed) left.Add(ItemRecord.From(rest));
            else s.Notice($"Conquest reward received: {st.Def.Name}.", NoticeKind.Achievement);
        }
        a.PendingRewards = left;
        if (left.Count > 0) s.Notice($"{left.Count} conquest reward(s) are waiting for free inventory space.");
        Accounts.MarkDirty(a);
    }

    public void GrantConquestRewards(Instance inst, int winner)
    {
        Random rng = new();
        int n = 0;
        foreach (AccountRecord a in Accounts.All)
        {
            if (!a.Rosters.TryGetValue(inst.Id, out RosterRecord r) || r.Generation != inst.Generation) continue;
            if (!r.Characters.ContainsKey(winner)) continue;
            a.PendingRewards.Add(new ItemRecord { Id = Items.VictorsBanner, Count = 1 });
            ItemStack weapon = Loot.RandomWeapon(rng, 3);
            if (!weapon.IsEmpty) a.PendingRewards.Add(ItemRecord.From(weapon));
            a.Victories++;
            Accounts.MarkDirty(a);
            n++;
            if (_online.TryGetValue(a.Username, out Session s))
                s.Notice($"{Factions.NameOf(winner)} conquered {inst.Name}! Your rewards will be delivered to your next character.", NoticeKind.Achievement);
        }
        Log.Info($"Conquest of {inst.Name} by {Factions.NameOf(winner)}: rewarded {n} accounts");
    }

    // ------------------------------------------------------------------ broadcast and admin helpers

    public void BroadcastAll(Message m)
    {
        foreach (Session s in _sessions.Values)
            if (s.State == SessionState.LoggedIn || s.State == SessionState.InWorld) s.Send(m);
    }

    public Session FindOnline(string username) => _online.TryGetValue(username ?? "", out Session s) ? s : null;

    public PlayerEntity FindPlayer(string name)
    {
        foreach (Instance inst in Instances)
            foreach (PlayerEntity p in inst.Players)
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.Session.Account?.Username, name, StringComparison.OrdinalIgnoreCase)) return p;
        return null;
    }

    public IEnumerable<Session> Sessions => _sessions.Values;

    /// <summary>Runs a command typed into the server console.</summary>
    public void ExecuteConsole(string line)
    {
        foreach (string output in Commands.Console(this, line)) Log.Info(output);
    }
}
