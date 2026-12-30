using System.Text.RegularExpressions;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>The name of the game, cut into steel by a welder's light while everything loads.</summary>
public partial class BootScreen(Front f, Action done) : Screen
{
    float _t, _k; IEnumerator<string>? _load; int _step; bool _ready, _left; readonly float _jitter = 1;
    public override Shade Shade => Shade.None; public override string? BackText => null; public override string? AcceptText => null;
    protected override void Build() { }
    public override void Tick(float dt)
    {
        // Loading steps block, so the clock only counts honest frames.
        _t += Math.Min(dt, .05f); QueueRedraw(); if (_t > .12f && !_ready) { _load ??= f.LoadAll().GetEnumerator(); if (_load.MoveNext()) _step++; else { _ready = true; Sound.Ui("weld"); } } _k = Mathf.MoveToward(_k, _ready ? 1 : _step / 7f * .55f, Math.Min(dt, .05f) * (_ready ? .75f : .5f));
        if (_ready && !_left && _k >= 1 && (_t += dt) > 0) { _left = true; done(); }
    }
    public override void _Draw()
    {
        DrawRect(new(default, Size), new("0d0c0a")); int px = Math.Min(300, (int)(Size.X * .16f)); string s = "Sootline"; float w = Ui.Width(Ui.Stencil, s, px), x = (Size.X - w) * .5f, y = Size.Y * .56f, cut = x + w * _k;
        DrawString(Ui.Stencil, new(x, y), s, HorizontalAlignment.Left, -1, px, new(Ui.Bone, .10f)); float at = x; foreach (char ch in s) { string g = ch.ToString(); float cw = Ui.Width(Ui.Stencil, g, px); float a = Mathf.Clamp((cut - at) / cw, 0, 1); if (a > 0) { float hot = Mathf.Clamp(1.6f - (cut - at) / (cw * 1.4f), 0, 1) * (_k < 1 ? 1 : 0); DrawString(Ui.Stencil, new(at, y), g, HorizontalAlignment.Left, -1, px, Ui.Bone.Lerp(Ui.Lamp, hot) with { A = a }); } at += cw; }
        if (_k is > .01f and < 1) { var p = new Vector2(cut, y - px * (.40f + .30f * Mathf.Sin(_t * 7))); for (int i = 0; i < 4; i++) DrawCircle(p, 6 + i * i * 9, new Color(.75f, .86f, 1, .5f / (1 + i * i)) * _jitter); if (!Settings.ReducedFlash) for (int i = 0; i < 14; i++) { float q = (_t * (1.4f + i * .07f) + i * .37f) % 1; var d = new Vector2(Mathf.Sin(i * 2.4f) * 150 * q, -40 * q + 260 * q * q + i * 2 * q); DrawLine(p + d, p + d * .93f, new Color(1, .75f, .35f, 1 - q), 2.5f, true); } }
        int b = Ui.Px(Ui.Small); Ui.WriteMid(this, Ui.Text, "Race hard. Settle up.", new(Size.X * .5f, y + 74), b + 6, Ui.Ash with { A = Mathf.Clamp(_k * 2 - .8f, 0, 1) }, 0);
    }
}

/// <summary>Asked once, before anything moves or flashes.</summary>
public partial class FirstRunScreen(Action done) : Screen
{
    public override Shade Shade => Shade.Full; public override string? BackText => null;
    protected override void Build()
    {
        Title("Before you start", "All of this can be changed later in Settings."); var rows = SettingRows.Comfort(this).Concat(SettingRows.Assist()).ToArray(); var col = Col(0, rows); var go = new PlateButton("Continue", () => { SettingsFile.FirstRunDone = true; SettingsFile.Save(); done(); }) { First = true };
        var scroll = new ScrollBox(col); var side = Col(14, Big.Head("Controls found", 46, Ui.Amber), Para(Devices(), Ui.Body - 2), Gap(6), Big.Loud ? null : Para("This is how big text will be. Red means trouble. So does a jagged edge.", Ui.Body - 2), Sample(), Gap(10), go); AddChild(At(scroll, 0, 0, .60f, 1, Edge, Top + 10, -20, -Foot)); AddChild(At(Panel(side, 34, 26), .60f, 0, 1, 0, 20, Top + 10, -Edge, Top + 20));
    }
    static Control Sample() { var c = new HBoxContainer(); c.AddThemeConstantOverride("separation", 14); c.AddChild(new UiTag("Vex", TagStyle.Red)); c.AddChild(new UiTag("Hob", TagStyle.Ally)); c.AddChild(new UiPips(12, 7) { CustomMinimumSize = new(220, 26), SizeFlagsVertical = SizeFlags.ShrinkCenter }); return c; }
    static string Devices() { var l = InputHub.AllPads.Select(p => $"Pad {p + 1}: {InputHub.NameOf(p)}").ToList(); l.Add(InputHub.PadCount == 0 ? "The keyboard is ready. Two people can share it." : "Keyboard. Two people can share it."); if (InputHub.PadCount == 0) l.Insert(0, "No pad found. Plug one in at any time."); return string.Join("\n", l); }
    int _pads = -1; public override void Tick(float dt) { if (_pads != InputHub.PadCount) { if (_pads >= 0) Rebuild(); _pads = InputHub.PadCount; } }
}

