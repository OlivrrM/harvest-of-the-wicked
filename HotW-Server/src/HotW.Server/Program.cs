using System.Runtime.InteropServices;
using HotW.Server.Core;
using HotW.Server.Data;
using HotW.Server.Game;
using HotW.Server.Net;
using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server;

public static class Program
{
    [DllImport("winmm.dll")]
    static extern uint timeBeginPeriod(uint period);

    [DllImport("winmm.dll")]
    static extern uint timeEndPeriod(uint period);

    [StructLayout(LayoutKind.Sequential)]
    struct PowerThrottlingState
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetProcessInformation(IntPtr process, int infoClass, ref PowerThrottlingState info, uint size);

    [DllImport("kernel32.dll")]
    static extern IntPtr GetCurrentProcess();

    /// <summary>
    /// Windows throttles processes without a visible window (slower cores, coarse timers). A game server
    /// needs steady ticks, so opt out of both kinds of throttling and run at above-normal priority.
    /// </summary>
    static void TuneWindowsScheduling()
    {
        try
        {
            const int ProcessPowerThrottling = 4;
            const uint ExecutionSpeed = 0x1, IgnoreTimerResolution = 0x4;
            PowerThrottlingState state = new() { Version = 1, ControlMask = ExecutionSpeed | IgnoreTimerResolution, StateMask = 0 };
            SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottling, ref state, (uint)Marshal.SizeOf<PowerThrottlingState>());
            System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.AboveNormal;
            Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;
        }
        catch (Exception e)
        {
            Log.Warn("Could not adjust process scheduling: " + e.Message);
        }
    }

    public static int Main(string[] args)
    {
        string configPath = "server.json";
        string renderMap = null;
        uint renderSeed = 0;
        bool headless = false;
        double stopAfter = 0;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--config" when i + 1 < args.Length: configPath = args[++i]; break;
                case "--render-map" when i + 1 < args.Length: renderMap = args[++i]; break;
                case "--seed" when i + 1 < args.Length: renderSeed = uint.Parse(args[++i]); break;
                case "--stop-after" when i + 1 < args.Length: stopAfter = double.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
                case "--headless": headless = true; break;
                case "--debug": Log.DebugEnabled = true; break;
                case "--help":
                case "-h":
                    Console.WriteLine("HotW.Server [--config server.json] [--debug] [--headless] [--stop-after seconds]");
                    Console.WriteLine("            [--render-map out.png [--seed N]]   draw a generated world and exit");
                    return 0;
            }
        }

        if (renderMap != null)
        {
            uint seed = renderSeed != 0 ? renderSeed : 12345;
            WorldLayout layout = WorldGenerator.Generate(seed, 512, out TileMap map);
            MapRenderer.Write(renderMap, map, layout);
            Console.WriteLine($"Rendered seed {seed} to {Path.GetFullPath(renderMap)} ({layout.Buildings.Count} buildings, {layout.Spawns.Count} spawns)");
            return 0;
        }

        ServerConfig cfg;
        try
        {
            cfg = ServerConfig.LoadOrCreate(configPath);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Could not read {configPath}: {e.Message}");
            return 1;
        }
        Log.Init(cfg.LogDirectory);
        Log.Info($"Harvest of the Wicked server {Protocol.GameVersion}, {BuildInfo.Label} (protocol {Protocol.Version}) starting");
        bool windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        if (windows)
        {
            timeBeginPeriod(1);
            TuneWindowsScheduling();
        }

        using CancellationTokenSource cts = new();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            Log.Info("Shutting down (Ctrl+C)...");
            cts.Cancel();
        };

        DataStore store = new(cfg.DataDirectory);
        int exit = 0;
        try
        {
            AccountService accounts = new(store, cfg);
            accounts.LoadAll();
            GameServer server = new(cfg, store, accounts);
            server.LoadInstances();
            NetServer net = new(cfg, server);
            net.Start(cts.Token);

            if (!headless && !Console.IsInputRedirected)
            {
                Thread input = new(() =>
                {
                    while (!cts.IsCancellationRequested)
                    {
                        string line;
                        try { line = Console.ReadLine(); }
                        catch { break; }
                        if (line == null) break;
                        line = line.Trim();
                        if (line.Length == 0) continue;
                        if (line is "stop" or "quit" or "exit")
                        {
                            Log.Info("Shutting down...");
                            cts.Cancel();
                            break;
                        }
                        server.Post(() => server.ExecuteConsole(line));
                    }
                }) { IsBackground = true, Name = "Console" };
                input.Start();
            }
            if (stopAfter > 0)
            {
                // Used by automated smoke tests: shut down cleanly (saving everything) after a fixed time.
                Log.Info($"Will stop automatically after {stopAfter:0} seconds.");
                cts.CancelAfter(TimeSpan.FromSeconds(stopAfter));
            }
            Log.Info("Server ready. Type 'help' for console commands, 'stop' to shut down.");
            server.Run(cts.Token);
            net.Stop();
            server.Shutdown("The server is shutting down.");
            Thread.Sleep(300);
        }
        catch (Exception e)
        {
            Log.Error("Fatal: " + e);
            exit = 1;
        }
        finally
        {
            store.Dispose();
            if (windows) timeEndPeriod(1);
            Log.Info("Goodbye.");
            Log.Close();
        }
        return exit;
    }
}
