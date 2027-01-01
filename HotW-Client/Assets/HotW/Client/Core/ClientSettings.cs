using System;
using System.Globalization;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Connection, preference and automation settings. Values come from PlayerPrefs (last used server and
    /// username), then from the command line (desktop builds) or the page URL (WebGL builds).
    ///
    /// Command line:  -hotw-host 1.2.3.4 -hotw-port 7777 -hotw-ws -hotw-wss -hotw-user name -hotw-pass secret
    ///                -hotw-autologin -hotw-instance 1 -hotw-autocreate -hotw-autoplay -hotw-cmd "/settime night"
    ///                -hotw-shot shot.png -hotw-shot-at 12 -hotw-shots 3 -hotw-shot-every 4 -hotw-quit-after 30
    ///                -hotw-yaw 45 -hotw-debug
    /// WebGL URL:     index.html?host=play.example.com&port=443&wss=1&path=/game
    /// </summary>
    public sealed class ClientSettings
    {
        public string Host = "127.0.0.1";
        public int Port = Protocol.DefaultTcpPort;
        public bool UseWebSocket;
        public bool SecureWebSocket;
        public string WebSocketPath = "/";
        public string Username = "";
        /// <summary>Only ever set from the command line for automated testing. Never saved.</summary>
        public string Password = "";

        public bool AutoLogin;
        public int AutoInstance;
        public bool AutoCreate;
        public bool AutoPlay;
        public string AutoCommand = "";
        public string ScreenshotPath = "";
        public float ScreenshotAt = 10f;
        public int ScreenshotCount = 1;
        public float ScreenshotEvery = 4f;
        public float QuitAfter;
        public float StartYaw, StartZoom;
        public bool ShowDebug;

        public float Master=1f, Effects=1f, Environment=1f;
        public float UiScale = 1f;
        public float Zoom = 8.5f;

        public static bool IsWebGL
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public static ClientSettings Load()
        {
            ClientSettings s = new ClientSettings();
            s.Host = PlayerPrefs.GetString("hotw.host", s.Host);
            s.Port = PlayerPrefs.GetInt("hotw.port", s.Port);
            s.UseWebSocket = PlayerPrefs.GetInt("hotw.ws", 0) == 1;
            s.Username = PlayerPrefs.GetString("hotw.user", "");
            s.Master=PlayerPrefs.GetFloat("hotw.master",1);
            s.Effects=PlayerPrefs.GetFloat("hotw.effects",1);
            s.Environment=PlayerPrefs.GetFloat("hotw.environment",1);
            s.UiScale = PlayerPrefs.GetFloat("hotw.uiscale", 1f);
            s.Zoom = PlayerPrefs.GetFloat("hotw.zoom", s.Zoom);

            if (IsWebGL)
            {
                // Browsers can only open WebSockets. Default to the server that served the page.
                s.UseWebSocket = true;
                s.ApplyUrl(Application.absoluteURL);
            }
            else
            {
                s.ApplyCommandLine(System.Environment.GetCommandLineArgs());
            }
            return s;
        }

        public void Save()
        {
            if (!IsWebGL)
            {
                PlayerPrefs.SetString("hotw.host", Host);
                PlayerPrefs.SetInt("hotw.port", Port);
                PlayerPrefs.SetInt("hotw.ws", UseWebSocket ? 1 : 0);
            }
            PlayerPrefs.SetString("hotw.user", Username ?? "");
            PlayerPrefs.SetFloat("hotw.master",Master);
            PlayerPrefs.SetFloat("hotw.effects",Effects);
            PlayerPrefs.SetFloat("hotw.environment",Environment);
            PlayerPrefs.SetFloat("hotw.uiscale", UiScale);
            PlayerPrefs.SetFloat("hotw.zoom", Zoom);
            PlayerPrefs.Save();
        }

        void ApplyCommandLine(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string next = i + 1 < args.Length ? args[i + 1] : null;
                switch (a)
                {
                    case "-hotw-host": if (next != null) { Host = next; i++; } break;
                    case "-hotw-port": if (next != null) { Port = ParseInt(next, Port); i++; } break;
                    case "-hotw-ws": UseWebSocket = true; if (Port == Protocol.DefaultTcpPort) Port = Protocol.DefaultWebSocketPort; break;
                    case "-hotw-wss": UseWebSocket = true; SecureWebSocket = true; break;
                    case "-hotw-user": if (next != null) { Username = next; i++; } break;
                    case "-hotw-pass": if (next != null) { Password = next; i++; } break;
                    case "-hotw-autologin": AutoLogin = true; break;
                    case "-hotw-instance": if (next != null) { AutoInstance = ParseInt(next, 0); i++; } break;
                    case "-hotw-autocreate": AutoCreate = true; break;
                    case "-hotw-autoplay": AutoPlay = true; break;
                    case "-hotw-cmd": if (next != null) { AutoCommand = next; i++; } break;
                    case "-hotw-shot": if (next != null) { ScreenshotPath = next; i++; } break;
                    case "-hotw-shot-at": if (next != null) { ScreenshotAt = ParseFloat(next, ScreenshotAt); i++; } break;
                    case "-hotw-shots": if (next != null) { ScreenshotCount = Math.Max(1, ParseInt(next, 1)); i++; } break;
                    case "-hotw-shot-every": if (next != null) { ScreenshotEvery = ParseFloat(next, ScreenshotEvery); i++; } break;
                    case "-hotw-quit-after": if (next != null) { QuitAfter = ParseFloat(next, 0f); i++; } break;
                    case "-hotw-zoom": if (next != null) { StartZoom = ParseFloat(next, 0f); i++; } break;
                    case "-hotw-yaw": if (next != null) { StartYaw = ParseFloat(next, 0f); i++; } break;
                    case "-hotw-debug": ShowDebug = true; break;
                }
            }
        }

        void ApplyUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            Uri uri;
            try
            {
                uri = new Uri(url);
            }
            catch (Exception)
            {
                return;
            }
            if (!string.IsNullOrEmpty(uri.Host)) Host = uri.Host;
            SecureWebSocket = uri.Scheme == "https";
            Port = Protocol.DefaultWebSocketPort;
            string query = uri.Query;
            if (query.StartsWith("?")) query = query.Substring(1);
            foreach (string pair in query.Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0) continue;
                string key = pair.Substring(0, eq);
                string value = Uri.UnescapeDataString(pair.Substring(eq + 1));
                switch (key)
                {
                    case "host": Host = value; break;
                    case "port": Port = ParseInt(value, Port); break;
                    case "wss": SecureWebSocket = value == "1" || value == "true"; break;
                    case "path": WebSocketPath = value.StartsWith("/") ? value : "/" + value; break;
                    case "user": Username = value; break;
                    case "debug": ShowDebug = value == "1"; break;
                }
            }
        }

        public string WebSocketUrl
        {
            get { return (SecureWebSocket ? "wss://" : "ws://") + Host + ":" + Port + WebSocketPath; }
        }

        static int ParseInt(string s, int fallback)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        static float ParseFloat(string s, float fallback)
        {
            float v;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }
}
