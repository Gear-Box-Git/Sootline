using Godot;
namespace Sootline.Game;

/// <summary>
/// Small files the player owns: settings and controls. A new file is written beside the old one, flushed to the disk and then renamed, and the last good one stays
/// as .bak. So a crash or a power cut at any point leaves one whole file.
/// </summary>
public static class UserFile
{
    static string P(string path) => ProjectSettings.GlobalizePath(path);
    /// <summary>Files another program held when they were read. They are whole, only out of reach, so nothing writes over them in this run.</summary>
    static readonly HashSet<string> _held = [];
    public static bool Held(string path) => _held.Contains(path);
    static string? Text(string path) { for (int i = 0; ; i++) try { return File.Exists(P(path)) ? File.ReadAllText(P(path)) : null; } catch (IOException) when (i < 5) { Thread.Sleep(40); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.PushWarning($"{path} cannot be read: {e.Message}"); return null; } }
    public static bool Exists(string path) => File.Exists(P(path)) || File.Exists(P(path + ".bak"));
    /// <summary>Hands the newest file that take accepts to it. take returns false, or throws, for a file it cannot use, and must change nothing then. False if a file was there and had to be passed over.</summary>
    public static bool Load(string path, Func<string, bool> take)
    {
        bool clean = true;
        _held.Remove(path); foreach (var p in new[] { path, path + ".bak" }) { if (Text(p) is not { } s) { if (File.Exists(P(p))) { clean = false; if (p == path) _held.Add(path); } continue; } if (Good(s, take)) return clean; clean = false; }
        return clean;
    }
    static bool Good(string s, Func<string, bool> take) { try { return take(s); } catch (Exception e) { GD.PushWarning($"A file could not be used: {e.Message}"); return false; } }
    /// <summary>good tells whether the file already there is worth keeping as the backup.</summary>
    public static bool Save(string path, string text, Func<string, bool> good)
    {
        if (Held(path)) return false;
        try
        {
            string main = P(path), tmp = main + ".tmp"; Directory.CreateDirectory(Path.GetDirectoryName(main)!);
            using (var f = new FileStream(tmp, FileMode.Create, System.IO.FileAccess.Write, FileShare.None)) { f.Write(System.Text.Encoding.UTF8.GetBytes(text)); f.Flush(true); }
            // Only a good file earns the backup place, or one bad file would push the last good one out.
            if (Text(path) is { } old) File.Move(main, main + (Good(old, good) ? ".bak" : ".damaged"), true);
            File.Move(tmp, main, true); return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.PushWarning($"{path} not saved: {e.Message}"); return false; }
    }
}
