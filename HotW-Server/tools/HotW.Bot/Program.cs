using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Net.WebSockets;
using HotW.Shared;

namespace HotW.Bot;

/// <summary>
/// Headless test client. Logs in (registering if needed), enters a realm, wanders and fights, and checks
/// that client-side prediction agrees with the server. Run several at once for load testing.
///
///   HotW.Bot [--host 127.0.0.1] [--port 7777] [--ws] [--user bot] [--pass botpass123] [--instance 1]
///            [--seconds 30] [--count 1] [--chat "/help"] [--equip SLOT] [--hunt] [--quiet]
///            [--lives 1] [--idle] [--siege House[/FACTION]]
///
/// --chat lines are sent one a second, starting 2 s after entering the world. Two lines are not sent:
///   "wait N" holds the next line back N seconds; "siege" starts --siege at that point instead of at once.
/// --lives N rejoins after each death, N lives in all (the chat lines replay each life).
/// --idle stands still and never attacks, like an AFK player.
/// --siege NAME[/FACTION] (admin accounts only) teleports beside the nearest building of that name owned by
///   another faction (or by FACTION) and keeps swinging at the wall next to its door, logging its health.
/// Every hit the bot itself takes is logged.
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        BotOptions o = new();
        for (int i = 0; i < args.Length; i++)
        {
            string next = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--host": o.Host = next; i++; break;
                case "--port": o.Port = int.Parse(next); i++; break;
                case "--ws": o.WebSocket = true; break;
                case "--user": o.User = next; i++; break;
                case "--pass": o.Pass = next; i++; break;
                case "--instance": o.Instance = int.Parse(next); i++; break;
                case "--seconds": o.Seconds = double.Parse(next, System.Globalization.CultureInfo.InvariantCulture); i++; break;
                case "--count": o.Count = int.Parse(next); i++; break;
                case "--chat": o.Chat.Add(next); i++; break;
                case "--equip": o.EquipSlot = int.Parse(next); i++; break;
                case "--hunt": o.Hunt = true; break;
                case "--quiet": o.Quiet = true; break;
                case "--lives": o.Lives = int.Parse(next); i++; break;
                case "--idle": o.Idle = true; break;
                case "--siege": o.Siege = next; i++; break;
            }
        }
        if (o.WebSocket && o.Port == Protocol.DefaultTcpPort) o.Port = Protocol.DefaultWebSocketPort;

        List<Task<BotResult>> tasks = new();
        for (int i = 0; i < o.Count; i++)
        {
            string user = o.Count == 1 ? o.User : $"{o.User}{i + 1}";
            Bot bot = new(o, user, i);
            tasks.Add(Task.Run(bot.RunAsync));
        }
        BotResult[] results = await Task.WhenAll(tasks);
        int failed = results.Count(r => !r.Ok);
        Console.WriteLine($"=== {results.Length - failed}/{results.Length} bots OK. Max prediction error {results.Max(r => r.MaxPredictionError):0.0000} tiles, " +
                          $"avg mismatch rate {results.Average(r => r.MismatchRate) * 100:0.0}%");
        foreach (BotResult r in results.Where(r => !r.Ok)) Console.WriteLine($"FAIL {r.User}: {r.Error}");
        return failed == 0 ? 0 : 1;
    }
}

public sealed class BotOptions
{
    public string Host = "127.0.0.1";
    public int Port = Protocol.DefaultTcpPort;
    public bool WebSocket;
    public string User = "bot";
    public string Pass = "botpass123";
    public int Instance = 1;
    public double Seconds = 30;
    public int Count = 1;
    public int EquipSlot = 0;
    /// <summary>Chase and attack the nearest pest or Hollow creature instead of wandering aimlessly.</summary>
    public bool Hunt;
    public bool Quiet;
    /// <summary>How many characters to play: after dying the bot goes round the rotation again (chat lines replay each life).</summary>
    public int Lives = 1;
    /// <summary>Stand still (an AFK player) instead of wandering.</summary>
    public bool Idle;
    /// <summary>
    /// Admin accounts only: teleport to the nearest building of this name that belongs to another faction and
    /// keep swinging at its door, logging its health.
    /// </summary>
    public string Siege;
    public List<string> Chat = new();
}

