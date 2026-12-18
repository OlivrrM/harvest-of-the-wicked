using System.Net.Sockets;
using System.Net.WebSockets;
using System.Threading.Channels;
using HotW.Server.Core;
using HotW.Shared;

namespace HotW.Server.Net;

public interface INetHandler
{
    void OnConnect(Connection connection);
    void OnMessage(Connection connection, byte[] frame);
    void OnDisconnect(Connection connection);
}

/// <summary>
/// One client connection (raw TCP or WebSocket). Reading and writing run on the thread pool; the game
/// thread only calls Send/Flush/Close. Outgoing messages are batched per tick into one write.
/// </summary>
public sealed class Connection
{
    const long MaxBacklogBytes = 8L * 1024 * 1024;
    const int MaxMessagesPerSecond = 150;

    public readonly int Id;
    public readonly string Ip;
    readonly TcpClient _client;
    readonly Stream _stream;
    readonly WebSocket _ws;
    readonly INetHandler _handler;
    readonly Channel<byte[]> _out = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    readonly PacketWriter _batch = new(8192);
    readonly CancellationTokenSource _cts = new();
    long _backlog;
    volatile bool _closed;
    int _windowCount;
    long _windowStart;
    long _lastReceiveTicks;

    public string CloseReason { get; private set; }
    public bool IsClosed => _closed;
    public bool IsWebSocket => _ws != null;
    public long BytesSent;
    public long BytesReceived;

    /// <summary>Seconds since the last message arrived from this client.</summary>
    public double IdleSeconds => (Environment.TickCount64 - Interlocked.Read(ref _lastReceiveTicks)) / 1000.0;

    public Connection(int id, string ip, TcpClient client, Stream stream, WebSocket ws, INetHandler handler)
    {
        Id = id;
        Ip = ip;
        _client = client;
        _stream = stream;
        _ws = ws;
        _handler = handler;
        _lastReceiveTicks = Environment.TickCount64;
        _windowStart = Environment.TickCount64;
    }

    public async Task RunAsync(CancellationToken serverToken)
    {
        using CancellationTokenRegistration reg = serverToken.Register(() => _cts.Cancel());
        Task writer = WriteLoop();
        try
        {
            await ReadLoop();
        }
        catch (OperationCanceledException) { }
        catch (ProtocolException e) { SetReason("Protocol error: " + e.Message); }
        catch (IOException) { SetReason("Connection lost"); }
        catch (SocketException) { SetReason("Connection lost"); }
        catch (WebSocketException) { SetReason("Connection lost"); }
        catch (Exception e) { SetReason("Error: " + e.Message); Log.Warn($"Connection {Id} read error: {e}"); }
        finally
        {
            _closed = true;
            _out.Writer.TryComplete();
            try { await writer.WaitAsync(TimeSpan.FromSeconds(2)); } catch { }
            _cts.Cancel();
        }
    }

    async Task ReadLoop()
    {
        FrameDecoder decoder = new(Protocol.MaxFrameSize);
        byte[] buf = new byte[16384];
        CancellationToken ct = _cts.Token;
        while (!_closed)
        {
            int n;
            if (_ws != null)
            {
                WebSocketReceiveResult res = await _ws.ReceiveAsync(new ArraySegment<byte>(buf), ct);
                if (res.MessageType == WebSocketMessageType.Close)
                {
                    SetReason("Client closed the connection");
                    return;
                }
                if (res.MessageType == WebSocketMessageType.Text) throw new ProtocolException("Text frames are not supported");
                n = res.Count;
                if (n == 0) continue;
            }
            else
            {
                n = await _stream.ReadAsync(buf.AsMemory(0, buf.Length), ct);
                if (n <= 0)
                {
                    SetReason("Client disconnected");
                    return;
                }
            }
            Interlocked.Add(ref BytesReceived, n);
            Interlocked.Exchange(ref _lastReceiveTicks, Environment.TickCount64);
            decoder.Append(buf, 0, n);
            while (decoder.TryRead(out byte[] frame))
            {
                if (!CheckRate()) throw new ProtocolException("Message flood");
                _handler.OnMessage(this, frame);
            }
        }
    }

    bool CheckRate()
    {
        long now = Environment.TickCount64;
        if (now - _windowStart >= 1000)
        {
            _windowStart = now;
            _windowCount = 0;
        }
        return ++_windowCount <= MaxMessagesPerSecond;
    }

    async Task WriteLoop()
    {
        CancellationToken ct = _cts.Token;
        try
        {
            await foreach (byte[] data in _out.Reader.ReadAllAsync(ct))
            {
                Interlocked.Add(ref _backlog, -data.Length);
                Interlocked.Add(ref BytesSent, data.Length);
                if (_ws != null) await _ws.SendAsync(data, WebSocketMessageType.Binary, true, ct);
                else await _stream.WriteAsync(data, ct);
            }
            if (_ws != null && _ws.State == WebSocketState.Open)
            {
                using CancellationTokenSource t = new(TimeSpan.FromSeconds(1));
                try { await _ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closed", t.Token); } catch { }
            }
        }
        catch { }
        finally
        {
            _cts.Cancel();
        }
    }

    void SetReason(string reason)
    {
        if (CloseReason == null) CloseReason = reason;
    }

    // ---------------------------------------------------------------- game thread API

    public void Send(Message message)
    {
        if (_closed) return;
        message.WriteFramed(_batch);
        if (_batch.Length > 256 * 1024) Flush();
    }

    public void Flush()
    {
        if (_batch.Length == 0) return;
        if (_closed)
        {
            _batch.Reset();
            return;
        }
        byte[] data = _batch.ToArray();
        _batch.Reset();
        if (Interlocked.Add(ref _backlog, data.Length) > MaxBacklogBytes)
        {
            Close("Connection too slow");
            return;
        }
        _out.Writer.TryWrite(data);
    }

    public void Close(string reason)
    {
        if (_closed) return;
        SetReason(reason);
        _closed = true;
        _out.Writer.TryComplete();
    }

    /// <summary>Sends a Kicked message with the reason, then closes once it has been written.</summary>
    public void Kick(string reason)
    {
        if (_closed) return;
        Send(new KickedMsg { Reason = reason });
        Flush();
        Close(reason);
    }
}
