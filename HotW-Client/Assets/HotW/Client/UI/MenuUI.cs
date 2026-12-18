using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>Connect, login, realm (instance) selection, the five-faction character rotation and the death screen.</summary>
    public sealed class MenuUI
    {
        readonly GameClient _g;
        string _host, _port, _user, _pass = "";
        bool _ws;
        Vector2 _scroll;
        bool _showTransfer;

        public MenuUI(GameClient g)
        {
            _g = g;
            _host = g.Settings.Host;
            _port = g.Settings.Port.ToString();
            _ws = g.Settings.UseWebSocket;
            _user = g.Settings.Username ?? "";
            if (!string.IsNullOrEmpty(g.Settings.Password)) _pass = g.Settings.Password;
        }

        public void Draw()
        {
            GUI.Label(new Rect(0, 24, UI.Width, 40), "Harvest of the Wicked", UI.Title);
            float w = 560f;
            Rect area = new Rect((UI.Width - w) * 0.5f, 80f, w, UI.Height - 120f);
            switch (_g.Screen)
            {
                case ClientScreen.Connect: Connect(area); break;
                case ClientScreen.Connecting: Connecting(area); break;
                case ClientScreen.Login: Login(area); break;
                case ClientScreen.Instances: InstancesScreen(new Rect((UI.Width - 760f) * 0.5f, 80f, 760f, UI.Height - 120f)); break;
                case ClientScreen.Roster: RosterScreen(new Rect((UI.Width - 760f) * 0.5f, 80f, 760f, UI.Height - 120f)); break;
                case ClientScreen.Dead: Dead(area); break;
                case ClientScreen.World: Connecting(area); break;
            }
            if (!string.IsNullOrEmpty(_g.Status))
            {
                Color c = _g.StatusIsError ? new Color(1f, 0.5f, 0.45f) : new Color(0.85f, 0.85f, 0.8f);
                UI.ShadowLabel(new Rect(20, UI.Height - 34, UI.Width - 40, 24), _g.Status, c, UI.LabelCenter);
            }
            GUI.Label(new Rect(8, UI.Height - 20, 300, 20), "v" + Protocol.GameVersion, UI.LabelSmall);
        }

        bool Enter()
        {
            Event e = Event.current;
            return e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
        }

        void Connect(Rect area)
        {
            GUILayout.BeginArea(area, UI.Box);
            GUILayout.Label("Server", UI.LabelBold);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Host", UI.Label, GUILayout.Width(70));
            _host = GUILayout.TextField(_host, 128, UI.Field);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Port", UI.Label, GUILayout.Width(70));
            _port = GUILayout.TextField(_port, 6, UI.Field, GUILayout.Width(100));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (ClientSettings.IsWebGL) GUILayout.Label("Browser builds connect with a WebSocket" + (_g.Settings.SecureWebSocket ? " (wss)" : "") + ".", UI.LabelSmall);
            GUILayout.Space(8);
            GUILayout.Label("Accounts belong to the server you connect to. The default port is " + Protocol.DefaultTcpPort +
                            " (" + Protocol.DefaultWebSocketPort + " for browsers).", UI.LabelSmall);
            GUILayout.Space(10);
            if (GUILayout.Button("Connect", UI.Button, GUILayout.Height(36)) || Enter())
            {
                _g.Settings.Host = _host.Trim();
                int p;
                if (int.TryParse(_port, out p) && p > 0 && p < 65536) _g.Settings.Port = p;
                _g.Settings.UseWebSocket = _ws || ClientSettings.IsWebGL;
                _g.Connect();
            }
            GUILayout.EndArea();
        }

        void Connecting(Rect area)
        {
            GUILayout.BeginArea(new Rect(area.x, area.y, area.width, 120), UI.Box);
            GUILayout.Label("Please wait...", UI.LabelCenter);
            GUILayout.Space(10);
            if (GUILayout.Button("Cancel", UI.Button)) _g.Disconnect();
            GUILayout.EndArea();
        }

        void Login(Rect area)
        {
            GUILayout.BeginArea(area, UI.Box);
            GUILayout.Label(string.IsNullOrEmpty(_g.ServerName) ? "Server" : _g.ServerName, UI.LabelBold);
            if (!string.IsNullOrEmpty(_g.Motd)) GUILayout.Label(_g.Motd, UI.LabelSmall);
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Username", UI.Label, GUILayout.Width(90));
            _user = GUILayout.TextField(_user, Protocol.MaxNameLength + 8, UI.Field);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Password", UI.Label, GUILayout.Width(90));
            _pass = GUILayout.PasswordField(_pass, '*', 128, UI.Field);
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Log in", UI.Button, GUILayout.Height(34)) || Enter()) _g.Login(_user.Trim(), _pass, false);
            GUI.enabled = _g.RegistrationOpen;
            if (GUILayout.Button("Create account", UI.Button, GUILayout.Height(34))) _g.Login(_user.Trim(), _pass, true);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.Label("Passwords are sent to the server as typed; don't reuse an important password on servers you don't trust.", UI.LabelSmall);
            GUILayout.Space(6);
            if (GUILayout.Button("Disconnect", UI.Button)) _g.Disconnect();
            GUILayout.EndArea();
        }

        static string FactionDots(byte aliveMask)
        {
            string s = "";
            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            {
                bool alive = (aliveMask & (1 << f)) != 0;
                Color c = alive ? TilePalette.Faction(f) : new Color(0.3f, 0.3f, 0.3f);
                s += UI.Colored(alive ? "■ " : "□ ", c);
            }
            return s;
        }

        void InstancesScreen(Rect area)
        {
            GUILayout.BeginArea(area, UI.Box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Choose a realm" + (string.IsNullOrEmpty(_g.Username) ? "" : "  -  " + _g.Username + (_g.IsAdmin ? " (admin)" : "")), UI.LabelBold);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Refresh", UI.Button, GUILayout.Width(90))) _g.RefreshInstances();
            if (GUILayout.Button("Log out", UI.Button, GUILayout.Width(90))) _g.Logout();
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            _scroll = GUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < _g.Instances.Count; i++)
            {
                InstanceSummary s = _g.Instances[i];
                GUILayout.BeginVertical(UI.Box);
                GUILayout.BeginHorizontal();
                GUILayout.Label("<b>" + s.Name + "</b>   " + UI.Colored(s.Status ?? "", new Color(0.9f, 0.8f, 0.5f)), UI.Label);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(s.HasCharacter ? "Play" : "Join", UI.Button, GUILayout.Width(110), GUILayout.Height(30))) _g.JoinInstance(s.Id);
                GUILayout.EndHorizontal();
                if (!string.IsNullOrEmpty(s.Description)) GUILayout.Label(s.Description, UI.LabelSmall);
                GUILayout.Label("Day " + s.Day + "   Players online: " + s.PlayersOnline + "   Factions: " + FactionDots(s.AliveMask), UI.LabelSmall);
                if (s.HasCharacter)
                    GUILayout.Label("Your character: " + UI.Colored(s.ActiveName + " (" + Factions.NameOf(s.ActiveFaction) + ", level " + s.ActiveLevel + ")", TilePalette.Faction(s.ActiveFaction)), UI.LabelSmall);
                GUILayout.EndVertical();
            }
            if (_g.Instances.Count == 0) GUILayout.Label("This server has no realms.", UI.Label);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void RosterScreen(Rect area)
        {
            RosterMsg r = _g.Roster;
            if (r == null) return;
            GUILayout.BeginArea(area, UI.Box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("<b>" + r.InstanceName + "</b>  -  your rotation", UI.Label);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Back", UI.Button, GUILayout.Width(90)))
            {
                _showTransfer = false;
                _g.RefreshInstances();
                _g.Screen = ClientScreen.Instances;
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("You play the five factions in turn. When a character dies it is locked away and the next faction's character takes over; " +
                            "the rotation comes back round to it later, greatly set back. Eliminated factions are skipped.", UI.LabelSmall);
            GUILayout.Space(6);

            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            {
                RosterSlot s = r.Slots[f];
                FactionDef fd = Factions.Get(f);
                bool active = f == r.ActiveFaction;
                GUILayout.BeginHorizontal(UI.Box);
                Rect sw = GUILayoutUtility.GetRect(14, 40, GUILayout.Width(14));
                UI.Rect(sw, s.Eliminated ? new Color(0.25f, 0.25f, 0.25f) : TilePalette.Faction(f));
                GUILayout.BeginVertical();
                string head = (active ? "▶ " : "") + "<b>" + fd.Name + "</b>  " + UI.Colored(fd.Race + " of the " + fd.Biome, new Color(0.7f, 0.7f, 0.7f));
                GUILayout.Label(head, UI.Label);
                string state;
                if (s.Eliminated) state = UI.Colored("Faction eliminated in this realm", new Color(0.6f, 0.6f, 0.6f));
                else if (!s.Exists) state = active ? UI.Colored("Create this character to play", new Color(1f, 0.85f, 0.45f)) : "No character yet";
                else state = s.Name + ", level " + s.Level + (s.Alive ? "" : UI.Colored("  (dead - locked)", new Color(1f, 0.45f, 0.4f)));
                GUILayout.Label(state, UI.LabelSmall);
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            if (r.NeedsCreate)
            {
                // Characters always carry the account's name.
                string who = string.IsNullOrEmpty(_g.Username) ? "your character" : _g.Username;
                if (GUILayout.Button("Create " + who + " of " + Factions.NameOf(r.ActiveFaction), UI.Button, GUILayout.Height(40)) || Enter())
                    _g.CreateCharacter();
            }
            else
            {
                RosterSlot a = r.Slots[r.ActiveFaction];
                if (GUILayout.Button("Enter the world as " + (a.Name ?? "?") + " (" + Factions.NameOf(r.ActiveFaction) + ")", UI.Button, GUILayout.Height(40)) || Enter())
                    _g.EnterWorld();
            }

            GUILayout.Space(8);
            _showTransfer = GUILayout.Toggle(_showTransfer, " Bring a character here from another realm", GUI.skin.toggle);
            if (_showTransfer)
            {
                bool any = false;
                for (int i = 0; i < _g.Instances.Count; i++)
                {
                    InstanceSummary s = _g.Instances[i];
                    if (s.Id == r.InstanceId || !s.HasCharacter) continue;
                    any = true;
                    if (GUILayout.Button("Bring " + s.ActiveName + " (" + Factions.NameOf(s.ActiveFaction) + ", level " + s.ActiveLevel + ") from " + s.Name, UI.Button))
                        _g.Transfer(s.Id, r.InstanceId);
                }
                if (!any) GUILayout.Label("You have no living characters in other realms.", UI.LabelSmall);
            }
            GUILayout.EndArea();
        }

        void Dead(Rect area)
        {
            GUILayout.BeginArea(new Rect(area.x, area.y + 40, area.width, 260), UI.Box);
            GUILayout.Label(UI.Colored("<size=22><b>You have fallen</b></size>", new Color(0.9f, 0.3f, 0.25f)), UI.LabelCenter);
            GUILayout.Space(10);
            DiedMsg d = _g.Death;
            if (d != null)
            {
                GUILayout.Label(d.Text, UI.LabelCenter);
                GUILayout.Space(6);
                GUILayout.Label("Next in your rotation: " + UI.Colored(Factions.NameOf(d.NextFaction), TilePalette.Faction(d.NextFaction)), UI.LabelCenter);
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Continue", UI.Button, GUILayout.Height(38)) || Enter()) _g.JoinInstance(_g.CurrentInstanceId);
            GUILayout.EndArea();
        }
    }
}
