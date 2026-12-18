using System.Collections.Concurrent;
using System.Text.Json;
using HotW.Server.Core;

namespace HotW.Server.Data;

/// <summary>
/// JSON file storage. Serialization happens on the game thread (consistent snapshot); disk writes happen
/// on a background thread and are atomic (write to .tmp, then rename).
/// </summary>
public sealed class DataStore : IDisposable
{
    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    readonly BlockingCollection<(string Path, string Content)> _queue = new();
    readonly Thread _writer;

    public string Root { get; }
    public string AccountsDir { get; }
    public string InstancesDir { get; }

    public DataStore(string root)
    {
        Root = Path.GetFullPath(root);
        AccountsDir = Path.Combine(Root, "accounts");
        InstancesDir = Path.Combine(Root, "instances");
        Directory.CreateDirectory(AccountsDir);
        Directory.CreateDirectory(InstancesDir);
        _writer = new Thread(WriterLoop) { IsBackground = true, Name = "DataStore writer" };
        _writer.Start();
    }

    public string AccountPath(string username) => Path.Combine(AccountsDir, username.ToLowerInvariant() + ".json");
    public string InstancePath(int id) => Path.Combine(InstancesDir, $"instance-{id}.json");

    public T Read<T>(string path) where T : class
    {
        if (!File.Exists(path)) return null;
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json);
    }

    public void Save<T>(string path, T value)
    {
        string content = JsonSerializer.Serialize(value, Json);
        _queue.Add((path, content));
    }

    void WriterLoop()
    {
        foreach ((string path, string content) in _queue.GetConsumingEnumerable())
        {
            try
            {
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, content);
                File.Move(tmp, path, overwrite: true);
            }
            catch (Exception e)
            {
                Log.Error($"Failed to write {path}: {e.Message}");
            }
        }
    }

    /// <summary>Blocks until every queued write has hit the disk.</summary>
    public void Dispose()
    {
        _queue.CompleteAdding();
        _writer.Join(TimeSpan.FromSeconds(30));
    }
}
