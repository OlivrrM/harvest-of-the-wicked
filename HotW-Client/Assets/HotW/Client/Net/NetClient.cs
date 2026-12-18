using System;
using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Turns the transport's byte stream into messages and back. Outgoing messages are batched into one
    /// buffer and flushed once per frame.
    /// </summary>
    public sealed class NetClient
    {
        ITransport _transport;
        FrameDecoder _decoder;
        readonly PacketWriter _out = new PacketWriter(16 * 1024);
        readonly List<byte[]> _chunks = new List<byte[]>();
        public readonly List<Message> Inbox = new List<Message>();

        bool _wasConnected;
        float _nextPing;
        public string Error;
        public float RttMs = -1f;
        public long BytesIn;
        public long BytesOut;
        public int MessagesIn;

        public bool IsConnected { get { return _transport != null && _transport.State == TransportState.Connected; } }
        public bool IsConnecting { get { return _transport != null && _transport.State == TransportState.Connecting; } }
        public bool IsIdle { get { return _transport == null || _transport.State == TransportState.Closed || _transport.State == TransportState.Idle; } }

        /// <summary>Raised once when an established or attempted connection ends.</summary>
        public event Action<string> Disconnected;
        public event Action ConnectedEvent;

        public void Connect(ClientSettings s)
        {
            Close();
            Error = null;
            RttMs = -1f;
            _decoder = new FrameDecoder(Protocol.MaxFrameSize);
            _out.Reset();
            _wasConnected = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            _transport = new WebSocketTransport();
#else
            if (s.UseWebSocket)
                Debug.LogWarning("HotW: WebSocket transport is only used by WebGL builds; connecting with TCP instead.");
            _transport = new TcpTransport();
#endif
            _transport.Connect(s.Host, s.Port, s.WebSocketUrl);
        }

        public void Send(Message m)
        {
            if (!IsConnected) return;
            m.WriteFramed(_out);
        }

        public void Poll()
        {
            Inbox.Clear();
            if (_transport == null) return;
            TransportState state = _transport.State;
            if (state == TransportState.Connected && !_wasConnected)
            {
                _wasConnected = true;
                if (ConnectedEvent != null) ConnectedEvent();
            }

            _chunks.Clear();
            _transport.Receive(_chunks);
            try
            {
                for (int i = 0; i < _chunks.Count; i++)
                {
                    byte[] c = _chunks[i];
                    BytesIn += c.Length;
                    _decoder.Append(c, 0, c.Length);
                }
                byte[] frame;
                while (_decoder.TryRead(out frame))
                {
                    Message m = MessageFactory.ParseS2C(frame);
                    MessagesIn++;
                    PongMsg pong = m as PongMsg;
                    if (pong != null)
                    {
                        uint now = (uint)(Time.realtimeSinceStartup * 1000f);
                        float rtt = now - pong.ClientTime;
                        RttMs = RttMs < 0f ? rtt : Mathf.Lerp(RttMs, rtt, 0.3f);
                        continue;
                    }
                    Inbox.Add(m);
                }
            }
            catch (ProtocolException e)
            {
                Fail("Bad data from server: " + e.Message);
                return;
            }

            if (state == TransportState.Connected && Time.realtimeSinceStartup >= _nextPing)
            {
                _nextPing = Time.realtimeSinceStartup + 2f;
                Send(new PingMsg { ClientTime = (uint)(Time.realtimeSinceStartup * 1000f) });
            }

            if (state == TransportState.Closed)
            {
                string reason = _transport.Error ?? (_wasConnected ? "Disconnected from the server." : "Could not connect to the server.");
                Fail(reason);
            }
        }

        public void Flush()
        {
            if (_out.Length == 0 || _transport == null) return;
            if (IsConnected)
            {
                _transport.Send(_out.Buffer, 0, _out.Length);
                BytesOut += _out.Length;
            }
            _out.Reset();
        }

        void Fail(string reason)
        {
            if (_transport == null) return;
            ITransport t = _transport;
            _transport = null;
            t.Close();
            Error = reason;
            if (Disconnected != null) Disconnected(reason);
        }

        public void Close()
        {
            if (_transport == null) return;
            Flush();
            _transport.Close();
            _transport = null;
        }
    }
}
