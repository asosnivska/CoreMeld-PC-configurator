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
    private readonly Lock _sync = new();

    public LogFile(string path, long maxBytes = DefaultMaxBytes)
    {
        _path = path;
        _maxBytes = maxBytes;
    }

    public void Append(LogEntry entry)
    {
        lock (_sync)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.AppendAllText(_path, JsonSerializer.Serialize(entry) + "\n", Encoding.UTF8);

            if (new FileInfo(_path).Length > _maxBytes)
                DropOldest();
        }
    }

    public IReadOnlyList<LogEntry> Read(int count)
    {
        lock (_sync)
        {
            return ReadAll().Take(count).ToList();
        }
    }

    public void Remove(IReadOnlyCollection<Guid> ids)
    {
        lock (_sync)
        {
            Rewrite(ReadAll().Where(e => !ids.Contains(e.Id)).Select(e => JsonSerializer.Serialize(e)));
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
