using System;
using System.Runtime.InteropServices;
using System.Text;

namespace HotW.Shared
{
    /// <summary>Reinterprets float bits without BitConverter so it works the same on big-endian consoles.</summary>
    [StructLayout(LayoutKind.Explicit)]
    internal struct FloatBits
    {
        [FieldOffset(0)] public float F;
        [FieldOffset(0)] public int I;
    }

    public sealed class ProtocolException : Exception
    {
        public ProtocolException(string message) : base(message) { }
    }

    /// <summary>
    /// Growable little-endian binary writer. All multi-byte values are written byte by byte so the
    /// wire format is identical on little-endian (PC, Android) and big-endian (Xbox 360, PS3) machines.
    /// </summary>
    public sealed class PacketWriter
    {
        byte[] _buf;
        int _len;

        public PacketWriter() : this(256) { }

        public PacketWriter(int capacity)
        {
            _buf = new byte[Math.Max(16, capacity)];
        }

        public int Length { get { return _len; } }
        public byte[] Buffer { get { return _buf; } }

        public void Reset() { _len = 0; }

        void Ensure(int extra)
        {
            int need = _len + extra;
            if (need <= _buf.Length) return;
            int cap = _buf.Length * 2;
            if (cap < need) cap = need;
            byte[] nb = new byte[cap];
            System.Buffer.BlockCopy(_buf, 0, nb, 0, _len);
            _buf = nb;
        }

        public void WriteByte(byte v)
        {
            Ensure(1);
            _buf[_len++] = v;
        }

        public void WriteSByte(sbyte v) { WriteByte((byte)v); }
        public void WriteBool(bool v) { WriteByte(v ? (byte)1 : (byte)0); }

        public void WriteUShort(ushort v)
        {
            Ensure(2);
            _buf[_len++] = (byte)v;
            _buf[_len++] = (byte)(v >> 8);
        }

        public void WriteShort(short v) { WriteUShort((ushort)v); }

        public void WriteUInt(uint v)
        {
            Ensure(4);
            _buf[_len++] = (byte)v;
            _buf[_len++] = (byte)(v >> 8);
            _buf[_len++] = (byte)(v >> 16);
            _buf[_len++] = (byte)(v >> 24);
        }

        public void WriteInt(int v) { WriteUInt((uint)v); }

        public void WriteULong(ulong v)
        {
            WriteUInt((uint)v);
            WriteUInt((uint)(v >> 32));
        }

        public void WriteLong(long v) { WriteULong((ulong)v); }

        public void WriteFloat(float v)
        {
            FloatBits b = new FloatBits();
            b.I = 0;
            b.F = v;
            WriteInt(b.I);
        }

        public void WriteDouble(double v) { WriteLong(BitConverter.DoubleToInt64Bits(v)); }

        public void WriteString(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                WriteUShort(0);
                return;
            }
            byte[] bytes = Encoding.UTF8.GetBytes(s);
            int n = Math.Min(bytes.Length, 65535);
            WriteUShort((ushort)n);
            WriteBytes(bytes, 0, n);
        }

        public void WriteBytes(byte[] data, int offset, int count)
        {
            if (count <= 0) return;
            Ensure(count);
            System.Buffer.BlockCopy(data, offset, _buf, _len, count);
            _len += count;
        }

        public void WriteByteArray(byte[] data)
        {
            int n = data == null ? 0 : data.Length;
            WriteInt(n);
            if (n > 0) WriteBytes(data, 0, n);
        }

        /// <summary>Starts a length-prefixed frame. Pass the returned position to EndFrame.</summary>
        public int BeginFrame()
        {
            int pos = _len;
            WriteInt(0);
            return pos;
        }

        public void EndFrame(int pos)
        {
            int size = _len - pos - 4;
            _buf[pos] = (byte)size;
            _buf[pos + 1] = (byte)(size >> 8);
            _buf[pos + 2] = (byte)(size >> 16);
            _buf[pos + 3] = (byte)(size >> 24);
        }

