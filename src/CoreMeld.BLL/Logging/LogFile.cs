using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CoreMeld.Domain.Models;

namespace CoreMeld.BLL.Logging;

/// <summary>
/// Local queue of log entries, one JSON object per line. Entries stay here until the
/// database accepts them. When the file grows over the limit the oldest ones are dropped.
/// </summary>
public class LogFile
{
    public const long DefaultMaxBytes = 5 * 1024 * 1024;

    private readonly string _path;
    private readonly long _maxBytes;
    private readonly Mutex _mutex;

    public LogFile(string path, long maxBytes = DefaultMaxBytes)
    {
        _path = path;
        _maxBytes = maxBytes;

        // Named by the file path: all copies of the application share one lock.
        var key = Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant());
        _mutex = new Mutex(false, "CoreMeld.Log." + Convert.ToHexString(SHA256.HashData(key)));
    }

    public void Append(LogEntry entry) => Locked(() =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        File.AppendAllText(_path, JsonSerializer.Serialize(entry) + "\n", Encoding.UTF8);

        if (new FileInfo(_path).Length > _maxBytes)
            DropOldest();
        return true;
    });

    public IReadOnlyList<LogEntry> Read(int count) => Locked(() => ReadAll().Take(count).ToList());

    public void Remove(IReadOnlyCollection<Guid> ids) => Locked(() =>
    {
        Rewrite(ReadAll().Where(e => !ids.Contains(e.Id)).Select(e => JsonSerializer.Serialize(e)));
        return true;
    });

    private T Locked<T>(Func<T> action)
    {
        try
        {
            _mutex.WaitOne();
        }
        catch (AbandonedMutexException)
        {
            // Another copy was closed while writing: the lock is ours now.
        }

        try
        {
            return action();
        }
        finally
        {
            _mutex.ReleaseMutex();
        }
    }

    private IEnumerable<LogEntry> ReadAll()
    {
        if (!File.Exists(_path))
            yield break;

        foreach (var line in File.ReadAllLines(_path, Encoding.UTF8))
        {
            LogEntry? entry;
            try
            {
                entry = JsonSerializer.Deserialize<LogEntry>(line);
            }
            catch (JsonException)
            {
                continue; // a line cut off by a crash or power loss
            }

            if (entry?.Message is not null)
                yield return entry;
        }
    }

    // Frees a fifth of the limit at once, so the file is not rewritten on every append.
    private void DropOldest()
    {
        var kept = new Stack<string>();
        long size = 0;
        var lines = File.ReadAllLines(_path, Encoding.UTF8);

        for (var i = lines.Length - 1; i >= 0; i--)
        {
            size += Encoding.UTF8.GetByteCount(lines[i]) + 1;
            if (size > _maxBytes * 4 / 5)
                break;
            kept.Push(lines[i]);
        }

        Rewrite(kept);
    }

    private void Rewrite(IEnumerable<string> lines)
    {
        var temp = _path + ".tmp";
        File.WriteAllText(temp, string.Concat(lines.Select(l => l + "\n")), Encoding.UTF8);
        File.Move(temp, _path, overwrite: true);
    }
}