public sealed class BotResult
{
    public string User;
    public bool Ok;
    public string Error;
    public double MaxPredictionError;
    public double MismatchRate;
}

public sealed class Bot
{
    readonly BotOptions _o;
    readonly string _user;
    readonly Random _rng;
    readonly ConcurrentQueue<Message> _inbox = new();
    readonly PacketWriter _out = new(4096);
    Stream _stream;
    ClientWebSocket _ws;
    volatile bool _closed;
    string _closeReason;

    TileMap _map;
    int _myId;
    int _faction;
    bool _inWorld;
    PlayerSimState _state;
    readonly List<PlayerInput> _pending = new();
    readonly SimContext _ctx = new();
    uint _seq;
    InventoryMsg _inv;
    StatsMsg _stats;
    readonly Dictionary<int, EntitySpawnMsg> _entities = new();
    int _hp, _maxHp;
    byte _teleportSeq;
    double _maxError;
    int _checks, _mismatches;
    int _chunks, _damageSeen, _projectiles, _hitsTaken;
    float _wanderAngle;
    double _nextTurn;
    readonly List<string> _notices = new();
    bool _equipped;
    List<BuildingInfo> _buildings = new();
    BuildingInfo _siegeTarget;
    float _siegeAimX, _siegeAimZ;
    bool _siegeArmed;
    double _nextSiegeLog;
    bool _died;
    int _deaths;

    public Bot(BotOptions o, string user, int index)
    {
        _o = o;
        _user = user;
        int hash = 17;
        foreach (char ch in user) hash = hash * 31 + ch;
        _rng = new Random(hash ^ (index * 7919) ^ Environment.TickCount);
    }

    void Log(string s)
    {
        if (!_o.Quiet) Console.WriteLine($"[{_user}] {s}");
    }

