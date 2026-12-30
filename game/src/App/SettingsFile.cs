using System.Text.Json;
using Godot;
namespace Sootline.Game;

/// <summary>
/// Keeps Settings in user://settings.json. UserFile writes it so that a crash cannot lose it.
/// A missing or odd value falls back to its default, so an old or edited file never stops the game.
/// </summary>
public static class SettingsFile
{
    const string Path = "user://settings.json";
    /// <summary>False until the first-run questions were answered.</summary>
    public static bool FirstRunDone; public static int Slot = 1; public static string QuickCourse = "stacks1";
    /// <summary>The player has been told once that this machine draws the simple picture.</summary>
    public static bool ToldSimple;
    /// <summary>Who we are when playing with others, and what we last played as host.</summary>
    public static string NetName = "Driver", NetPilot = "seven", NetPaint = ""; static string _road = "stacks1"; static int _class, _mode, _laps; static bool _turns = true;
    public static Net.RoomRules NetRules() => new() { Course = _road, Class = (Core.SpeedClass)_class, Mode = (Core.RaceMode)_mode, Laps = _laps, InTurn = _turns, Level = (Core.Difficulty)Settings.Difficulty };
    public static void Keep(Net.RoomRules r) { if ((_road, _class, _mode, _laps, _turns) == (r.Course, (int)r.Class, (int)r.Mode, r.Laps, r.InTurn)) return; (_road, _class, _mode, _laps, _turns) = (r.Course, (int)r.Class, (int)r.Mode, r.Laps, r.InTurn); Save(); }
    /// <summary>Set by tests, so a run never touches the player's own file.</summary>
    public static bool ReadOnly;
    sealed class Dto
    {
        public string NetName { get; set; } = "Driver"; public string NetPilot { get; set; } = "seven"; public string NetPaint { get; set; } = ""; public string NetCourse { get; set; } = "stacks1"; public int NetClass { get; set; } public int NetMode { get; set; } public int NetLaps { get; set; } public bool NetInTurn { get; set; } = true;
        public int Version { get; set; } = 1; public bool FirstRunDone { get; set; } public int Slot { get; set; } = 1;
        public float Master { get; set; } = .9f; public float Music { get; set; } = .75f; public float Sfx { get; set; } = 1; public float Voice { get; set; } = 1; public float TextScale { get; set; } = 1;
        public bool Subtitles { get; set; } = true; public bool ReducedFlash { get; set; } public bool ReducedShake { get; set; } public bool ColourSafe { get; set; } public bool AssistSteer { get; set; } public bool AssistBrake { get; set; } public bool AutoAccelerate { get; set; }
        public float Vibration { get; set; } = 1; public int Quality { get; set; } = 2; public float RenderScale { get; set; } = 1; public bool AutoQuality { get; set; } = true; public bool Measured { get; set; } public bool Fullscreen { get; set; } = true; public bool VSync { get; set; } = true; public int FrameLimit { get; set; } public bool ToldSimple { get; set; } public bool MotionBlur { get; set; } = true; public bool FilmGrain { get; set; } = true; public float Brightness { get; set; } = 1; public int Difficulty { get; set; } = 1;
    }
    /// <summary>Reads the file into Settings. Returns a plain message if the newest file was damaged.</summary>
    public static string? Load()
    {
        bool any = false; if (UserFile.Load(Path, t => { if (Read(t) is not { } d) return false; Take(d); return any = true; })) return null;
        if (UserFile.Held(Path)) { FirstRunDone = true; return "Another program is holding the settings file, so " + (any ? "an older copy is" : "normal settings are") + " used for now. Your own file is left alone, and changes are not kept. Close the other program and start the game again."; }
        return any ? "The settings file was damaged. The last good one is back." : "The settings file was damaged. Settings are back to normal.";
    }
    static Dto? Read(string t) => JsonSerializer.Deserialize<Dto>(t);
    static void Take(Dto d)
    {
        static float C(float v, float lo, float hi, float or) => float.IsFinite(v) ? Math.Clamp(v, lo, hi) : or;
        NetName = Net.Names.Clean(d.NetName); NetPilot = d.NetPilot ?? "seven"; NetPaint = d.NetPaint ?? ""; var net = new Net.RoomRules { Course = d.NetCourse ?? "", Class = (Core.SpeedClass)d.NetClass, Mode = (Core.RaceMode)d.NetMode, Laps = d.NetLaps }.Checked(); (_road, _class, _mode, _laps, _turns) = (net.Course, (int)net.Class, (int)net.Mode, net.Laps, d.NetInTurn);
        FirstRunDone = d.FirstRunDone; Slot = Math.Clamp(d.Slot, 1, 4); Settings.Master = C(d.Master, 0, 1, .9f); Settings.Music = C(d.Music, 0, 1, .75f); Settings.Sfx = C(d.Sfx, 0, 1, 1); Settings.Voice = C(d.Voice, 0, 1, 1); Settings.TextScale = C(d.TextScale, 1, 1.5f, 1);
        Settings.Subtitles = d.Subtitles; Settings.ReducedFlash = d.ReducedFlash; Settings.ReducedShake = d.ReducedShake; Settings.ColourSafe = d.ColourSafe; Settings.AssistSteer = d.AssistSteer; Settings.AssistBrake = d.AssistBrake; Settings.AutoAccelerate = d.AutoAccelerate;
        Settings.Vibration = C(d.Vibration, 0, 1, 1); Settings.Quality = Math.Clamp(d.Quality, 0, 2); Settings.RenderScale = C(d.RenderScale, .5f, 1, 1); Settings.AutoQuality = d.AutoQuality; Settings.Measured = d.Measured; Settings.Fullscreen = d.Fullscreen; Settings.VSync = d.VSync; Settings.FrameLimit = Settings.FrameLimits.Contains(d.FrameLimit) ? d.FrameLimit : 0; ToldSimple = d.ToldSimple; Settings.MotionBlur = d.MotionBlur; Settings.FilmGrain = d.FilmGrain; Settings.Brightness = C(d.Brightness, .7f, 1.4f, 1); Settings.Difficulty = Math.Clamp(d.Difficulty, 0, Enum.GetValues<Core.Difficulty>().Length - 1);
    }
    public static bool Save()
    {
        if (ReadOnly) return true;
        var d = new Dto { NetName = NetName, NetPilot = NetPilot, NetPaint = NetPaint, NetCourse = _road, NetClass = _class, NetMode = _mode, NetLaps = _laps, NetInTurn = _turns, FirstRunDone = FirstRunDone, Slot = Slot, Master = Settings.Master, Music = Settings.Music, Sfx = Settings.Sfx, Voice = Settings.Voice, TextScale = Settings.TextScale, Subtitles = Settings.Subtitles, ReducedFlash = Settings.ReducedFlash, ReducedShake = Settings.ReducedShake, ColourSafe = Settings.ColourSafe, AssistSteer = Settings.AssistSteer, AssistBrake = Settings.AssistBrake, AutoAccelerate = Settings.AutoAccelerate, Vibration = Settings.Vibration, Quality = Settings.Quality, RenderScale = Settings.RenderScale, AutoQuality = Settings.AutoQuality, Measured = Settings.Measured, Fullscreen = Settings.Fullscreen, VSync = Settings.VSync, FrameLimit = Settings.FrameLimit, ToldSimple = ToldSimple, MotionBlur = Settings.MotionBlur, FilmGrain = Settings.FilmGrain, Brightness = Settings.Brightness, Difficulty = Settings.Difficulty };
        return UserFile.Save(Path, JsonSerializer.Serialize(d, Json), t => Read(t) != null);
    }
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>Settings that belong to the window or the engine. The rest is read live by whoever needs it.</summary>
    public static void Apply(Window w, bool window = true)
    {
        if (DisplayServer.GetName() == "headless") return;
        Engine.MaxFps = Settings.FrameLimit;
        DisplayServer.WindowSetVsyncMode(Settings.VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        if (window) { var want = Settings.Fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed; if (w.Mode != want) { w.Mode = want; if (want == Window.ModeEnum.Windowed) { var s = DisplayServer.ScreenGetUsableRect(w.CurrentScreen); var z = new Vector2I(Math.Min(1600, s.Size.X * 4 / 5), Math.Min(900, s.Size.Y * 4 / 5)); w.Size = z; w.Position = s.Position + (s.Size - z) / 2; } } }
        BrightView.Ensure(w);
    }
}

/// <summary>Brightness for the whole picture. Costs nothing at the normal setting.</summary>
public partial class BrightView : CanvasLayer
{
    static BrightView? _one; ColorRect _r = null!; ShaderMaterial _m = null!;
    public static void Ensure(Window w) { if (_one != null && IsInstanceValid(_one)) return; _one = new BrightView { Layer = 120, Name = "Brightness", ProcessMode = ProcessModeEnum.Always }; w.CallDeferred(Node.MethodName.AddChild, _one); }
    public override void _Ready()
    {
        _m = new ShaderMaterial { Shader = new Shader { Code = "shader_type canvas_item; uniform sampler2D s : hint_screen_texture, filter_nearest; uniform float g = 1.0; void fragment() { COLOR = vec4(pow(texture(s, SCREEN_UV).rgb, vec3(1.0 / g)), 1.0); }" } };
        _r = new ColorRect { Material = _m, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false }; _r.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); AddChild(_r);
    }
    public override void _Process(double delta) { bool on = Math.Abs(Settings.Brightness - 1) > .01f; _r.Visible = on; if (on) _m.SetShaderParameter("g", Settings.Brightness); }
    public override void _ExitTree() { if (_one == this) _one = null; }
}