        public byte[] ToArray()
        {
            byte[] r = new byte[_len];
            System.Buffer.BlockCopy(_buf, 0, r, 0, _len);
            return r;
        }
    }

    /// <summary>Little-endian binary reader with bounds checking. Malformed input throws ProtocolException.</summary>
    public sealed class PacketReader
    {
        byte[] _buf;
        int _pos;
        int _end;

        public PacketReader(byte[] buf) : this(buf, 0, buf.Length) { }

        public PacketReader(byte[] buf, int offset, int count)
        {
            Reset(buf, offset, count);
        }

        public void Reset(byte[] buf, int offset, int count)
        {
            _buf = buf;
            _pos = offset;
            _end = offset + count;
        }

        public int Remaining { get { return _end - _pos; } }
        public int Position { get { return _pos; } }

        void Need(int n)
        {
            if (n < 0 || _pos + n > _end) throw new ProtocolException("Packet truncated");
        }

        public byte ReadByte()
        {
            Need(1);
            return _buf[_pos++];
        }

        public sbyte ReadSByte() { return (sbyte)ReadByte(); }
        public bool ReadBool() { return ReadByte() != 0; }

        public ushort ReadUShort()
        {
            Need(2);
            ushort v = (ushort)(_buf[_pos] | (_buf[_pos + 1] << 8));
            _pos += 2;
            return v;
        }

        public short ReadShort() { return (short)ReadUShort(); }

        public uint ReadUInt()
        {
            Need(4);
            uint v = (uint)(_buf[_pos] | (_buf[_pos + 1] << 8) | (_buf[_pos + 2] << 16) | (_buf[_pos + 3] << 24));
            _pos += 4;
            return v;
        }

        public int ReadInt() { return (int)ReadUInt(); }

        public ulong ReadULong()
        {
            ulong lo = ReadUInt();
            ulong hi = ReadUInt();
            return lo | (hi << 32);
        }

        public long ReadLong() { return (long)ReadULong(); }

        public float ReadFloat()
        {
            FloatBits b = new FloatBits();
            b.F = 0f;
            b.I = ReadInt();
            return b.F;
        }

        /// <summary>Reads a float and rejects NaN/Infinity (never trust floats from the network).</summary>
        public float ReadFiniteFloat()
        {
            float f = ReadFloat();
            if (float.IsNaN(f) || float.IsInfinity(f)) throw new ProtocolException("Non-finite float");
            return f;
        }

        public double ReadDouble() { return BitConverter.Int64BitsToDouble(ReadLong()); }

        public string ReadString() { return ReadString(65535); }

        public string ReadString(int maxBytes)
        {
            int n = ReadUShort();
            if (n > maxBytes) throw new ProtocolException("String too long");
            Need(n);
            string s = n == 0 ? string.Empty : Encoding.UTF8.GetString(_buf, _pos, n);
            _pos += n;
            return s;
        }

        public byte[] ReadBytes(int count)
        {
            Need(count);
            byte[] r = new byte[count];
            System.Buffer.BlockCopy(_buf, _pos, r, 0, count);
            _pos += count;
            return r;
        }

        public byte[] ReadByteArray(int maxLength)
        {
            int n = ReadInt();
            if (n < 0 || n > maxLength) throw new ProtocolException("Byte array too long");
            return ReadBytes(n);
        }
    }

    /// <summary>
    /// Splits a byte stream into frames of the form [int32 length][payload]. Used by every transport
    /// (TCP streams and WebSocket messages share the same framing).
    /// </summary>
    public sealed class FrameDecoder
    {
        byte[] _buf = new byte[8192];
        int _start;
        int _len;
        readonly int _maxFrame;

        public FrameDecoder(int maxFrameSize)
        {
            _maxFrame = maxFrameSize;
        }

        public int Buffered { get { return _len; } }

        public void Append(byte[] data, int offset, int count)
        {
            if (count <= 0) return;
            if (_start + _len + count > _buf.Length)
            {
                if (_len + count <= _buf.Length)
                {
                    System.Buffer.BlockCopy(_buf, _start, _buf, 0, _len);
                }
                else
                {
                    int cap = Math.Max(_buf.Length * 2, _len + count);
                    byte[] nb = new byte[cap];
                    System.Buffer.BlockCopy(_buf, _start, nb, 0, _len);
                    _buf = nb;
                }
                _start = 0;
            }
            System.Buffer.BlockCopy(data, offset, _buf, _start + _len, count);
            _len += count;
        }

        public bool TryRead(out byte[] frame)
        {
            frame = null;
            if (_len < 4) return false;
            int size = _buf[_start] | (_buf[_start + 1] << 8) | (_buf[_start + 2] << 16) | (_buf[_start + 3] << 24);
            if (size < 1 || size > _maxFrame) throw new ProtocolException("Bad frame size " + size);
            if (_len < 4 + size) return false;
            frame = new byte[size];
            System.Buffer.BlockCopy(_buf, _start + 4, frame, 0, size);
            _start += 4 + size;
            _len -= 4 + size;
            if (_len == 0) _start = 0;
            return true;
        }
    }
}
