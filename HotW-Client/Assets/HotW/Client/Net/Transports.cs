using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;

namespace HotW.Client
{
    public enum TransportState { Idle, Connecting, Connected, Closed }

    /// <summary>A byte pipe to the server. Framing and messages are handled by NetClient.</summary>
    public interface ITransport
    {
        TransportState State { get; }
        string Error { get; }
        void Connect(string host, int port, string url);
        void Send(byte[] data, int offset, int count);
        /// <summary>Moves every received chunk of bytes into 'into' (non-blocking).</summary>
        void Receive(List<byte[]> into);
        void Close();
    }

    /// <summary>
    /// Plain TCP for desktop, mobile and console builds. One background thread connects and reads, another
    /// writes, so the game loop never blocks on the network.
    /// </summary>
    public sealed class TcpTransport : ITransport
    {
        const int ConnectTimeoutMs = 8000;

        readonly object _lock = new object();
        readonly Queue<byte[]> _received = new Queue<byte[]>();
        readonly Queue<byte[]> _outgoing = new Queue<byte[]>();
        readonly AutoResetEvent _sendSignal = new AutoResetEvent(false);
        Socket _socket;
        volatile TransportState _state = TransportState.Idle;
        volatile string _error;

        public TransportState State { get { return _state; } }
        public string Error { get { return _error; } }

        public void Connect(string host, int port, string url)
        {
            _state = TransportState.Connecting;
            Thread t = new Thread(() => ReadLoop(host, port));
            t.IsBackground = true;
            t.Name = "HotW TCP read";
            t.Start();
        }

        void ReadLoop(string host, int port)
        {
            try
            {
                IPAddress address = Resolve(host);
                Socket s = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                s.NoDelay = true;
                s.ReceiveBufferSize = 128 * 1024;
                s.SendBufferSize = 64 * 1024;
                IAsyncResult ar = s.BeginConnect(new IPEndPoint(address, port), null, null);
                if (!ar.AsyncWaitHandle.WaitOne(ConnectTimeoutMs))
                {
                    try { s.Close(); } catch (Exception) { }
                    throw new Exception("Timed out connecting to " + host + ":" + port);
                }
                s.EndConnect(ar);
                _socket = s;
                if (_state == TransportState.Closed)
                {
                    s.Close();
                    return;
                }
                _state = TransportState.Connected;

                Thread writer = new Thread(WriteLoop);
                writer.IsBackground = true;
                writer.Name = "HotW TCP write";
                writer.Start();

                byte[] buf = new byte[64 * 1024];
                while (_state == TransportState.Connected)
                {
                    int n = s.Receive(buf);
                    if (n <= 0)
                    {
                        if (_error == null) _error = "The server closed the connection.";
                        break;
                    }
                    byte[] chunk = new byte[n];
                    Buffer.BlockCopy(buf, 0, chunk, 0, n);
                    lock (_lock) _received.Enqueue(chunk);
                }
            }
            catch (Exception e)
            {
                if (_state != TransportState.Closed && _error == null) _error = Friendly(e);
            }
            _state = TransportState.Closed;
            _sendSignal.Set();
        }

        void WriteLoop()
        {
            try
            {
                while (_state == TransportState.Connected)
                {
                    _sendSignal.WaitOne(250);
                    while (true)
                    {
                        byte[] data;
                        lock (_lock)
                        {
                            if (_outgoing.Count == 0) break;
                            data = _outgoing.Dequeue();
                        }
                        int sent = 0;
                        while (sent < data.Length) sent += _socket.Send(data, sent, data.Length - sent, SocketFlags.None);
                    }
                }
            }
            catch (Exception e)
            {
                if (_state != TransportState.Closed && _error == null) _error = Friendly(e);
                _state = TransportState.Closed;
            }
        }

        static IPAddress Resolve(string host)
        {
            IPAddress ip;
            if (IPAddress.TryParse(host, out ip)) return ip;
            IPAddress[] all = Dns.GetHostAddresses(host);
            for (int i = 0; i < all.Length; i++)
                if (all[i].AddressFamily == AddressFamily.InterNetwork) return all[i];
            if (all.Length > 0) return all[0];
            throw new Exception("Unknown host " + host);
        }

        static string Friendly(Exception e)
        {
            SocketException se = e as SocketException;
            if (se != null)
            {
                if (se.SocketErrorCode == SocketError.ConnectionRefused) return "Connection refused. Is the server running?";
                if (se.SocketErrorCode == SocketError.ConnectionReset) return "The connection was reset.";
                if (se.SocketErrorCode == SocketError.TimedOut) return "The connection timed out.";
            }
            return e.Message;
        }

        public void Send(byte[] data, int offset, int count)
        {
            if (_state != TransportState.Connected || count <= 0) return;
            byte[] copy = new byte[count];
            Buffer.BlockCopy(data, offset, copy, 0, count);
            lock (_lock) _outgoing.Enqueue(copy);
            _sendSignal.Set();
        }

        public void Receive(List<byte[]> into)
        {
            lock (_lock)
            {
                while (_received.Count > 0) into.Add(_received.Dequeue());
            }
        }

        public void Close()
        {
            _state = TransportState.Closed;
            _sendSignal.Set();
            Socket s = _socket;
            if (s != null)
            {
                try { s.Shutdown(SocketShutdown.Both); } catch (Exception) { }
                try { s.Close(); } catch (Exception) { }
            }
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>
    /// Browser WebSocket through Plugins/WebGL/HotWSocket.jslib. The server speaks the exact same framed
    /// protocol on its WebSocket port, so NetClient does not care which transport is used.
    /// </summary>
    public sealed class WebSocketTransport : ITransport
    {
        [DllImport("__Internal")] static extern int HotWSocket_Connect(string url);
        [DllImport("__Internal")] static extern int HotWSocket_State(int id);
        [DllImport("__Internal")] static extern int HotWSocket_Send(int id, byte[] data, int offset, int count);
        [DllImport("__Internal")] static extern int HotWSocket_PeekSize(int id);
        [DllImport("__Internal")] static extern int HotWSocket_Recv(int id, byte[] buffer, int max);
        [DllImport("__Internal")] static extern void HotWSocket_Close(int id);

        int _id;
        bool _closed;
        string _error;
        byte[] _buf = new byte[64 * 1024];

        public TransportState State
        {
            get
            {
                if (_closed || _id == 0) return _id == 0 && !_closed ? TransportState.Idle : TransportState.Closed;
                int s = HotWSocket_State(_id);
                if (s == 0) return TransportState.Connecting;
                if (s == 1) return TransportState.Connected;
                if (_error == null) _error = "The connection to the server was lost.";
                return TransportState.Closed;
            }
        }

        public string Error { get { return _error; } }

        public void Connect(string host, int port, string url)
        {
            _id = HotWSocket_Connect(url);
        }

        public void Send(byte[] data, int offset, int count)
        {
            if (_id != 0 && !_closed) HotWSocket_Send(_id, data, offset, count);
        }

        public void Receive(List<byte[]> into)
        {
            if (_id == 0 || _closed) return;
            while (true)
            {
                int size = HotWSocket_PeekSize(_id);
                if (size <= 0) break;
                if (size > _buf.Length) _buf = new byte[size];
                int n = HotWSocket_Recv(_id, _buf, _buf.Length);
                byte[] chunk = new byte[n];
                Buffer.BlockCopy(_buf, 0, chunk, 0, n);
                into.Add(chunk);
            }
        }

        public void Close()
        {
            if (_id != 0 && !_closed) HotWSocket_Close(_id);
            _closed = true;
        }
    }
#endif
}
