using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HotW.Server.Core;

namespace HotW.Server.Data;

public static class PasswordHasher
{
    public static (string Hash, string Salt) Hash(string password, int iterations)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, 32);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public static bool Verify(string password, string hashBase64, string saltBase64, int iterations)
    {
        try
        {
            byte[] salt = Convert.FromBase64String(saltBase64);
            byte[] expected = Convert.FromBase64String(hashBase64);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

/// <summary>Accounts and character names. Only touched from the game thread (hashing runs on the thread pool).</summary>
public sealed partial class AccountService
{
    readonly DataStore _store;
    readonly ServerConfig _cfg;
    readonly Dictionary<string, AccountRecord> _byName = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> _characterNames = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<AccountRecord> _dirty = new();
    int _nextId = 1;

    public AccountService(DataStore store, ServerConfig cfg)
    {
        _store = store;
        _cfg = cfg;
    }

    public int Count => _byName.Count;
    public IEnumerable<AccountRecord> All => _byName.Values;

    public void LoadAll()
    {
        foreach (string file in Directory.GetFiles(_store.AccountsDir, "*.json"))
        {
            try
            {
                AccountRecord a = _store.Read<AccountRecord>(file);
                if (a == null || string.IsNullOrEmpty(a.Username)) continue;
                _byName[a.Username] = a;
                _nextId = Math.Max(_nextId, a.Id + 1);
                foreach (RosterRecord r in a.Rosters.Values)
                    foreach (CharacterRecord c in r.Characters.Values)
                        if (!string.IsNullOrEmpty(c.Name)) _characterNames.Add(c.Name);
            }
            catch (Exception e)
            {
                Log.Error($"Could not load account file {file}: {e.Message}");
            }
        }
        Log.Info($"Loaded {_byName.Count} accounts");
    }

    public AccountRecord Find(string username)
    {
        if (string.IsNullOrEmpty(username)) return null;
        return _byName.TryGetValue(username, out AccountRecord a) ? a : null;
    }

    [GeneratedRegex("^[A-Za-z0-9_]{3,16}$")]
    private static partial Regex UsernameRegex();

    [GeneratedRegex("^[A-Za-z][A-Za-z']{2,15}$")]
    private static partial Regex CharacterNameRegex();

    public static string ValidateUsername(string u)
    {
        if (string.IsNullOrEmpty(u) || !UsernameRegex().IsMatch(u)) return "Usernames must be 3-16 letters, digits or underscores.";
        return null;
    }

    public static string ValidatePassword(string p)
    {
        if (string.IsNullOrEmpty(p) || p.Length < 6) return "Passwords must be at least 6 characters.";
        if (p.Length > 64) return "Passwords must be at most 64 characters.";
        return null;
    }

    public static string ValidateCharacterName(string n)
    {
        if (string.IsNullOrEmpty(n) || !CharacterNameRegex().IsMatch(n)) return "Character names must be 3-16 letters (apostrophes allowed) and start with a letter.";
        return null;
    }

    public bool IsCharacterNameTaken(string name) => _characterNames.Contains(name);
    public void ReserveCharacterName(string name) => _characterNames.Add(name);
    public void ReleaseCharacterName(string name)
    {
        if (!string.IsNullOrEmpty(name)) _characterNames.Remove(name);
    }

    public AccountRecord Create(string username, string hash, string salt, int iterations)
    {
        bool admin = (_cfg.FirstAccountIsAdmin && _byName.Count == 0) ||
                     _cfg.AdminUsernames.Any(n => string.Equals(n, username, StringComparison.OrdinalIgnoreCase));
        AccountRecord a = new()
        {
            Id = _nextId++,
            Username = username,
            PasswordHash = hash,
            Salt = salt,
            Iterations = iterations,
            CreatedUtc = DateTime.UtcNow,
            LastLoginUtc = DateTime.UtcNow,
            IsAdmin = admin
        };
        _byName[username] = a;
        Save(a);
        Log.Info($"Account created: {username}{(admin ? " (admin)" : "")}");
        return a;
    }

    public void MarkDirty(AccountRecord a) => _dirty.Add(a);

    public void Save(AccountRecord a)
    {
        _dirty.Remove(a);
        _store.Save(_store.AccountPath(a.Username), a);
    }

    public void SaveDirty()
    {
        if (_dirty.Count == 0) return;
        foreach (AccountRecord a in _dirty.ToArray()) Save(a);
    }
}
