namespace HotW.Server.Core;

public static class Log
{
    static readonly object Lock = new();
    static StreamWriter _file;
    public static bool DebugEnabled { get; set; }

    public static void Init(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, $"server-{DateTime.Now:yyyyMMdd-HHmmss}.log");
            _file = new StreamWriter(path, append: true) { AutoFlush = true };
        }
        catch (Exception e)
        {
            Console.WriteLine("Could not open log file: " + e.Message);
        }
    }

    public static void Info(string message) => Write("INFO ", message);
    public static void Warn(string message) => Write("WARN ", message);
    public static void Error(string message) => Write("ERROR", message);

    public static void Debug(string message)
    {
        if (DebugEnabled) Write("DEBUG", message);
    }

    static void Write(string level, string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss}] {level} {message}";
        lock (Lock)
        {
            Console.WriteLine(line);
            _file?.WriteLine(line);
        }
    }

    public static void Close()
    {
        lock (Lock)
        {
            _file?.Dispose();
            _file = null;
        }
    }
}