    public async Task<BotResult> RunAsync()
    {
        BotResult result = new() { User = _user };
        try
        {
            await ConnectAsync();
            _ = Task.Run(ReceiveLoop);
            Send(new HelloMsg { ProtocolVersion = Protocol.Version, ClientVersion = Protocol.GameVersion, Platform = ClientPlatform.Bot });
            await FlushAsync();

            Stopwatch clock = Stopwatch.StartNew();
            double nextTick = 0, nextReport = 5, nextPing = 1;
            double worldStart = -1;
            bool triedLogin = false;
            bool creating = false;
            int createAttempts = 0;
            int chatIndex = 0;
            double nextChatAt = 0;
            while (!_closed)
            {
                double now = clock.Elapsed.TotalSeconds;
                while (_inbox.TryDequeue(out Message m))
                {
                    switch (m)
                    {
                        case HelloAckMsg h:
                            if (!h.Ok) throw new Exception("Hello refused: " + h.Text);
                            Log($"Connected to '{h.ServerName}'");
                            // Register first: a login attempt for an unknown name counts towards the server's
                            // per-address brute-force limit, registering an existing name does not.
                            Send(new RegisterMsg { Username = _user, Password = _o.Pass });
                            break;
                        case AuthResultMsg a:
                            if (a.Ok)
                            {
                                Log("Logged in: " + a.Text);
                            }
                            else if (!triedLogin && a.Text.Contains("taken"))
                            {
                                triedLogin = true;
                                Send(new LoginMsg { Username = _user, Password = _o.Pass });
                            }
                            else throw new Exception("Auth failed: " + a.Text);
                            break;
                        case InstanceListMsg il:
                            Log($"{il.Instances.Count} realms: " + string.Join("; ", il.Instances.Select(i => $"{i.Id} {i.Name} [{i.Status}]")));
                            if (_died) break;
                            Send(new JoinInstanceMsg { InstanceId = _o.Instance });
                            break;
                        case RosterMsg r:
                            Log($"Roster for {r.InstanceName}: active {Factions.NameOf(r.ActiveFaction)}, needs create {r.NeedsCreate}. {r.Text}");
                            creating = r.NeedsCreate;
                            if (r.NeedsCreate) Send(new CreateCharacterMsg());
                            else Send(new EnterWorldMsg());
                            break;
                        case ErrorMsg e:
                            Log("Error: " + e.Text);
                            if (creating && ++createAttempts < 5) Send(new CreateCharacterMsg());
                            break;
                        case WorldInitMsg w:
                            _map = new TileMap(w.Width, w.Height);
                            _myId = w.MyEntityId;
                            _faction = w.MyFaction;
                            _inWorld = true;
                            worldStart = now;
                            nextChatAt = now + 2;
                            _buildings = w.Buildings;
                            _siegeTarget = null;
                            _siegeArmed = !_o.Chat.Contains("siege");
                            Log($"Entered {w.InstanceName} ({w.Width}x{w.Height}) as entity {w.MyEntityId}, faction {Factions.NameOf(w.MyFaction)}, {w.Buildings.Count} buildings");
                            foreach (ZoneInfo zone in w.Zones)
                                if (zone.Kind == ZoneKind.FactionBase && zone.Faction == w.MyFaction)
                                    Log($"Home base: x {zone.X}-{zone.X + zone.W}, z {zone.Z}-{zone.Z + zone.H}");
                            break;
                        case ChunkMsg c:
                            _map?.DecodeChunk(c.Cx, c.Cz, c.Data);
                            _chunks++;
                            break;
                        case TileChangesMsg tc:
                            if (_map != null) foreach (TileChange ch in tc.Changes) _map.Set(ch.X, ch.Z, ch.Ground, ch.Block, ch.Data);
                            break;
                        case EntitySpawnMsg es:
                            _entities[es.Id] = es;
                            break;
                        case EntityUpdatesMsg eu:
                            foreach (EntityUpdate u in eu.Updates)
                            {
                                if (_entities.TryGetValue(u.Id, out EntitySpawnMsg known))
                                {
                                    known.X = u.X;
                                    known.Z = u.Z;
                                }
                            }
                            break;
                        case EntityDespawnMsg ed:
                            _entities.Remove(ed.Id);
                            break;
                        case PlayerStateMsg ps:
                            Reconcile(ps);
                            break;
                        case InventoryMsg inv:
                            _inv = inv;
                            break;
                        case StatsMsg st:
                            _stats = st;
                            break;
                        case DamageMsg d:
                            _damageSeen++;
                            if (d.TargetId == _myId) _hitsTaken++;
                            if (_damageSeen <= 6 || d.TargetId == _myId)
                            {
                                string target = Describe(d.TargetId);
                                string source = Describe(d.SourceId);
                                Log($"Damage: {source} hit {target} for {d.Amount} (hp now {d.TargetHp}, flags {d.Flags})");
                            }
                            break;
                        case BuildingStateMsg bs:
                            if (_siegeTarget != null && bs.Id == _siegeTarget.Id && (bs.Destroyed || now >= _nextSiegeLog))
                            {
                                _nextSiegeLog = now + 5;
                                Log($"Siege: {_siegeTarget.Name} at {bs.Hp}/{bs.MaxHp}{(bs.Destroyed ? ", destroyed" : "")}");
                            }
                            break;
                        case ProjectileSpawnMsg:
                            _projectiles++;
                            break;
                        case NoticeMsg n:
                            _notices.Add(n.Text);
                            Log("Notice: " + n.Text);
                            break;
                        case ChatMsg ch:
                            Log($"Chat [{ch.Channel}] {ch.Sender}: {ch.Text}");
                            break;
                        case DiedMsg died:
                            Log("DIED: " + died.Text);
                            _inWorld = false;
                            _died = true;
                            if (++_deaths < _o.Lives)
                            {
                                // Round the rotation again: the next faction's character (or a revived one).
                                _died = false;
                                _entities.Clear();
                                _pending.Clear();
                                chatIndex = 0;
                                worldStart = -1;
                                clock.Restart();
                                nextTick = nextReport = 0;
                                Send(new JoinInstanceMsg { InstanceId = _o.Instance });
                            }
                            break;
                        case KickedMsg k:
                            throw new Exception("Kicked: " + k.Reason);
                    }
                }

                if (_inWorld && now >= nextTick)
                {
                    nextTick = Math.Max(nextTick + Protocol.TickDt, now - 0.1);
                    TickWorld(now);
                    if (chatIndex < _o.Chat.Count && now >= nextChatAt)
                    {
                        string line = _o.Chat[chatIndex++];
                        if (line.StartsWith("wait ", StringComparison.Ordinal) &&
                            double.TryParse(line.Substring(5), System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out double wait))
                        {
                            Log($"(waiting {wait:0} s)");
                            nextChatAt = now + wait;
                        }
                        else if (line == "siege")
                        {
                            _siegeArmed = true;
                            nextChatAt = now + 1;
                        }
                        else
                        {
                            Send(new ChatSendMsg { Text = line });
                            nextChatAt = now + 1;
                        }
                    }
                }
                if (now >= nextPing)
                {
                    nextPing = now + 2;
                    Send(new PingMsg { ClientTime = (uint)(now * 1000) });
                }
                if (_inWorld && now >= nextReport)
                {
                    nextReport = now + 5;
                    Log($"pos {_state.X:0.0},{_state.Z:0.0} hp {_hp}/{_maxHp} lvl {_stats?.Level} xp {_stats?.Xp} entities {_entities.Count} chunks {_chunks} " +
                        $"dmg events {_damageSeen} hits taken {_hitsTaken} projectiles {_projectiles} pred err max {_maxError:0.0000} mismatches {_mismatches}/{_checks}");
                }
                await FlushAsync();
                if (worldStart >= 0 && now - worldStart > _o.Seconds) break;
                if (worldStart < 0 && now > 20) throw new Exception("Never entered the world");
                if (_died && now - worldStart > 3) break;
                await Task.Delay(4);
            }
            if (_closed && worldStart < 0) throw new Exception("Disconnected: " + _closeReason);
            if (_inWorld) Send(new LeaveWorldMsg());
            await FlushAsync();
            result.Ok = _checks > 0 || _died;
            if (!result.Ok) result.Error = "No player state received";
        }
        catch (Exception e)
        {
            result.Ok = false;
            result.Error = e.Message;
        }
        finally
        {
            _closed = true;
            try { _ws?.Abort(); } catch { }
            try { _stream?.Dispose(); } catch { }
        }
        result.MaxPredictionError = _maxError;
        result.MismatchRate = _checks == 0 ? 0 : _mismatches / (double)_checks;
        return result;
    }

