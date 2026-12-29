using Godot;
namespace Sootline.Game;

/// <summary>The one way out. Settings are kept, sound and pages are let go first, and only then the engine stops, so nothing is cut off half way.</summary>
public static class Leaving
{
    static bool _going;
    public static async void Go(SceneTree tree, int code = 0)
    {
        if (_going) return; _going = true; SettingsFile.Save(); tree.Paused = false;
        foreach (var n in tree.Root.GetChildren()) n.QueueFree();
        // The sound thread lets go of its voices in its own time, so this waits on the clock and not only for frames.
        ulong from = Time.GetTicksMsec(); for (int i = 0; i < 12 || Time.GetTicksMsec() - from < 150; i++) { OS.DelayMsec(5); await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame); }
        GC.Collect(); GC.WaitForPendingFinalizers(); for (int i = 0; i < 4; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (OS.IsStdOutVerbose()) Node.PrintOrphanNodes(); tree.Quit(code);
    }
}
