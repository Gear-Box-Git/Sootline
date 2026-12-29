// Written by tools/audio/build.py. Do not edit.
namespace Sootline.Game;
public enum Sfx : byte { Airbrake, AirbrakeOn, AmbCity, AmbSea, AmbStorm, AmbYard, Bump, Burst, Count, Explode, ExplodeFar, FinalLap, Finish, FinishFar, GateMiss, GateOk, Go, Ground, HoundFire, HoundLoop, Land, LandWater, Lap, Launch, Lock, Out, Overtake, Overtaken, PadHound, PadSlug, PadTurbo, PassZap, Pause, Rain, Reflect, Rejoin, Scrape, ShieldBlock, ShieldEmpty, ShieldLoop, ShieldUp, Slam, SlamHit, SlugFire, SlugLoop, Splash, SquelchOff, Strike, StrikeWarn, Thunder, Tick, TurboLoop, TurboOff, TurboOn, UiBack, UiBuy, UiConfirm, UiError, UiFit, UiGive, UiMove, UiScrap, UiWeld, Wake, Wall, WallBig, WarnHound, WarnSlug, WaterHit, WaterWall, Wind, Wreck }
public static class SoundBank
{
    /// <summary>File stem, variants, extension, loops, tuned to the music's key.</summary>
    public static readonly (string File, int Variants, string Ext, bool Loop, bool Tone)[] Sfx =
    [
        ("airbrake", 1, "wav", true, false),
        ("airbrake_on", 2, "wav", false, false),
        ("amb_city", 1, "ogg", true, false),
        ("amb_sea", 1, "ogg", true, false),
        ("amb_storm", 1, "ogg", true, false),
        ("amb_yard", 1, "ogg", true, false),
        ("bump", 3, "wav", false, false),
        ("burst", 1, "ogg", false, false),
        ("count", 1, "wav", false, true),
        ("explode", 3, "ogg", false, false),
        ("explode_far", 2, "ogg", false, false),
        ("final_lap", 1, "ogg", false, true),
        ("finish", 1, "ogg", false, true),
        ("finish_far", 1, "ogg", false, true),
        ("gate_miss", 1, "wav", false, false),
        ("gate_ok", 1, "ogg", false, true),
        ("go", 1, "ogg", false, true),
        ("ground", 1, "wav", false, false),
        ("hound_fire", 2, "wav", false, false),
        ("hound_loop", 1, "wav", true, false),
        ("land", 2, "wav", false, false),
        ("land_water", 2, "ogg", false, false),
        ("lap", 1, "ogg", false, true),
        ("launch", 1, "wav", false, false),
        ("lock", 1, "wav", false, false),
        ("out", 1, "ogg", false, true),
        ("overtake", 1, "wav", false, true),
        ("overtaken", 1, "wav", false, true),
        ("pad_hound", 1, "wav", false, false),
        ("pad_slug", 1, "wav", false, false),
        ("pad_turbo", 1, "wav", false, false),
        ("pass_zap", 1, "wav", false, false),
        ("pause", 1, "wav", false, false),
        ("rain", 1, "ogg", true, false),
        ("reflect", 1, "ogg", false, true),
        ("rejoin", 1, "wav", false, true),
        ("scrape", 1, "wav", true, false),
        ("shield_block", 2, "wav", false, false),
        ("shield_empty", 1, "wav", false, false),
        ("shield_loop", 1, "wav", true, false),
        ("shield_up", 1, "wav", false, false),
        ("slam", 1, "wav", false, false),
        ("slam_hit", 2, "ogg", false, false),
        ("slug_fire", 2, "wav", false, false),
        ("slug_loop", 1, "wav", true, false),
        ("splash", 3, "wav", false, false),
        ("squelch_off", 2, "wav", false, false),
        ("strike", 1, "ogg", false, false),
        ("strike_warn", 1, "wav", false, false),
        ("thunder", 3, "ogg", false, false),
        ("tick", 1, "wav", false, false),
        ("turbo_loop", 1, "wav", true, false),
        ("turbo_off", 1, "wav", false, false),
        ("turbo_on", 1, "wav", false, false),
        ("ui_back", 1, "wav", false, false),
        ("ui_buy", 1, "wav", false, false),
        ("ui_confirm", 1, "wav", false, false),
        ("ui_error", 1, "wav", false, false),
        ("ui_fit", 1, "ogg", false, false),
        ("ui_give", 1, "ogg", false, true),
        ("ui_move", 2, "wav", false, false),
        ("ui_scrap", 1, "ogg", false, false),
        ("ui_weld", 1, "ogg", false, false),
        ("wake", 1, "wav", true, false),
        ("wall", 3, "wav", false, false),
        ("wall_big", 2, "ogg", false, false),
        ("warn_hound", 1, "wav", false, false),
        ("warn_slug", 1, "wav", false, false),
        ("water_hit", 1, "ogg", false, false),
        ("water_wall", 1, "ogg", false, false),
        ("wind", 1, "ogg", true, false),
        ("wreck", 1, "ogg", false, false),
    ];
    /// <summary>Music that loops: stems of equal length, tempo, and key in semitones from D.</summary>
    public static readonly (string Id, string[] Stems, float Bpm, int Samples, int Key)[] Tracks =
    [
        ("stacks1", ["l1", "l2", "l3", "final"], 140f, 3628800, 0),
        ("stacks2", ["l1", "l2", "l3", "final"], 175f, 3870720, 2),
        ("works", ["l1", "l2", "l3", "final"], 126f, 4032000, -5),
        ("sump", ["l1", "l2", "l3", "final"], 70f, 3628800, -2),
        ("haul", ["core", "stacks", "works", "sump", "final"], 140f, 4838400, 0),
        ("duel", ["l1", "l2"], 150f, 2257920, 0),
        ("menu", ["band", "radio"], 84f, 4032000, 3),
        ("results", ["mix"], 105f, 1612800, 0),
    ];
    public static readonly string[] Cues = ["defeat", "duel_sting", "ending_ash", "ending_quiet", "ending_road", "rival_doc", "rival_hob", "rival_latch", "rival_nan", "rival_quill", "rival_silas", "rival_vex", "victory"];
    public static readonly string[] Engines = ["doc", "hob", "latch", "nan", "quill", "seven", "silas", "vex"];
    public static readonly string[] Voices = ["doc", "hob", "latch", "marl", "nan", "quill", "seven", "silas", "vex"];
    public static readonly string[] Moods = ["hostile", "neutral", "friendly"];
    public static readonly float[] VoiceSeconds = [.9f, 1.6f, 2.5f, 3.7f];
}