    string Describe(int id)
    {
        if (id == _myId) return "me";
        if (!_entities.TryGetValue(id, out EntitySpawnMsg e)) return "#" + id;
        EntityTypeDef def = EntityTypes.Get(e.EntityType);
        string type = def != null ? def.Name : "type " + e.EntityType;
        return string.IsNullOrEmpty(e.Name) ? $"{type} #{id}" : $"{e.Name} ({type} #{id}, {Factions.NameOf(e.Faction)})";
    }

    string MakeName()
    {
        const string letters = "abcdefghijklmnopqrstuvwxyz";
        char[] c = new char[8];
        c[0] = char.ToUpperInvariant(letters[_rng.Next(26)]);
        for (int i = 1; i < c.Length; i++) c[i] = letters[_rng.Next(26)];
        return new string(c);
    }

    void TickWorld(double now)
    {
        if (_map == null) return;
        // Characters start with their weapon equipped; --equip <slot> moves another slot's item into the weapon slot.
        if (!_equipped && _inv != null && _o.EquipSlot > 0)
        {
            _equipped = true;
            Send(new InventoryMoveMsg { From = (byte)_o.EquipSlot, To = Protocol.SlotWeapon });
        }
        if (now >= _nextTurn)
        {
            _nextTurn = now + 1.5 + _rng.NextDouble() * 2;
            _wanderAngle = (float)(_rng.NextDouble() * Math.PI * 2);
        }
        float moveX = MathF.Cos(_wanderAngle), moveZ = MathF.Sin(_wanderAngle), aim = _wanderAngle;
        bool attack = _rng.NextDouble() < 0.3;
        if (_o.Hunt)
        {
            EntitySpawnMsg prey = null;
            float best = 30f * 30f;
            foreach (EntitySpawnMsg e in _entities.Values)
            {
                if (e.Id == _myId || (e.Faction != FactionId.Pests && e.Faction != FactionId.Hollow)) continue;
                EntityTypeDef def = EntityTypes.Get(e.EntityType);
                if (def == null || def.Kind == EntityKind.LootBag) continue;
                float d2 = (e.X - _state.X) * (e.X - _state.X) + (e.Z - _state.Z) * (e.Z - _state.Z);
                if (d2 < best)
                {
                    best = d2;
                    prey = e;
                }
            }
            if (prey != null)
            {
                float dx = prey.X - _state.X, dz = prey.Z - _state.Z;
                float dist = MathF.Sqrt(dx * dx + dz * dz);
                aim = MathF.Atan2(dz, dx);
                bool close = dist < 1.3f;
                moveX = close ? 0f : dx / dist;
                moveZ = close ? 0f : dz / dist;
                attack = dist < 2.4f;
            }
        }
        if (_o.Idle)
        {
            // Stand still like an AFK player.
            moveX = moveZ = 0f;
            attack = false;
        }
        if (_o.Siege != null && _siegeArmed && _checks > 0)
        {
            if (_siegeTarget == null)
            {
                // "House/1" picks faction 1's houses; plain "House" any other faction's.
                string name = _o.Siege;
                int owner = -1;
                int slash = name.IndexOf('/');
                if (slash > 0)
                {
                    owner = int.Parse(name[(slash + 1)..]);
                    name = name[..slash];
                }
                _siegeTarget = _buildings
                    .Where(b => (owner < 0 ? b.Faction != _faction : b.Faction == owner) && Factions.IsPlayable(b.Faction) &&
                                !b.Destroyed && b.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(b => (b.OutX - _state.X) * (b.OutX - _state.X) + (b.OutZ - _state.Z) * (b.OutZ - _state.Z))
                    .FirstOrDefault();
                if (_siegeTarget != null)
                {
                    // Stand two tiles to the side of the doorstep and hit the wall there, clear of the door
                    // (stepping onto it would carry the bot inside).
                    BuildingInfo b = _siegeTarget;
                    int sideX = -(b.OutZ - b.DoorZ), sideZ = b.OutX - b.DoorX;
                    _siegeAimX = b.DoorX + 2 * sideX + 0.5f;
                    _siegeAimZ = b.DoorZ + 2 * sideZ + 0.5f;
                    Log($"Sieging {Factions.NameOf(b.Faction)} {b.Name}, wall at {_siegeAimX - 0.5f},{_siegeAimZ - 0.5f}");
                    Send(new ChatSendMsg { Text = FormattableString.Invariant($"/tp {b.OutX + 2 * sideX + 0.5f} {b.OutZ + 2 * sideZ + 0.5f}") });
                }
            }
            if (_siegeTarget != null)
            {
                moveX = moveZ = 0f;
                aim = MathF.Atan2(_siegeAimZ - _state.Z, _siegeAimX - _state.X);
                attack = true;
            }
        }
        PlayerInput input = PlayerInput.Make(++_seq, moveX, moveZ, aim, attack, false);
        UpdateContext();
        PlayerSim.Step(ref _state, input, _ctx, Protocol.TickDt, null);
        _pending.Add(input);
        if (_pending.Count > 300) _pending.RemoveRange(0, _pending.Count - 300);
        Send(new InputMsg { Input = input });
    }

    void UpdateContext()
    {
        _ctx.Map = _map;
        _ctx.Faction = _faction;
        ItemDef w = _inv != null && !_inv.Weapon.IsEmpty ? Items.Get(_inv.Weapon.Id) : null;
        _ctx.Weapon = w;
        if (w != null && _stats != null && !CharacterMath.CanWield(w, _stats.StatFor(w.Weapon), _stats.Forestry)) w = null;
        _ctx.Weapon = w;
        _ctx.HasAmmo = w == null || w.Weapon != WeaponType.Firearm || w.Ammo == AmmoType.None || _inv.Weapon.Ammo > 0;
        _ctx.MoveSpeed = (_stats != null ? _stats.MoveSpeed : Balance.PlayerSpeed);
        _ctx.UsesResources = true;
        _ctx.ManaMax = Balance.ResourceMax(_stats != null ? _stats.Invocation : 0);
        _ctx.FinesseMax = Balance.ResourceMax(_stats != null ? _stats.Finesse : 0);
        _ctx.Precision = _stats != null ? _stats.Precision : 0;
        _ctx.Haste = _stats != null ? _stats.Haste : 0;
        _ctx.Seed = _myId;
    }

    /// <summary>Standard client-side prediction: replay unacknowledged inputs on top of the server state.</summary>
    void Reconcile(PlayerStateMsg ps)
    {
        _hp = ps.Hp;
        _maxHp = ps.MaxHp;
        int acked = _pending.FindIndex(p => p.Seq == ps.LastInputSeq);
        if (ps.TeleportSeq == _teleportSeq && acked >= 0 && _map != null)
        {
            // Compare what we predicted for the acknowledged input with what the server computed.
            PlayerSimState replay = ps.State;
            _pending.RemoveRange(0, acked + 1);
            PlayerSimState predicted = _state;
            UpdateContext();
            if (ps.SlowTimer > 0f) _ctx.MoveSpeed *= Balance.OrbSlowMultiplier;
            foreach (PlayerInput i in _pending) PlayerSim.Step(ref replay, i, _ctx, Protocol.TickDt, null);
            double err = Math.Sqrt((replay.X - predicted.X) * (replay.X - predicted.X) + (replay.Z - predicted.Z) * (replay.Z - predicted.Z));
            _checks++;
            if (err > 0.01) _mismatches++;
            if (err > _maxError) _maxError = err;
            _state = replay;
        }
        else
        {
            if (acked >= 0) _pending.RemoveRange(0, acked + 1);
            _teleportSeq = ps.TeleportSeq;
            _state = ps.State;
            UpdateContext();
            if (_map != null) foreach (PlayerInput i in _pending) PlayerSim.Step(ref _state, i, _ctx, Protocol.TickDt, null);
        }
    }

    // ------------------------------------------------------------------ transport

    async Task ConnectAsync()
    {
        if (_o.WebSocket)
        {
            _ws = new ClientWebSocket();
            await _ws.ConnectAsync(new Uri($"ws://{_o.Host}:{_o.Port}/"), CancellationToken.None);
        }
        else
        {
            TcpClient c = new() { NoDelay = true };
            await c.ConnectAsync(_o.Host, _o.Port);
            _stream = c.GetStream();
        }
    }

    void Send(Message m) => m.WriteFramed(_out);

    async Task FlushAsync()
    {
        if (_out.Length == 0 || _closed) return;
        byte[] data = _out.ToArray();
        _out.Reset();
        try
        {
            if (_ws != null) await _ws.SendAsync(data, WebSocketMessageType.Binary, true, CancellationToken.None);
            else await _stream.WriteAsync(data);
        }
        catch (Exception e)
        {
            _closed = true;
            _closeReason = e.Message;
        }
    }

    async Task ReceiveLoop()
    {
        FrameDecoder dec = new(Protocol.MaxFrameSize);
        byte[] buf = new byte[65536];
        try
        {
            while (!_closed)
            {
                int n;
                if (_ws != null)
                {
                    WebSocketReceiveResult r = await _ws.ReceiveAsync(buf, CancellationToken.None);
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    n = r.Count;
                }
                else
                {
                    n = await _stream.ReadAsync(buf);
                    if (n <= 0) break;
                }
                dec.Append(buf, 0, n);
                while (dec.TryRead(out byte[] frame)) _inbox.Enqueue(MessageFactory.ParseS2C(frame));
            }
            _closeReason = "Server closed the connection";
        }
        catch (Exception e)
        {
            _closeReason = e.Message;
        }
        _closed = true;
    }
}
