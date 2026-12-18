using System.Net;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;

namespace HotW.Server.Net;

/// <summary>
/// Performs the RFC 6455 HTTP upgrade by hand (no HttpListener / URL ACLs needed) and then hands the
/// stream to the framework's WebSocket framing implementation.
/// </summary>
public static class WebSocketAcceptor
{
    const string Magic = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

    public sealed class Result
    {
        public WebSocket Socket;
        /// <summary>The client address a reverse proxy reported (X-Forwarded-For / X-Real-IP), or null.</summary>
        public string ForwardedFor;
    }

    public static async Task<Result> AcceptAsync(Stream stream, CancellationToken ct)
    {
        byte[] buf = new byte[8192];
        int len = 0;
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        int headerEnd;
        while (true)
        {
            int n = await stream.ReadAsync(buf.AsMemory(len, buf.Length - len), timeout.Token);
            if (n <= 0) return null;
            len += n;
            headerEnd = IndexOfHeaderEnd(buf, len);
            if (headerEnd >= 0) break;
            if (len >= buf.Length) return null;
        }

        string request = Encoding.ASCII.GetString(buf, 0, headerEnd);
        string key = null, forwarded = null, realIp = null;
        bool upgrade = false;
        foreach (string rawLine in request.Split("\r\n"))
        {
            int colon = rawLine.IndexOf(':');
            if (colon <= 0) continue;
            string name = rawLine[..colon].Trim();
            string value = rawLine[(colon + 1)..].Trim();
            if (name.Equals("Sec-WebSocket-Key", StringComparison.OrdinalIgnoreCase)) key = value;
            else if (name.Equals("Upgrade", StringComparison.OrdinalIgnoreCase) &&
                     value.Contains("websocket", StringComparison.OrdinalIgnoreCase)) upgrade = true;
            else if (name.Equals("X-Forwarded-For", StringComparison.OrdinalIgnoreCase)) forwarded = value;
            else if (name.Equals("X-Real-IP", StringComparison.OrdinalIgnoreCase)) realIp = value;
        }

        if (!upgrade || string.IsNullOrEmpty(key))
        {
            byte[] bad = Encoding.ASCII.GetBytes(
                "HTTP/1.1 400 Bad Request\r\nContent-Type: text/plain\r\nConnection: close\r\n\r\nHarvest of the Wicked game server (WebSocket endpoint).\r\n");
            await stream.WriteAsync(bad, ct);
            return null;
        }

        string accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + Magic)));
        string response = "HTTP/1.1 101 Switching Protocols\r\n" +
                          "Upgrade: websocket\r\n" +
                          "Connection: Upgrade\r\n" +
                          "Sec-WebSocket-Accept: " + accept + "\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(response), ct);

        return new Result
        {
            Socket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions
            {
                IsServer = true,
                KeepAliveInterval = TimeSpan.FromSeconds(30)
            }),
            ForwardedFor = ParseForwarded(forwarded) ?? ParseAddress(realIp)
        };
    }

    /// <summary>
    /// X-Forwarded-For is "client, proxy1, proxy2"; each proxy appends the address it received from, so the
    /// last entry is the one our trusted proxy added and the only one that cannot be forged by the client.
    /// </summary>
    static string ParseForwarded(string header)
    {
        if (string.IsNullOrEmpty(header)) return null;
        string[] parts = header.Split(',');
        return ParseAddress(parts[^1]);
    }

    static string ParseAddress(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return IPAddress.TryParse(value.Trim(), out IPAddress a) ? a.ToString() : null;
    }

    static int IndexOfHeaderEnd(byte[] buf, int len)
    {
        for (int i = 3; i < len; i++)
        {
            if (buf[i - 3] == '\r' && buf[i - 2] == '\n' && buf[i - 1] == '\r' && buf[i] == '\n') return i + 1;
        }
        return -1;
    }
}
