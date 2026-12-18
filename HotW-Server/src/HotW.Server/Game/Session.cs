using HotW.Server.Data;
using HotW.Server.Net;
using HotW.Shared;

namespace HotW.Server.Game;

public enum SessionState
{
    /// <summary>Waiting for the client's Hello.</summary>
    Connected,
    /// <summary>Greeted; may register or log in.</summary>
    Ready,
    /// <summary>A password is being hashed on the thread pool.</summary>
    Authenticating,
    /// <summary>Logged in, browsing instances and rosters.</summary>
    LoggedIn,
    /// <summary>Playing a character inside an instance.</summary>
    InWorld
}

/// <summary>Game-thread state for one connection.</summary>
public sealed class Session
{
    public readonly Connection Conn;
    public SessionState State = SessionState.Connected;
    public AccountRecord Account;
    public byte Platform;
    public string ClientVersion = "";
    public Instance Selected;
    public PlayerEntity Player;
    public int FailedLogins;
    public double ConnectedAt;

    public Session(Connection conn, double now)
    {
        Conn = conn;
        ConnectedAt = now;
    }

    public int Id => Conn.Id;
    public string Name => Account != null ? Account.Username : "#" + Conn.Id;
    public bool IsAdmin => Account != null && Account.IsAdmin;

    public void Send(Message m) => Conn.Send(m);
    public void Error(string text) => Conn.Send(new ErrorMsg { Text = text });
    public void Notice(string text, byte kind = NoticeKind.Info) => Conn.Send(new NoticeMsg { Kind = kind, Text = text });
    public void System(string text) => Conn.Send(new ChatMsg { Channel = ChatChannel.System, Sender = "", Text = text });
}
