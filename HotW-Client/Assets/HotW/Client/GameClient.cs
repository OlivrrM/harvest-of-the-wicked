using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public enum ClientScreen { Connect, Connecting, Login, Instances, Roster, World, Dead }

    public sealed class ChatLine
    {
        public string Text;
        public Color Color;
        public float Time;
    }

    /// <summary>
    /// The whole client in one MonoBehaviour: it creates itself when any scene loads, owns the connection,
    /// runs the menu state machine, routes server messages and draws the UI. Nothing needs to be set up in
    /// a scene, which keeps the project easy to build for every platform.
    /// </summary>
    public sealed class GameClient : MonoBehaviour
    {
        public static GameClient Instance { get; private set; }

        public ClientSettings Settings;
        public readonly NetClient Net = new NetClient();
        public readonly InputMapper InputMap = new InputMapper();
        public WorldView View;
        public Camera Cam;

        public ClientScreen Screen = ClientScreen.Connect;
        public string Status = "";
        public bool StatusIsError;
        public string ServerName = "", Motd = "";
        public bool RegistrationOpen = true;
        public string Username = "";
        public bool IsAdmin;
        public List<InstanceSummary> Instances = new List<InstanceSummary>();
        public RosterMsg Roster;
        public int CurrentInstanceId;
        public DiedMsg Death;
        public DialogMsg Dialog;
        public readonly List<ChatLine> Chat = new List<ChatLine>();
        /// <summary>Chat lines ever added (the list drops its oldest), so a scrolled-back chat can hold its place.</summary>
        public int ChatTotal;
        public readonly List<ChatLine> Notices = new List<ChatLine>();
        public bool ShowDebug;
        public bool ShowHelp;
        public bool ShowMenu;

        MenuUI _menu;
        HudUI _hud;
        float _startTime;
        float _worldEnteredAt = -1f;
        bool _commandsSent;
        int _shotsTaken;
        bool _menuShotTaken;
        float _nextShot;
        bool _triedLogin;
        AutoPilot _pilot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("HotW Client");
            DontDestroyOnLoad(go);
            go.AddComponent<GameClient>();
        }

        void Awake()
        {
            Instance = this;
            Application.runInBackground = true;
            Application.targetFrameRate = 120;
            Settings = ClientSettings.Load();
            ShowDebug = Settings.ShowDebug;
            Username = Settings.Username;
            Cam = Camera.main;
            if (Cam == null)
            {
                GameObject cg = new GameObject("HotW Camera");
                DontDestroyOnLoad(cg);
                Cam = cg.AddComponent<Camera>();
                cg.tag = "MainCamera";
            }
            Cam.orthographic = true;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.05f, 0.05f, 0.06f);
            HotWMaterials.Init();
            _menu = new MenuUI(this);
            _hud = new HudUI(this);
            Net.Disconnected += OnDisconnected;
            Net.ConnectedEvent += OnConnected;
            _startTime = Time.realtimeSinceStartup;
            if (Settings.AutoLogin) Connect();
        }

        // ------------------------------------------------------------------ connection

        public void Connect()
        {
            Settings.Save();
            SetStatus("Connecting to " + Settings.Host + ":" + Settings.Port + "...", false);
            Screen = ClientScreen.Connecting;
            Net.Connect(Settings);
        }

        void OnConnected()
        {
            HelloMsg h = new HelloMsg();
            h.ProtocolVersion = Protocol.Version;
            h.ClientVersion = Protocol.GameVersion;
            h.Platform = PlatformId();
            Net.Send(h);
        }

        void OnDisconnected(string reason)
        {
            LeaveWorldView();
            Screen = ClientScreen.Connect;
            Dialog = null;
            SetStatus(reason, true);
        }

        public void Disconnect()
        {
            Net.Close();
            LeaveWorldView();
            Screen = ClientScreen.Connect;
            SetStatus("Disconnected.", false);
        }

        static byte PlatformId()
        {
            switch (Application.platform)
            {
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.WindowsEditor: return ClientPlatform.Windows;
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.OSXEditor: return ClientPlatform.Mac;
                case RuntimePlatform.LinuxPlayer: return ClientPlatform.Linux;
                case RuntimePlatform.Android: return ClientPlatform.Android;
                case RuntimePlatform.IPhonePlayer: return ClientPlatform.IOS;
                case RuntimePlatform.WebGLPlayer: return ClientPlatform.WebGL;
                case RuntimePlatform.XBOX360: return ClientPlatform.Xbox360;
                case RuntimePlatform.PS3: return ClientPlatform.PS3;
                default: return ClientPlatform.Unknown;
            }
        }

        public void SetStatus(string text, bool error)
        {
            Status = text ?? "";
            StatusIsError = error;
        }

        public void Send(Message m)
        {
            Net.Send(m);
        }

        // ------------------------------------------------------------------ menu actions

        public void Login(string user, string pass, bool register)
        {
            Username = user;
            Settings.Username = user;
            Settings.Save();
            SetStatus(register ? "Creating account..." : "Logging in...", false);
            if (register)
            {
                RegisterMsg r = new RegisterMsg();
                r.Username = user;
                r.Password = pass;
                Send(r);
            }
            else
            {
                LoginMsg l = new LoginMsg();
                l.Username = user;
                l.Password = pass;
                Send(l);
            }
        }

        public void JoinInstance(int id)
        {
            CurrentInstanceId = id;
            JoinInstanceMsg j = new JoinInstanceMsg();
            j.InstanceId = id;
            Send(j);
            SetStatus("", false);
        }

        public void RefreshInstances()
        {
            Send(new ListInstancesMsg());
        }

        /// <summary>Creates the active faction's character. Characters are always named after the account.</summary>
        public void CreateCharacter()
        {
            Send(new CreateCharacterMsg());
        }

        public void EnterWorld()
        {
            SetStatus("Entering the world...", false);
            Send(new EnterWorldMsg());
        }

        public void Transfer(int from, int to)
        {
            TransferCharacterMsg t = new TransferCharacterMsg();
            t.FromInstanceId = from;
            t.ToInstanceId = to;
            Send(t);
        }

        public void LeaveWorld()
        {
            ShowMenu = false;
            Send(new LeaveWorldMsg());
        }

        public void Logout()
        {
            ShowMenu = false;
            Send(new LogoutMsg());
            LeaveWorldView();
            Screen = ClientScreen.Login;
            SetStatus("Logged out.", false);
        }

        public void SendChat(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (Fog.IsCommand(text))
            {
                // A setting of this computer's own: it never goes to the server.
                AddChat(Fog.Command(text), new Color(1f, 0.9f, 0.55f));
                return;
            }
            ChatSendMsg c = new ChatSendMsg();
            c.Text = text.Length > Protocol.MaxChatLength ? text.Substring(0, Protocol.MaxChatLength) : text;
            Send(c);
        }

        public void ChooseDialog(int option)
        {
            if (Dialog == null) return;
            DialogChoiceMsg d = new DialogChoiceMsg();
            d.NpcId = Dialog.NpcId;
            d.Option = (byte)option;
            Send(d);
        }

        public void MoveItem(int from, int to)
        {
            InventoryMoveMsg m = new InventoryMoveMsg();
            m.From = (byte)from;
            m.To = (byte)to;
            Send(m);
        }

        void LeaveWorldView()
        {
            if (View != null)
            {
                View.Dispose();
                View = null;
            }
            Dialog = null;
            ShowMenu = false;
            InputMap.KeyboardCaptured = false;
            HotWMaterials.ResetLight();
            if (Cam != null)
            {
                Cam.rect = new Rect(0f, 0f, 1f, 1f);
                Cam.backgroundColor = new Color(0.05f, 0.05f, 0.06f);
            }
        }

        /// <summary>How much chat history is kept for scrolling back.</summary>
        public const int MaxChatLines = 200;

        public void AddChat(string text, Color color)
        {
            ChatLine l = new ChatLine();
            l.Text = text;
            l.Color = color;
            l.Time = Time.time;
            Chat.Add(l);
            ChatTotal++;
            if (Chat.Count > MaxChatLines) Chat.RemoveAt(0);
        }

        public void AddNotice(string text, Color color)
        {
            ChatLine l = new ChatLine();
            l.Text = text;
            l.Color = color;
            l.Time = Time.time;
            Notices.Add(l);
            if (Notices.Count > 6) Notices.RemoveAt(0);
            AddChat(text, color);
        }

        // ------------------------------------------------------------------ messages

        void Route(Message m)
        {
            switch (m.Type)
            {
                case S2C.HelloAck:
                {
                    HelloAckMsg h = (HelloAckMsg)m;
                    ServerName = h.ServerName ?? "";
                    Motd = h.Motd ?? "";
                    RegistrationOpen = h.RegistrationOpen;
                    if (!h.Ok)
                    {
                        SetStatus(h.Text, true);
                        Screen = ClientScreen.Connect;
                        return;
                    }
                    Screen = ClientScreen.Login;
                    SetStatus("Connected to " + ServerName + ".", false);
                    if (Settings.AutoLogin && !string.IsNullOrEmpty(Settings.Username) && !string.IsNullOrEmpty(Settings.Password))
                        Login(Settings.Username, Settings.Password, RegistrationOpen);
                    return;
                }
                case S2C.AuthResult:
                {
                    AuthResultMsg a = (AuthResultMsg)m;
                    if (a.Ok)
                    {
                        Username = a.Username;
                        IsAdmin = a.IsAdmin;
                        Screen = ClientScreen.Instances;
                        SetStatus(a.Text, false);
                    }
                    else
                    {
                        SetStatus(a.Text, true);
                        // Automated runs register first and fall back to logging in.
                        if (Settings.AutoLogin && !_triedLogin && a.Text != null && a.Text.Contains("taken"))
                        {
                            _triedLogin = true;
                            Login(Settings.Username, Settings.Password, false);
                        }
                    }
                    return;
                }
                case S2C.InstanceList:
                    Instances = ((InstanceListMsg)m).Instances;
                    if (View != null || Screen == ClientScreen.World) LeaveWorldView();
                    if (Screen != ClientScreen.Roster || View == null) Screen = ClientScreen.Instances;
                    if (Settings.AutoLogin && Instances.Count > 0 && CurrentInstanceId == 0)
                    {
                        int pick = Instances[0].Id;
                        for (int i = 0; i < Instances.Count; i++)
                            if (Instances[i].Id == Settings.AutoInstance) pick = Instances[i].Id;
                        JoinInstance(pick);
                    }
                    return;
                case S2C.Roster:
                {
                    Roster = (RosterMsg)m;
                    CurrentInstanceId = Roster.InstanceId;
                    if (View != null) LeaveWorldView();
                    Screen = ClientScreen.Roster;
                    if (!string.IsNullOrEmpty(Roster.Text)) SetStatus(Roster.Text, false);
                    Debug.Log("HotW: roster for instance " + Roster.InstanceId + ", needs create: " + Roster.NeedsCreate);
                    if (Roster.NeedsCreate && Settings.AutoCreate)
                        CreateCharacter();
                    else if (!Roster.NeedsCreate && (Settings.AutoPlay || Settings.AutoCreate))
                        EnterWorld();
                    return;
                }
                case S2C.Error:
                {
                    string text = ((ErrorMsg)m).Text;
                    if (View != null) AddNotice(text, new Color(1f, 0.45f, 0.4f));
                    else SetStatus(text, true);
                    return;
                }
                case S2C.WorldInit:
                    LeaveWorldView();
                    View = new WorldView((WorldInitMsg)m, Net, InputMap, Cam, Settings);
                    if (Settings.AutoPlay) _pilot = new AutoPilot(View);
                    View.InputOverride = _pilot != null ? new Action<InputState>(_pilot.Apply) : null;
                    Screen = ClientScreen.World;
                    SetStatus("", false);
                    Death = null;
                    _worldEnteredAt = Time.realtimeSinceStartup;
                    return;
                case S2C.Chat:
                {
                    ChatMsg c = (ChatMsg)m;
                    Color col = c.Channel == ChatChannel.System ? new Color(1f, 0.9f, 0.55f)
                        : c.Channel == ChatChannel.Whisper ? new Color(0.9f, 0.6f, 1f)
                        : c.Channel == ChatChannel.Faction ? new Color(0.6f, 1f, 0.7f) : Color.white;
                    string who = string.IsNullOrEmpty(c.Sender) ? "" : (c.Channel == ChatChannel.Faction ? "[Faction] " : "") + c.Sender + ": ";
                    AddChat(who + c.Text, col);
                    return;
                }
                case S2C.Notice:
                {
                    NoticeMsg n = (NoticeMsg)m;
                    Color col;
                    switch (n.Kind)
                    {
                        case NoticeKind.Warning: col = new Color(1f, 0.75f, 0.35f); break;
                        case NoticeKind.Error: col = new Color(1f, 0.4f, 0.35f); break;
                        case NoticeKind.Achievement: col = new Color(1f, 0.9f, 0.35f); break;
                        case NoticeKind.Broadcast: col = new Color(0.6f, 0.85f, 1f); break;
                        default: col = new Color(0.9f, 0.9f, 0.9f); break;
                    }
                    if (View != null) AddNotice(n.Text, col);
                    else SetStatus(n.Text, n.Kind == NoticeKind.Error);
                    return;
                }
                case S2C.Died:
                    Death = (DiedMsg)m;
                    LeaveWorldView();
                    Screen = ClientScreen.Dead;
                    if (Settings.AutoPlay) JoinInstance(CurrentInstanceId);
                    return;
                case S2C.Dialog:
                {
                    DialogMsg d = (DialogMsg)m;
                    Dialog = d.Options.Count == 0 && string.IsNullOrEmpty(d.Text) ? null : d;
                    return;
                }
                case S2C.Kicked:
                    SetStatus(((KickedMsg)m).Reason, true);
                    LeaveWorldView();
                    Screen = ClientScreen.Connect;
                    return;
            }
            if (View != null) View.Handle(m);
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            Net.Poll();
            for (int i = 0; i < Net.Inbox.Count; i++)
            {
                try
                {
                    Route(Net.Inbox[i]);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }

            if (View != null)
            {
                HandleWorldKeys();
                View.InputEnabled = !ShowMenu && Dialog == null;
                InputMap.PointerOverUi = _hud.PointerOverUi();
                InputMap.PointerOverChat = _hud.PointerOverChat();
                InputMap.KeyboardCaptured = _hud.ChatOpen;
                Cam.rect = new Rect(0f, _hud.PanelFraction, 1f, 1f - _hud.PanelFraction);
                View.Update(Time.deltaTime);
                if (_pilot != null) _pilot.Update(Time.deltaTime);
            }
            else if (Input.GetKeyDown(KeyCode.F3))
            {
                ShowDebug = !ShowDebug;
            }
            Automation();
        }

        void HandleWorldKeys()
        {
            if (_hud.ChatOpen) return;
            if (Input.GetKeyDown(KeyCode.F3)) ShowDebug = !ShowDebug;
            if (Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.F1)) ShowHelp = !ShowHelp;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7))
            {
                if (Dialog != null) Dialog = null;
                else if (View.BuildSlot > 0) View.BuildSlot = 0;
                else if (ShowHelp) ShowHelp = false;
                else ShowMenu = !ShowMenu;
            }
            if (ShowMenu || Dialog != null) return;
            // Number keys use the n-th open bag or belt slot.
            for (int i = 1; i <= 9; i++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha0 + i)) continue;
                int slot = View.World.Inventory != null ? InventoryLayout.NthOpenItemSlot(View.World.Inventory.Slots, i - 1) : -1;
                if (slot >= 0) View.UseSlot(slot);
            }
        }

        void LateUpdate()
        {
            if (View != null) View.LateUpdate();
            Net.Flush();
        }

        void Automation()
        {
            float t = Time.realtimeSinceStartup - _startTime;
            if (View != null && _worldEnteredAt >= 0f)
            {
                float inWorld = Time.realtimeSinceStartup - _worldEnteredAt;
                if (!_commandsSent && inWorld > 2f && !string.IsNullOrEmpty(Settings.AutoCommand))
                {
                    _commandsSent = true;
                    foreach (string cmd in Settings.AutoCommand.Split(';'))
                        if (cmd.Trim().Length > 0) SendChat(cmd.Trim());
                }
                if (!string.IsNullOrEmpty(Settings.ScreenshotPath) && _shotsTaken < Settings.ScreenshotCount)
                {
                    if (_shotsTaken == 0 && inWorld >= Settings.ScreenshotAt) _nextShot = Time.realtimeSinceStartup;
                    if (inWorld >= Settings.ScreenshotAt && Time.realtimeSinceStartup >= _nextShot)
                    {
                        string path = Settings.ScreenshotPath;
                        if (Settings.ScreenshotCount > 1)
                            path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),
                                Path.GetFileNameWithoutExtension(path) + "_" + _shotsTaken + Path.GetExtension(path));
                        Application.CaptureScreenshot(path);
                        Debug.Log("HotW: screenshot " + path);
                        _shotsTaken++;
                        _nextShot = Time.realtimeSinceStartup + Settings.ScreenshotEvery;
                    }
                }
            }
            else if (!_menuShotTaken && _shotsTaken == 0 && !string.IsNullOrEmpty(Settings.ScreenshotPath)
                && Settings.QuitAfter > 0f && t > Settings.QuitAfter - 2f)
            {
                // Never reached the world: capture whatever menu we are stuck on, to show why.
                _menuShotTaken = true;
                string path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Settings.ScreenshotPath)),
                    Path.GetFileNameWithoutExtension(Settings.ScreenshotPath) + "_menu.png");
                Application.CaptureScreenshot(path);
                Debug.Log("HotW: screenshot " + path + " (screen " + Screen + ", status: " + Status + ")");
            }
            if (Settings.QuitAfter > 0f && t > Settings.QuitAfter)
            {
                Settings.QuitAfter = 0f;
                Debug.Log("HotW: quitting after " + t.ToString("0.0") + " s (screen " + Screen + ")");
                Net.Close();
                Application.Quit();
            }
        }

        void OnGUI()
        {
            UI.Begin(Settings.UiScale);
            if (View != null && Screen == ClientScreen.World) _hud.Draw();
            else _menu.Draw();
            if (ShowDebug) _hud.DrawDebug();
            DrawBuildLabel();
        }

        static GUIStyle _buildStyle;

        /// <summary>The build number, always in the top left corner.</summary>
        void DrawBuildLabel()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_buildStyle == null)
            {
                _buildStyle = new GUIStyle(UI.LabelSmall);
                _buildStyle.wordWrap = false;
                _buildStyle.alignment = TextAnchor.UpperLeft;
                _buildStyle.fontStyle = FontStyle.Bold;
            }
            UI.ShadowLabel(new Rect(8, 4, 200, 18), BuildInfo.Label, new Color(1f, 0.92f, 0.7f, 0.9f), _buildStyle);
        }

        void OnApplicationQuit()
        {
            Net.Close();
        }
    }
}
