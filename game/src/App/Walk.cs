using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Plays the menus the way a person with a keyboard would: real key events in, only the page on top read back. The computer drives the races.
/// Prints a line per step and stops with an error code if a page does not lead on. Uses its own save folder.
/// </summary>
public partial class Walk(Front f, LaunchArgs args) : Node
{
    string _first = ""; /* The first thing that went wrong is the one to tell. */ string _fail { get => _first; set { if (_first == "") _first = value; } } readonly HashSet<string> _seen = []; readonly System.Diagnostics.Stopwatch _w = System.Diagnostics.Stopwatch.StartNew(); int _races, _stray; RivalProfile? _hands; RaceOutcome? _last; bool _byHand;
    string At => f.Race != null ? "race" : f.Host.Frozen ? "wait" : f.Host.Top?.GetType().Name ?? "none"; static void Say(string s) => GD.Print($"STATS walk {s}");
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Tap(Act a, bool right = true)
    {
        var b = PlayerInput.Profile(0).Get(right ? BindSet.KeyRight : BindSet.KeyLeft, a); if (b.Kind != BindKind.Key) b = PlayerInput.Profile(0).Get(right ? BindSet.KeyLeft : BindSet.KeyRight, a); var k = (Key)b.Code;
        foreach (bool down in new[] { true, false }) { Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down, Location = b.Side == 2 ? KeyLocation.Right : KeyLocation.Unspecified }); await Frames(3); }
    }
    async Task<bool> Until(Func<bool> ok, string what, float seconds = 60) { double t = _w.Elapsed.TotalSeconds; while (!ok()) { await Frames(1); if (_w.Elapsed.TotalSeconds - t > seconds) { _fail = $"waited for {what}, still at {At}"; return false; } } return true; }
    async Task Settle() { await Until(() => !f.Host.Frozen && f.Race == null, "a page", 400); await Frames(4); for (int i = 0; i < 40 && f.Host.Ghosts > 0; i++) await Frames(1); if (f.Host.Ghosts > 0) _fail = $"an old page still shows through {At}"; if (_seen.Add(At)) Say($"at {At}"); int stray = (int)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount) - f.Host.Waiting; if (stray > _stray && f.Yard.IsInsideTree() && !f.Stage.Swapping) { _fail = $"{stray - _stray} nodes were made and never shown or freed by {At}"; _stray = stray; Node.PrintOrphanNodes(); } }
    void Drive(RaceHost h) { _races++; h.Hands = _hands; h.Done += o => { _last = o; }; if (_byHand) return; _ = Rush(h); }
    /// <summary>The host may build its world over a few frames, and may want a press after the flag.</summary>
    async Task Rush(RaceHost h) { while (IsInstanceValid(h) && f.Race == h && !_byHand) { if (h.View is null || h.View.Fault != null || _hold) { await Frames(1); continue; } h.View.AutoDrive = true; if (h.View.Sim.Over) { await Frames(20); if (IsInstanceValid(h) && f.Race == h) await Tap(Act.Accept); continue; } for (int i = 0; i < 6 && !h.View.Sim.Over; i++) h.View.FastForward(1); await Frames(1); } }
    /// <summary>Moves the focus to an item by its key, with the arrow keys only: down the column, then one column on.</summary>
    async Task<bool> To(string key)
    {
        for (int col = 0; col < 4; col++) { var seen = new HashSet<Item?>(); while (f.Host.Top?.Focus is var now && now?.Key != key && seen.Add(now)) await Tap(Act.MenuDown); if (f.Host.Top?.Focus?.Key == key) return true; await Tap(Act.MenuRight); if (f.Host.Top?.Focus?.Key == key) return true; }
        _fail = $"cannot reach {key} on {At}"; return false;
    }

    public async Task<int> Go()
    {
        f.RaceStarted += Drive; f.Quick = true; await Until(() => f.Host.Top is not null and not BootScreen && !f.Host.Frozen, "the first page"); string what = args.Get("walk", "1"); if (what == "1" && args.Has("style")) what = "season"; if (what == "1" && args.Get("party", "") is "all" or "2" or "3" or "4" or "controls") what = "party";
        await Opening(); if (_fail == "") await (what switch { "1" => All(), "season" => Season(), "party" => Nights(), _ => Case(what) });
        if (_fail != "" && f.Host.Top is AskScreen q) Say("told: " + string.Join(" | ", Texts(q))); Say($"{(_fail == "" ? "passed" : "FAILED")} {what}: {_races} races, {_seen.Count} pages, {_w.Elapsed.TotalSeconds:0} s"); if (_fail != "") GD.PrintErr($"ERROR walk {what}: {_fail}"); return _fail == "" ? 0 : 1;
    }
    /// <summary>Messages about the save, then the questions of the first run, then the title.</summary>
    async Task Opening()
    {
        for (int i = 0; i < 6 && f.Host.Top is not TitleScreen && _fail == ""; i++) { await Settle(); if (f.Host.Top is AskScreen) Say("told: " + string.Join(" | ", Texts(f.Host.Top))); if (f.Host.Top is FirstRunScreen) Say("first run"); await Tap(Act.Accept); await Settle(); }
        if (_fail == "" && f.Host.Top is not TitleScreen) _fail = $"no title page, but {At}";
    }
    static IEnumerable<string> Texts(Node n) { foreach (var c in n.GetChildren()) { if (c is Label l && l.Text != "") yield return l.Text; foreach (var t in Texts(c)) yield return t; } }
    async Task All() { await Tour(); if (!args.Has("party")) { if (_fail == "") await SeasonRun((int)args.Num("events", 3)); if (_fail == "") await Story(); if (_fail == "") await FreePlay(); } if (_fail == "") await PartyRun(); }
    async Task Home() { for (int i = 0; i < 8 && f.Host.Top is not TitleScreen; i++) { await Tap(Act.Back); await Settle(); } if (f.Host.Top is not TitleScreen) _fail = $"Back does not lead home from {At}"; }
    /// <summary>Every line of the main menu opens a page and Back returns to the same line.</summary>
    async Task Tour()
    {
        foreach (var key in new[] { "Quick race", "Party", "Time trial", "Duel", "Practice", "Settings", "Credits" })
        {
            if (!await To(key)) return; await Tap(Act.Accept); await Settle(); if (f.Host.Top is TitleScreen) { _fail = $"{key} does nothing"; return; } if (key == "Credits") for (int i = 0; i < 5; i++) { await Tap(Act.PageRight); await Tap(Act.MenuDown); } if (key == "Settings") for (int i = 0; i < 5; i++) { await Tap(Act.PageRight); for (int k = 0; k < 4; k++) await Tap(Act.MenuDown); await Tap(Act.MenuRight); await Tap(Act.MenuLeft); }
            await Home(); if (_fail != "") return; if (f.Host.Top!.Focus?.Key != key) { _fail = $"focus lost after {key}: {f.Host.Top.Focus?.Key}"; return; }
        }
        if (!await To("Quit")) return; await Tap(Act.Accept); await Settle(); if (f.Host.Top is not AskScreen) { _fail = "Quit does not ask"; return; } await Tap(Act.Back); await Settle(); await To("Season");
    }
    async Task SeasonRun(int nights)
    {
        await Tap(Act.Accept); await Settle(); int guard = 0; bool toured = false;
        while (_fail == "" && f.Career is { } c && c.Data.RacesStarted < nights && guard++ < 160)
        {
            string at = At; if (f.Host.Top is HubScreen && !toured && c.Data.RacesStarted > 0) { toured = true; await Yard(); if (_fail != "") return; }
            await Tap(Act.Accept); await Settle(); if (at == "EventScreen" || at == "DuelScreen") { if (f.Career!.Data.RacesStarted == 0) _fail = "the race did not start"; Say($"race {_races} over, night {c.Current}, {c.Garage.Scrap} scrap, now at {At}"); }
        }
        for (guard = 0; _fail == "" && f.Host.Top is not HubScreen && guard < 40; guard++) { if (f.Host.Top is DuelScreen) await Tap(Act.Back); else await Tap(Act.Accept); await Settle(); } if (f.Host.Top is not HubScreen && _fail == "") _fail = $"no way back to the yard from {At}";
        var saved = f.Store.LoadProfile(f.Slot); if (_fail == "" && saved.Value?.RacesStarted != f.Career?.Data.RacesStarted) _fail = "the save is behind the game"; if (_fail == "") await Home();
    }
    /// <summary>Things a short season may not reach: a duel, a won part, an act, an ending, the next season and the pause menu. Only their start is set up by hand.</summary>
    async Task Story()
    {
        var c = f.Career!; async Task Through(string what) { for (int i = 0; i < 30 && _fail == "" && f.Host.Top is not HubScreen; i++) { await Tap(Act.Accept); await Settle(); await Frames(12); } if (f.Host.Top is not HubScreen) _fail = $"{what} does not end in the yard but at {At}"; else Say($"{what} done"); }
        ScreenDemo.WantDuel(c); f.Hub(); await Settle(); await Tap(Act.Accept); await Settle(); if (f.Host.Top is not DuelScreen) { _fail = $"no duel page, but {At}"; return; } await Through("duel"); if (c.Data.Duel != null) _fail = "the duel is still owed"; if (_fail != "") return;
        foreach (int right in new[] { 0, 1, 2 }) { ScreenDemo.WantPart(c); f.Hub(); await Settle(); if (f.Host.Top is not PartScreen) { _fail = "no part page"; return; } for (int i = 0; i < right; i++) await Tap(Act.MenuRight); await Through($"part choice {right + 1}"); if (_fail != "") return; if (c.Data.Part != null) { _fail = "the part is still on the hook"; return; } c.Data.Duel = null; }
        f.Host.Reset(new ActScreen(f, 2)); await Settle(); await Through("act"); if (_fail != "") return; f.Host.Reset(new EndingScreen(f, Ending.Balanced)); await Settle(); await Through("ending"); if (_fail != "") return;
        c.Data.SeasonWon = true; f.Hub(); await Settle(); await Tap(Act.Accept); await Settle(); await Tap(Act.MenuRight); await Tap(Act.Accept); await Settle(); if (c.Data.Season != 2 || f.Host.Top is not ActScreen) { _fail = $"season 2 did not start, at {At}"; return; } await Through("next season"); if (_fail != "") return;
        RaceExit? got = RaceExit.Finished; bool told = false; f.Host.Frozen = true; PauseMenu.Open(this, r => { got = r; told = true; }); await Frames(6); await Tap(Act.Back); if (!told || got != null) { _fail = "pause does not resume"; f.Host.Frozen = false; return; }
        told = false; PauseMenu.Open(this, r => { got = r; told = true; }); await Frames(6); await Tap(Act.MenuUp); await Tap(Act.Accept); await Frames(6); await Tap(Act.MenuRight); await Tap(Act.Accept); f.Host.Frozen = false; if (!told || got != RaceExit.Quit) { _fail = "pause does not quit"; return; } Say("pause done"); await Frames(6); await Home();
    }
    async Task Yard() { foreach (var key in new[] { "Parts", "Paint", "Grudges", "Season map", "Saves", "Settings" }) { if (!await To(key)) return; await Tap(Act.Accept); await Settle(); if (f.Host.Top is HubScreen) { _fail = $"{key} does nothing in the yard"; return; } if (key is "Parts" or "Season map") { await Tap(Act.PageRight); await Tap(Act.MenuDown); await Tap(Act.PageRight); } await Tap(Act.MenuDown); await Tap(Act.Back); await Settle(); if (f.Host.Top is not HubScreen) { _fail = $"Back from {key} leads to {At}"; return; } } await To(f.Career!.Data.Duel is { } d ? $"Settle it with {Speech.Short(d.Rival)}" : "Next race"); }
    async Task FreePlay()
    {
        foreach (var (key, page) in new[] { ("Quick race", typeof(FreeResultsScreen)), ("Duel", typeof(FreeResultsScreen)), ("Time trial", typeof(TrialResultScreen)) }) { if (!await To(key)) return; await Tap(Act.Accept); await Settle(); if (!await To("go")) return; await Tap(Act.Accept); await Settle(); if (f.Host.Top?.GetType() != page) { _fail = $"{key} ended at {At}"; return; } Say($"{key} done"); await Home(); if (_fail != "") return; }
        await To("Season");
    }
    /// <summary>Two people on one keyboard: join, vote, race, settle, choose a part, next race, good night.</summary>
    async Task PartyRun()
    {
        if (!await To("Party")) return; await Tap(Act.Accept); await Settle(); if (!await To("New crew")) return; await Tap(Act.Accept); await Settle(); await Tap(Act.Accept, false); await Tap(Act.Accept, true); await Frames(30); await Tap(Act.MenuRight, true); await Tap(Act.Accept, false); await Tap(Act.Accept, true); if (!await Until(() => f.Host.Top is CrewNamesScreen, "names")) return; await Settle(); await Tap(Act.Accept); await Settle();
        // One old debt between the two, so the night has a duel in it.
        if (f.Night is { } night) night.S.Book.Set(night.S.Seats[1].Id, night.S.Seats[0].Id, MetaRules.MaxMarks, "An old debt.");
        for (int guard = 0; guard < 80 && _fail == "" && ((f.Night?.Races ?? 0) < 2 || !_seen.Contains(nameof(SpoilsScreen)) && f.Night!.Races < 6); guard++)
        {
            string at = At; if (f.Host.Top is VoteScreen) { await Tap(Act.MenuLeft, false); await Tap(Act.MenuUp, true); await Until(() => f.Race != null || f.Host.Frozen, "the race after a vote"); await Settle(); Say($"party race {f.Night!.Races}, now at {At}" + (f.Night.S.Duel != null ? ", duel owed" : "")); } else if (f.Host.Top is BackingScreen) { await Frames(30); await Tap(Act.Accept, false); await Tap(Act.Accept, true); await Until(() => f.Host.Top is not BackingScreen || f.Host.Frozen, "the duel"); await Settle(); Say($"party duel over, now at {At}"); } else { await Tap(Act.Accept, false); await Tap(Act.Accept, true); await Settle(); }
        }
        if (_fail == "" && !_seen.Contains(nameof(SpoilsScreen))) { _fail = "no party duel was fought"; return; }
        for (int g = 0; g < 40 && _fail == "" && f.Host.Top is not NightScreen; g++) { if (f.Host.Top is BackingScreen) { await Tap(Act.Back); await Settle(); await Tap(Act.MenuRight); } await Tap(Act.Accept, false); await Settle(); if (f.Host.Top is VoteScreen) await Tap(Act.Back); } await Tap(Act.Back); await Settle(); await Tap(Act.MenuRight, false); await Tap(Act.Accept, false); await Settle(); if (f.Host.Top is not NightEndScreen) { _fail = $"the night does not end: {At}"; return; } await Tap(Act.Accept, false); await Settle(); await Home(); if (f.Store.LoadCrews().crews.Crews.Count != 1) _fail = "the crew was not saved";
    }
}