public partial class TitleScreen(Front f) : Screen
{
    Label? _note; public override string? BackText => "Quit"; public override void Back() => AskQuit();
    void AskQuit() => H.Ask("Leave the yard?", f.AllSaved ? "Everything is saved." : "Your last changes could not be saved. Another program may be holding the file, or the disk may be full. If you leave now, they are lost.", ("Stay", null), ("Quit", () => Leaving.Go(GetTree())));
    protected override void Build()
    {
        AddChild(At(Big.Head("Sootline", Big.Loud ? 120 : 190), 0, 0, 0, 0, Edge, 30, 1200, 260)); var ver = Ui.Label(CrashLog.Version, Ui.Small, Ui.Bone with { A = .7f }); ver.HorizontalAlignment = HorizontalAlignment.Right; AddChild(At(ver, 1, 0, 1, 0, -Edge - 500, 30, -Edge, 30)); var v = Col(0); AddChild(At(v, 0, 1, 0, 1, Edge - 14, -Foot - Rows() * Ui.PxBig(Line) * 1.24f - 60, 640, 0));
        string Side() => f.Career is { } c ? c.Data.Duel != null ? $"{Speech.Short(c.Data.Duel.Rival)} is waiting" : $"Night {c.Current}" : "";
        void Add(string s, string note, Action a, string side = "") { var r = new MenuRow(s, a, Line) { Side = side, CustomMinimumSize = new(500, 0), OnFocus = () => _note!.Text = note }; v.AddChild(r); }
        _note = Ui.Label("", Ui.Body - 2, Ui.Bone); AddChild(At(_note, 0, 1, 1, 1, Edge + 4, -Foot - 14, -Edge, -Foot + 40));
        Add("Season", Modes.Get(GameMode.Season).Blurb, f.Season, Side()); Add("Quick race", Modes.Get(GameMode.QuickRace).Blurb, () => H.Go(new QuickScreen(f, false))); Add("Party", Modes.Get(GameMode.Party).Blurb, () => H.Go(new PartyScreen(f))); Add("LAN and internet", "Everyone on their own screen, up to eight. Games on this network are found by themselves.", () => H.Go(new NetScreen(f))); Add("Time trial", Modes.Get(GameMode.TimeTrial).Blurb, () => H.Go(new TrialScreen(f))); Add("Duel", Modes.Get(GameMode.Duel).Blurb, () => H.Go(new QuickScreen(f, true)));
        Add("Practice", Modes.Get(GameMode.Practice).Blurb, () => H.Go(new PracticeScreen(f))); Add("Settings", "Picture, sound, controls, comfort and driving help.", () => H.Go(new SettingsScreen())); Add("Credits", "Who and what this is made of.", () => H.Go(new CreditsScreen())); Add("Quit", "Back to dry land.", AskQuit);
    }
    static int Rows() => 10; static int Line => Big.Loud ? 47 : 52;
    public override void Shown(bool again) { f.Night = null; if (f.Yard.Shot != YardShot.Title || f.Stage.Scene != f.Yard) f.ShowYard(YardShot.Title); f.Mood("menu"); f.Radio.Hush(); PlayerInput.AssignDefaults(1); }
}

