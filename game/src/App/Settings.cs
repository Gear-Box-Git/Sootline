namespace Sootline.Game;

/// <summary>Live player preferences. Saved by the front end. Read these; do not cache them.</summary>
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
    public static bool Fullscreen = true, VSync = true, MotionBlur = true, FilmGrain = true;
}
