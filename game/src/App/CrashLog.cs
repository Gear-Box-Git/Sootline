using Godot;
namespace Sootline.Game;

/// <summary>
/// The engine keeps user://logs/sootline.log and flushes it after every line (see project.godot), so it survives a crash. This adds the one thing the engine
/// never sees: an exception on a thread of our own, which ends the process at once.
/// </summary>
public static class CrashLog
{
    static bool _on;
    /// <summary>The folder a player is asked to look in.</summary>
    public static string Folder => ProjectSettings.GlobalizePath("user://logs");
    public static void Watch()
    {
        if (_on) return; _on = true; string file = Path.Combine(Folder, "crash.txt"), version = Version;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { try { Directory.CreateDirectory(Path.GetDirectoryName(file)!); File.AppendAllText(file, $"{DateTime.UtcNow:u} Sootline {version}\n{e.ExceptionObject}\n\n"); } catch { } };
        TaskScheduler.UnobservedTaskException += (_, e) => { GD.PushError($"A background task failed: {e.Exception}"); e.SetObserved(); };
        GD.Print($"Sootline {version}, {OS.GetName()} {OS.GetVersion()}, {RenderingServer.GetVideoAdapterName()}, {RenderingServer.GetCurrentRenderingDriverName()}");
    }
    public static string Version => ProjectSettings.GetSetting("application/config/version").AsString();
}
