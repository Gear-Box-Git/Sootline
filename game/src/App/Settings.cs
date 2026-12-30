namespace Sootline.Game;

/// <summary>Live player preferences. Saved by the front end through SettingsFile. Read these; do not cache them.</summary>
public static class Settings
{
    public static float Master = .9f, Music = .75f, Sfx = 1f, Voice = 1f;
    /// <summary>1 = normal, up to 1.5.</summary>
    public static float TextScale = 1f;
    public static bool Subtitles = true, ReducedFlash, ReducedShake, ColourSafe;
    public static bool AssistSteer, AssistBrake, AutoAccelerate;
    /// <summary>Pad vibration strength, 0 to 1.</summary>
    public static float Vibration = 1f;
    /// <summary>0 low, 1 medium, 2 high.</summary>
    public static int Quality = 2;
    public static float RenderScale = 1f;
    /// <summary>Lets the resolution dip for a while when the picture would slow down. Measured is set once the first launch has picked a quality, or the player has.</summary>
    public static bool AutoQuality = true, Measured;
    public static bool Fullscreen = true, VSync = true, MotionBlur = true, FilmGrain = true;
    /// <summary>Most pictures a second, or 0 for no limit. It matters with VSync off.</summary>
    public static int FrameLimit; public static readonly int[] FrameLimits = [0, 60, 120, 144, 240];
    /// <summary>1 = as made. Below is darker, above is lighter. Applied to the whole picture.</summary>
    public static float Brightness = 1f;
    /// <summary>Season and quick race rivals: 0 easy, 1 normal, 2 hard. Same order as Core's Difficulty.</summary>
    public static int Difficulty = 1;
}