/// <summary>Four solo saves.</summary>
public partial class SavesScreen(Front f) : Screen
{
    public override Shade Shade => Shade.Full; int _slot = 1;
    protected override void Build()
    {
        Title("Saves", "Each save is one driver at Yard 9. Crews are kept apart from these."); var v = Col(14);
        for (int i = 1; i <= SaveStore.ProfileSlots; i++)
        {
            int n = i; var r = f.Store.LoadProfile(n); string text = r.Status switch { LoadStatus.Missing => "Empty", LoadStatus.TooNew => "From a newer version of the game", LoadStatus.Lost => "Damaged", LoadStatus.Busy => "In use by another program", _ => About(r.Value!) };
            v.AddChild(new PlateButton($"Save {n}" + (n == f.Slot && r.Status != LoadStatus.Missing ? ", in use" : ""), () => Pick(n, r)) { Note = text, Wide = true, First = n == f.Slot, Key = "s" + n, OnFocus = () => _slot = n, CustomMinimumSize = new(900, 0), Locked = r.Status == LoadStatus.TooNew ? "This save needs a newer version of the game. It was left alone." : r.Status == LoadStatus.Busy ? "Another program is holding this file. Close it and come back." : null, Hint = r.Status == LoadStatus.Missing ? "Start" : "Open" });
        }
        AddChild(At(v, 0, 0, 0, 0, Edge, Top + 16, Edge + 900, 0));
    }
    static string About(ProfileSave p) { var c = new Campaign(p); var e = c.Event(c.Current); return $"Season {p.Season}, night {e.Number}: {e.Name}. {p.Garage.Scrap} scrap, {N(Stat.Wins, "win")}, {N(Stat.DuelsWon, "duel")} won"; string N(Stat s, string w) { int n = Totals.Get(p.Totals, s); return $"{n} {w}{(n == 1 ? "" : "s")}"; } }
    public override IEnumerable<(Act, string)> Hints => [(Act.Extra, "Delete")];
    public override bool Pressed(Act a)
    {
        if (a != Act.Extra) return false; int n = _slot; if (f.Store.LoadProfile(n).Status == LoadStatus.Missing) { Sound.Ui("error"); return true; }
        H.Ask($"Delete save {n}?", "The season, parts, paints, best times and ghosts of this save will be gone for good.", ("Keep it", null), ("Delete", () => { var r = f.Store.DeleteProfile(n); if (n == f.Slot) f.OpenSlot(n); if (f.Career == null) H.Reset(new TitleScreen(f), new SavesScreen(f)); else Rebuild(); H.Toast(r.Ok ? $"Save {n} deleted." : r.Message, !r.Ok); })); return true;
    }
    void Pick(int n, LoadResult<ProfileSave> r)
    {
        // What is in play may be newer than the disk, if the last save failed. Reading the disk again would throw it away.
        if (f.Career == null || f.AllSaved) Open(n, r); else if (n == f.Slot) f.Hub(); else H.Ask("Your last changes are not saved", $"Save {f.Slot} could not be written just now. If you open another save, those changes are lost.", ("Stay", null), ("Open it", () => Open(n, r)));
    }
    void Open(int n, LoadResult<ProfileSave> r) { if (r.Status is LoadStatus.Missing or LoadStatus.Lost) { if (r.Status == LoadStatus.Lost) { H.Ask("This save is damaged", "No backup could be read. Starting again in this slot keeps the damaged file beside the new one.", ("Leave it", null), ("Start again", () => { f.NewSeason(n); f.Hub(); })); return; } f.NewSeason(n); } else { f.OpenSlot(n); SettingsFile.Save(); } f.TellNotes(() => f.Hub()); }
}

