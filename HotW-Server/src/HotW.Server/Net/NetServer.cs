using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using HotW.Server.Core;

namespace HotW.Server.Net;

/// <summary>
/// Accepts clients on two ports: raw TCP (desktop, mobile, consoles) and WebSocket (browsers / WebGL).
/// Both speak exactly the same length-prefixed binary protocol.
/// </summary>
public sealed class NetServer
{
    readonly ServerConfig _cfg;
    readonly INetHandler _handler;
    readonly List<TcpListener> _listeners = new();
    readonly ConcurrentDictionary<string, int> _perIp = new();
    int _nextId;
    int _active;

    public int ActiveConnections => Volatile.Read(ref _active);

    public NetServer(ServerConfig cfg, INetHandler handler)
    {
        _cfg = cfg;
        _handler = handler;
    }

    public void Start(CancellationToken ct)
    {
        IPAddress addr = IPAddress.Parse(_cfg.BindAddress);
        TcpListener tcp = new(addr, _cfg.TcpPort);
        tcp.Start(256);
        _listeners.Add(tcp);
        Log.Info($"Listening for game clients (TCP) on {addr}:{_cfg.TcpPort}");
        _ = AcceptLoop(tcp, false, ct);

        if (_cfg.EnableWebSocket)
        {
            TcpListener ws = new(addr, _cfg.WebSocketPort);
            ws.Start(256);
            _listeners.Add(ws);
            Log.Info($"Listening for browser clients (WebSocket) on {addr}:{_cfg.WebSocketPort}");
            _ = AcceptLoop(ws, true, ct);
        }
    }

    public void Stop()
    {
        foreach (TcpListener l in _listeners)
        {
            try { l.Stop(); } catch { }
        }
    }

    async Task AcceptLoop(TcpListener listener, bool websocket, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception e)
            {
                Log.Warn("Accept failed: " + e.Message);
                await Task.Delay(100, CancellationToken.None);
                continue;
            }
            _ = Task.Run(() => HandleClient(client, websocket, ct), CancellationToken.None);
        }
    }

    async Task HandleClient(TcpClient client, bool websocket, CancellationToken ct)
    {
        string ip = (client.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "unknown";
        if (ip.StartsWith("::ffff:")) ip = ip[7..];
        int active = Interlocked.Increment(ref _active);
        bool counted = false;
        Connection conn = null;
        try
        {
            if (active > _cfg.MaxConnections)
            {
                Log.Warn($"Refusing connection from {ip} (server full)");
                return;
            }
            client.NoDelay = true;
            client.ReceiveBufferSize = 64 * 1024;
            client.SendBufferSize = 64 * 1024;
            Stream stream = client.GetStream();
            WebSocket ws = null;
            if (websocket)
            {
                WebSocketAcceptor.Result accepted = await WebSocketAcceptor.AcceptAsync(stream, ct);
                if (accepted == null) return;
                ws = accepted.Socket;
                // Behind a reverse proxy every browser arrives from the proxy's address; use the client's.
                if (accepted.ForwardedFor != null && _cfg.TrustedProxies.Contains(ip)) ip = accepted.ForwardedFor;
            }
            int perIp = _perIp.AddOrUpdate(ip, 1, (_, v) => v + 1);
            counted = true;
            if (perIp > _cfg.MaxConnectionsPerIp)
            {
                Log.Warn($"Refusing connection from {ip} (more than {_cfg.MaxConnectionsPerIp} connections from one address)");
                if (ws != null)
                {
                    try { await ws.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "Too many connections", ct); } catch { }
                }
                return;
            }
            conn = new Connection(Interlocked.Increment(ref _nextId), ip, client, stream, ws, _handler);
            _handler.OnConnect(conn);
            await conn.RunAsync(ct);
        }
        catch (Exception e)
        {
            Log.Debug($"Client {ip}: {e.Message}");
        }
        finally
        {
            if (conn != null) _handler.OnDisconnect(conn);
            try { client.Dispose(); } catch { }
            if (counted) _perIp.AddOrUpdate(ip, 0, (_, v) => Math.Max(0, v - 1));
            Interlocked.Decrement(ref _active);
        }
    }
}