/// <summary>Credits come from the same CREDITS.md that ships with the source, and the licences are the ones in the download's licences folder.</summary>
public partial class CreditsScreen(int tab) : Screen
{
    static readonly string[] Tabs = ["Credits", "Godot", "Inside Godot", ".NET", "Fonts"];
    public override Shade Shade => Shade.Full; public override string? AcceptText => null; ScrollBox _s = null!; TabBar9 _bar = null!; float _hold; int _tab = tab; public CreditsScreen() : this(0) { }
    public override IEnumerable<(Act, string)> Hints => [(Act.MenuDown, "Read on")];
    /// <summary>The credits file also serves the project, with paths to files and tools. A player gets the sentence without them.</summary>
    static string Readable(string s) { s = Regex.Replace(s, @", `?(game|tools)/[^`]*`", ""); s = Regex.Replace(s, @", made by `tools/.*?`( and `tools/.*?`)*", ""); s = Regex.Replace(s, @" They are generated by the scripts in `tools/`\.", ""); s = Regex.Replace(s, @"`game/assets/([^`]*)`", m => m.Groups[1].Value.Split('/')[^1] switch { "world" => "City textures", "yard" => "The yard", "marl.png" => "Marl's portrait", var x => x }); return s.Replace("`", ""); }
    static Label Plain(string s, Color? c = null) => Para(s.Replace("`", ""), Ui.Small + 2, c);
    static Control Part(string name) => Big.Head(name, 50, Ui.Amber);
    /// <summary>Long texts go into many labels, because laying out one of eighty thousand letters would stop the picture.</summary>
    static void Long(VBoxContainer v, string text)
    {
        var b = new System.Text.StringBuilder(); void Out() { if (b.Length > 0) v.AddChild(Plain(b.ToString().TrimEnd(), Ui.Ash)); b.Clear(); }
        foreach (var line in text.Split('\n')) { b.Append(line).Append('\n'); if (b.Length > 1200 && line.Trim() == "" || b.Length > 4000) Out(); } Out();
    }
    protected override void Build()
    {
        Title("Credits"); _bar = new TabBar9(Tabs, _tab, n => { _tab = n; _hold = 0; Rebuild(); _s.ScrollVertical = 0; }); float y = 40 + Ui.PxBig(Ui.Title) * 1.12f; AddChild(At(_bar, 0, 0, 0, 0, Edge, y, Edge + _bar.GetCombinedMinimumSize().X, y + Ui.Px(Ui.Body) * 1.7f)); y += Ui.Px(Ui.Body) * 1.7f + 18;
        var v = Col(12); switch (_tab) { case 0: Names(v); break; case 1: v.AddChild(Part("Godot Engine")); Long(v, Licences.Godot); break; case 2: Inside(v); break; case 3: foreach (var (t, f) in Licences.DotNet) { v.AddChild(Part(t)); Long(v, Licences.Embedded(f)); } break; default: foreach (var (t, f) in Licences.Fonts) { v.AddChild(Part(t)); Long(v, Licences.Embedded(f)); } break; }
        v.AddChild(Gap(60)); _s = new ScrollBox(v); AddChild(At(_s, 0, 0, 0, 1, Edge, y, Edge + 1240, -Foot));
    }
    static void Names(VBoxContainer v)
    {
        v.AddChild(Big.Head("Sootline", 70, Ui.Amber)); v.AddChild(Para("Race patched-up cargo craft through a dying industrial city, and settle every score you start.", Ui.Body)); v.AddChild(Plain($"Version {CrashLog.Version}", Ui.Ash));
        bool head = true; foreach (var raw in Licences.Embedded("CREDITS.md").Split('\n'))
        {
            var s = raw.Trim(); if (s == "" || s.StartsWith("|--")) continue; if (s.StartsWith('#')) { v.AddChild(Gap(14)); v.AddChild(Part(s.TrimStart('#', ' '))); continue; }
            if (s.StartsWith('|')) { if (head) { head = false; continue; } var p = s.Trim('|').Split('|').Select(x => x.Trim()).ToArray(); v.AddChild(Col(0, Ui.Label(p[0], Ui.Body), Plain(Readable(string.Join(". ", p.Skip(1))), Ui.Ash))); continue; } v.AddChild(Plain(Readable(s.TrimStart('-', ' '))));
        }
    }
    static void Inside(VBoxContainer v)
    {
        v.AddChild(Part("Parts of the engine by others")); foreach (var (n, t) in Licences.EngineParts()) v.AddChild(Col(0, Ui.Label(n, Ui.Small + 2), Plain(t, Ui.Ash)));
        foreach (var (n, t) in Licences.EngineTexts()) { v.AddChild(Gap(14)); v.AddChild(Part("Licence: " + n)); Long(v, t); }
    }
    public override bool Pressed(Act a) => a switch { Act.PageLeft => _bar.Turn(-1), Act.PageRight => _bar.Turn(1), _ => false };
    public override void Tick(float dt) { float d = 0; if (PlayerInput.Held(0, Act.MenuDown)) d = 1; if (PlayerInput.Held(0, Act.MenuUp)) d = -1; _hold = Mathf.Lerp(_hold, d, 1 - Mathf.Exp(-9 * dt)); if (Math.Abs(_hold) > .02f) _s.ScrollVertical += (int)Math.Round(_hold * 1500 * dt); }
}
