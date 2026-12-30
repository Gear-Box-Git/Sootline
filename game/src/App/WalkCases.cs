using Godot;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Short walks that each prove one thing: --walk duels|retry|broken|trial|modes|practice|paint|files. The pairs set and kept, leave and back, and hurt, newer
/// and lost need --real and one user folder between them, because they look at what is left after the game was closed. tools/walk.sh runs them all.
/// </summary>
public partial class Walk
{
    Task Case(string what) => what switch
    {
        "duels" => Duels(), "retry" => Retry(), "trial" => Trial(), "modes" => EveryMode(), "practice" => TryPractice(), "paint" => Paint(), "files" => Files(),
        "set" => SetSettings(), "kept" => KeptSettings(), "broken" => Broken(), "join" => JoinAgain(), "acts" => ActAgain(), "leave" => LeaveInRace(), "net" => Net(), "back" => BackAfterLeaving(), _ => Unknown(what)
    };
    async Task Unknown(string what) { await Frames(1); _fail = "no walk called " + what; }
    bool Check(bool ok, string otherwise) { if (!ok) _fail = otherwise; return _fail == ""; }
    async Task Press(Act a) { await Tap(a); await Settle(); }
    async Task<bool> Pick(string key) { if (!await To(key)) return false; await Press(Act.Accept); return _fail == ""; }
    /// <summary>From the title to the yard, with a new season if there is none.</summary>
    async Task<Campaign> ToYard() { await Pick("Season"); for (int i = 0; i < 20 && _fail == "" && f.Host.Top is not HubScreen; i++) await Press(Act.Accept); Check(f.Host.Top is HubScreen, $"no yard but {At}"); return f.Career!; }

    /// <summary>A duel lost, tied, walked away from, and three won, one for each thing to do with the part.</summary>
    async Task Duels()
    {
        var c = await ToYard(); foreach (var what in new[] { "lost", "tied", "walked", "won Fit", "won Sell", "won Return" })
        {
            if (_fail != "") return; c.Data.Duel = null; c.Data.Part = null; c.Data.DuelRest = 0; ScreenDemo.WantDuel(c); var d = c.Data.Duel!; int scrap = c.Garage.Scrap, own = c.Garage.Owned.Count; f.Hub(); await Settle(); await Press(Act.Accept); if (!Check(f.Host.Top is DuelScreen, $"no duel page but {At}")) return;
            if (what == "walked") { await Press(Act.MenuRight); await Press(Act.Accept); Check(f.Host.Top is AskScreen, "walking away does not ask"); await Press(Act.MenuRight); await Press(Act.Accept); }
            else
            {
                _hands = Temper(what == "lost" ? "poor" : "ace").hands; Action<RaceHost> tie = h => { if (what == "tied") h.Built += () => h.View.Ticked += Level; };
                f.RaceStarted += tie; await Press(Act.Accept); f.RaceStarted -= tie;
            }
            if (!Check(f.Host.Top is DuelResultScreen, $"no duel result but {At}")) return; string head = Texts(f.Host.Top!).First(); int score = c.Data.Grudges.Score(d.Rival);
            if (what.StartsWith("won")) Check(c.Data.Part != null && head == "You won it", $"a duel to win was: {head}"); else if (what == "tied") Check(head == "Dead heat" && c.Data.Part == null && c.Garage.Owned.Count == own, $"a tie was: {head}"); else Check(c.Data.Part == null && d.SevenStake != null == c.Garage.Owned.Count < own && score == 0, $"a duel to lose was: {head}");
            Say($"duel {what}: {head}. {string.Join(" | ", Texts(f.Host.Top!).Skip(1).Take(1))} {d.Rival} is at {score}"); await Press(Act.Accept); if (_fail != "" || !what.StartsWith("won")) continue;
            var part = c.Data.Part!; int right = (int)Enum.Parse<PartChoice>(what[4..]); for (int i = 0; i < right; i++) await Press(Act.MenuRight); await Press(Act.Accept); await Frames(15); score = c.Data.Grudges.Score(d.Rival); bool have = c.Garage.Owned.Contains(part.PartId);
            Check(c.Data.Part == null && (right == 0 ? have && c.Garage.Fit(PartList.Get(part.PartId).Slot).Id == part.PartId && score == MetaRules.FitScore : right == 1 ? !have && c.Garage.Scrap > scrap && score == MetaRules.SellScore : !have && score == MetaRules.ReturnScore), $"{what}: have {have}, scrap {scrap} to {c.Garage.Scrap}, score {score}"); Say($"{what} done: {d.Rival} is at {score}, scrap {scrap} to {c.Garage.Scrap}"); for (int i = 0; i < 20 && f.Host.Top is PartScreen; i++) await Press(Act.Accept); Check(f.Host.Top is HubScreen, $"the part page leads to {At}");
        }
    }
    /// <summary>Nobody can be made to tie, so once one is home the other is put on the same time.</summary>
    static void Level(RaceSim s) { if (!s.Craft[0].Finished && !s.Craft[1].Finished) return; float t = Math.Min(s.Craft[0].FinishTime, s.Craft[1].FinishTime); foreach (var c in s.Craft) { c.Finished = true; c.FinishTime = t; } }

    /// <summary>Restart in a race, quit in a race, come back to it, and lose until Marl signs.</summary>
    async Task Retry()
    {
        var c = await ToYard(); _byHand = true; int scrap = c.Garage.Scrap; await Press(Act.Accept); _ = Pick("Start"); if (!await Until(() => f.Race?.View != null, "a race")) return; var first = f.Race;
        await InRace(8); await PauseAnd(1); if (!await Until(() => first!.View.Sim.Clock < 1, "the race to start over")) return; Say("restarted"); await InRace(8); await PauseAnd(-1); await Settle();
        Check(c.Current == 1 && c.Garage.Scrap == scrap && (c.Record(1)?.Misses ?? 0) == 0, "quitting a race left a mark"); Say($"quit a race, now at {At}"); if (_fail != "") return; for (int i = 0; i < 4 && f.Host.Top is not HubScreen; i++) await Press(Act.Back); _byHand = false; _hands = Temper("poor").hands;
        await Press(Act.Accept); await Press(Act.Accept); Check(c.Data.RacesStarted > 0 && f.Host.Top is ResultsScreen, $"no result after coming back but {At}");
        // Three misses in a row and the season goes on all the same.
        for (int i = 0; i < 12 && _fail == "" && c.Current == 1; i++) await Press(Act.Accept); Say($"through night 1 after {_races} starts, {(c.Record(1)!.Vouched ? "signed by Marl" : "by place")}");
    }
    /// <summary>A race that cannot be built says so, changes nothing, and the next one runs.</summary>
    async Task Broken()
    {
        var c = await ToYard(); int scrap = c.Garage.Scrap; await Press(Act.Accept); RaceView.FailNext = true; await Press(Act.Accept); Check(f.Host.Top is AskScreen, $"no word about the broken race, but {At}"); if (_fail != "") return; Say("told: " + string.Join(" | ", Texts(f.Host.Top!)));
        Check(c.Current == 1 && (c.Record(1)?.Misses ?? 0) == 0 && c.Garage.Scrap == scrap && _last is { Exit: RaceExit.Failed }, "the broken race left a mark"); await Press(Act.Accept); Check(f.Host.Top is EventScreen, $"Continue leads to {At}"); await Press(Act.Accept); Check(_last?.Rows != null && f.Host.Top is ResultsScreen, $"the next race did not run, at {At}");
        // The same with two on one keyboard: the message must answer to a key, and the join page must take them again.
        await Press(Act.MenuRight); for (int i = 0; i < 6 && f.Host.Top is not HubScreen; i++) await Press(Act.Accept); await Home(); if (!await Pick("Quick race") || !await To("People")) return; await Tap(Act.MenuRight); await Settle(); if (!await To("go")) return; await Press(Act.Accept);
        RaceView.FailNext = true; await JoinBoth(); if (!await Until(() => f.Host.Top is AskScreen, "word about the broken race", 30)) return; await Settle(); await Press(Act.Accept); if (!Check(f.Host.Top is JoinScreen, $"no key closes the message, at {At}")) return; int n = _races; await JoinBoth(); await Until(() => _races > n, "a race after the broken one", 30); await Settle();
    }
    async Task InRace(float seconds) { var h = f.Race!; if (!await Until(() => !IsInstanceValid(h) || f.Race != h || h.View.Sim.Clock > 0, "the start")) return; h.View.AutoDrive = true; await Until(() => f.Race != h || h.View.Sim.Clock > seconds, "a bit of racing"); }
    /// <summary>Pause, go down or up to a line, press it and say yes.</summary>
    async Task PauseAnd(int line) { await Tap(Act.Pause); await Frames(20); for (int i = 0; i < Math.Abs(line); i++) await Tap(line > 0 ? Act.MenuDown : Act.MenuUp); await Tap(Act.Accept); await Frames(20); await Tap(Act.MenuRight); await Tap(Act.Accept); }

    /// <summary>Two runs on one road: the first leaves a ghost, the second has it on the road and beats it.</summary>
    async Task Trial()
    {
        var ghosts = new List<int>(); f.RaceStarted += h => ghosts.Add(h.Request.Ghosts.Length); _hands = Temper("poor").hands; if (!await Pick("Time trial") || !await Pick("go")) return; Say("first run: " + string.Join(" | ", Texts(f.Host.Top!).Skip(1).Take(5))); _hands = Temper("ace").hands; await Press(Act.Accept);
        Say("second run: " + string.Join(" | ", Texts(f.Host.Top!).Take(5))); Check(ghosts.SequenceEqual([0, 1]), "ghosts on the road: " + string.Join(", ", ghosts)); Check(Texts(f.Host.Top!).First() == "New best", "a better run is no best"); float best = f.Career!.Data.BestTimes.Values.First(); _hands = Temper("poor").hands; await Press(Act.Accept); Check(f.Career.Data.BestTimes.Values.First() == best, "a worse run replaced the best"); await Press(Act.Back); Check(f.Host.Top is TrialScreen, $"Back leads to {At}");
    }
    /// <summary>Every kind of race in every class, on a different road each time.</summary>
    async Task EveryMode()
    {
        var c = await ToYard(); c.Data.TopClass = 3; c.Data.Courses = [.. SeasonPlan.CourseIds]; await Home(); if (!await Pick("Quick race")) return; int n = 0; _hands = Temper("good").hands;
        for (int m = 0; m < 3; m++)
        {
            for (int k = 0; k < 4 && _fail == ""; k++, n++)
            {
                if (!await To("go")) return; await Press(Act.Accept); if (!Check(f.Host.Top is FreeResultsScreen, $"no result but {At}")) return; var cfg = _last!.Sim.Config; Say($"{cfg.Course.Name}, {Front.Describe(cfg.Mode, cfg.Class, cfg.Course, cfg.Laps)}: {Texts(f.Host.Top!).First()} in {_last.Sim.Clock:0} s"); Check((int)cfg.Class == k, $"class {cfg.Class} in place {k}"); _kinds.Add((cfg.Mode, cfg.Class)); await Press(Act.Back);
                if (!await To("Course")) return; await Tap(Act.MenuRight); if (!await To("Class")) return; await Tap(Act.MenuRight);
            }
            if (m < 2) { if (!await To("Rules")) return; await Tap(Act.MenuRight); await Settle(); }
        }
        Check(_kinds.Count == 12, $"{_kinds.Count} kinds of race, not 12");
    }
    readonly HashSet<(RaceMode, SpeedClass)> _kinds = [];
    async Task TryPractice()
    {
        LessonDesk.Told = (t, at) => Say($"lesson at {at:0} s: {Words.Buttons(t)}"); if (!await Pick("Practice") || !await To("Company")) return; await Tap(Act.MenuRight); if (!await To("go")) return; _byHand = true; await Tap(Act.Accept); if (!await Until(() => f.Race?.View != null, "practice")) return; var h = f.Race!; await InRace(20); Say($"practice on {h.Request.Config.Course.Name} with {h.View.Sim.Craft.Length - 1} rivals, clock {h.View.Sim.Clock:0}"); h.View.FastForward(400); Check(!h.View.Sim.Over, "practice came to an end by itself"); await PauseAnd(-1); await Settle(); Check(f.Host.Top is PracticeScreen, $"leaving practice leads to {At}");
    }
    async Task Paint()
    {
        await ToYard(); if (!Check(f.Radio.Busy, "Marl has nothing to say in the yard")) return; await Pick("Settings"); await Pause(.5f); if (!Check(!f.Radio.Busy, "a radio line covers the settings")) return; await Press(Act.Back);
        var c = f.Career!; var tin = Paints.All.First(p => !c.Garage.Paints.Contains(p.Id)); if (!await Pick("Paint")) return; if (!await To(tin.Id)) return; await Press(Act.Accept); Check(c.Garage.Paint != tin.Id, "a paint not earned went on"); await Press(Act.Back);
        c.Garage.Paints.Add(tin.Id); if (!await Pick("Paint") || !await To(tin.Id)) return; await Press(Act.Accept); Check(c.Garage.Paint == tin.Id && f.Store.LoadProfile(f.Slot).Value!.Garage.Paint == tin.Id, "the paint is not on, or not saved"); Say($"painted {tin.Name}"); await Press(Act.Back);
        c.Garage.Scrap = 2000; if (!await Pick("Parts")) return; await Press(Act.PageRight); var p = c.Garage.Shop(c.Act).First(); if (!await To(p.Id)) return; await Press(Act.Accept); Check(c.Garage.Fit(p.Slot) == p, "a part was not bought"); await Press(Act.PageLeft); int had = c.Garage.Scrap; if (!await To(p.Slot.ToString())) return; await Press(Act.Extra); Check(f.Host.Top is AskScreen, "selling does not ask"); await Press(Act.MenuRight); await Press(Act.Accept); Check(c.Garage.Scrap == had + p.SellPrice && !c.Garage.Owned.Contains(p.Id), "a part was not sold"); Say($"bought {p.Name} for {p.Price}, sold it for {p.SellPrice}");
    }

    // ---------------------------------------------------------------- files
    string File(string name) => Path.Combine(ProjectSettings.GlobalizePath(f.SaveFolder), name);
    /// <summary>The same save as a later version of the game would write it.</summary>
    static byte[] Newer(byte[] b)
    {
        using var d = JsonDocument.Parse(b); var r = d.RootElement; string kind = r.GetProperty("kind").GetString()!, data = r.GetProperty("data").GetRawText(); int v = r.GetProperty("version").GetInt32() + 1; long seq = r.GetProperty("seq").GetInt64() + 1;
        return Encoding.UTF8.GetBytes($"{{\"kind\":\"{kind}\",\"version\":{v},\"seq\":{seq},\"sum\":\"{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{kind}|{v}|{seq}|{data}")))}\",\"data\":{data}}}");
    }
    /// <summary>One damaged file, a save from a newer version, and nothing left that can be read. Each is opened from the saves page and must be explained.</summary>
    async Task Files()
    {
        var c = await ToYard(); c.Garage.Scrap = 777; f.Save(); f.Save(); await Home(); string main = File("profile1.json"); var good = System.IO.File.ReadAllBytes(main); async Task<bool> Saves() { await Home(); await Pick("Season"); return await Pick("Saves"); }
        async Task Open(string what, Action hurt, string want) { if (_fail != "" || !await Saves()) return; hurt(); f.Host.Restyle(); await Frames(5); string line = string.Join(" | ", f.Host.Top!.Items().OfType<PlateButton>().Take(1).Select(b => b.Note)); await To("s1"); await Press(Act.Accept); string said = string.Join(" | ", Texts(f.Host.Top!)); Say($"{what}: list says \"{line}\". Then: {said}"); Check(said.Contains(want) || line.Contains(want), $"{what} is not explained: {said}"); }
        // Another program holds the save for a moment, at the start and between the list and the choice. The season must still be there after it lets go.
        foreach (bool late in new[] { false, true })
        {
            using (var held = new FileStream(main, FileMode.Open, System.IO.FileAccess.ReadWrite, FileShare.None))
            {
                if (late) { if (!await Saves()) return; } else await Home();
                Check(!f.OpenSlot(1) && f.Career == null, "a held save was opened"); f.Hub(); await Settle(); Check(f.Host.Top is SavesScreen, $"a held save leads to {At}"); if (!late) await Home();
            }
            if (_fail != "") return; if (late) { f.Host.Restyle(); await Frames(5); await To("s1"); await Press(Act.Accept); } else await Pick("Season"); for (int i = 0; i < 4 && f.Host.Top is AskScreen; i++) await Press(Act.Accept);
            f.Save(); Check(f.Host.Top is HubScreen && f.Career?.Garage.Scrap == 777 && f.Store.LoadProfile(1).Value?.Garage.Scrap == 777, $"a save that was held for a moment is lost, at {At}"); Say($"held {(late ? "at the choice" : "at the start")}: {f.Career?.Garage.Scrap} scrap still there"); if (_fail != "") return;
        }
        await Open("one bad file", () => System.IO.File.WriteAllText(main, "{ not a save"), "damaged"); await Press(Act.Accept); Check(f.Host.Top is HubScreen && f.Career?.Garage.Scrap == 777, $"the backup was not used, at {At}"); System.IO.File.WriteAllBytes(main, good);
        // A save that failed, and then the same save picked from the list.
        await Saves(); f.Career!.Garage.Scrap = 778; using (var held = new FileStream(main, FileMode.Open, System.IO.FileAccess.ReadWrite, FileShare.None)) Check(!f.Save(), "a held save was written"); await To("s1"); await Press(Act.Accept); Check(f.Host.Top is HubScreen && f.Career?.Garage.Scrap == 778 && f.Store.LoadProfile(1).Value?.Garage.Scrap == 778, $"changes that could not be saved at first are lost, at {At}"); f.Career!.Garage.Scrap = 777; f.Save(); if (_fail != "") return; good = System.IO.File.ReadAllBytes(main);
        await Open("a newer save", () => System.IO.File.WriteAllBytes(main, Newer(good)), "newer"); Check(f.Host.Top is SavesScreen, "a newer save was opened"); System.IO.File.WriteAllBytes(main, good);
        await Open("nothing readable", () => { foreach (var p in Directory.GetFiles(Path.GetDirectoryName(main)!, "profile1.*")) System.IO.File.WriteAllText(p, "?"); }, "damaged"); if (_fail != "") return; await Press(Act.Accept); Check(f.Host.Top is SavesScreen, "Leave it does not leave it"); await To("s1"); await Press(Act.Accept); await Press(Act.MenuRight); await Press(Act.Accept); Check(f.Host.Top is HubScreen && System.IO.File.Exists(main + ".damaged") | System.IO.File.Exists(File("profile1.damaged")), $"starting again did not work, at {At}");
        // Deleting the save in use, from the yard.
        if (_fail != "" || !await Pick("Saves")) return; await To("s1"); await Press(Act.Extra); await Press(Act.MenuRight); await Press(Act.Accept); Check(f.Host.Top is SavesScreen && f.Career == null, $"the save in use was not deleted, at {At}"); await Press(Act.Back); Check(f.Host.Top is TitleScreen && f.Host.Top.GetChildCount() > 0, $"Back from an empty slot leads to {At}");
    }
    /// <summary>Two halves of one test: change things, close the game, look again.</summary>
    async Task SetSettings()
    {
        if (!await Pick("Settings")) return; await Press(Act.PageRight); if (!await To("Music")) return; for (int i = 0; i < 3; i++) await Tap(Act.MenuLeft); await Press(Act.PageRight); await Press(Act.PageRight); if (!await To("Text size")) return; await Tap(Act.MenuRight); if (!await To("Colour-safe signs")) return; await Tap(Act.MenuRight); await Press(Act.PageRight); if (!await To("Rivals")) return; await Tap(Act.MenuLeft); if (!await To("Automatic throttle")) return; await Tap(Act.MenuRight); await Home(); Say("settings are " + Now());
    }
    static string Now() => $"music {Settings.Music:0.00}, text {Settings.TextScale:0.00}, colour-safe {Settings.ColourSafe}, rivals {Settings.Difficulty}, throttle {Settings.AutoAccelerate}";
    async Task KeptSettings() { await Frames(1); Say("settings are " + Now()); Check(Settings.Music < .7f && Settings.TextScale > 1.01f && Settings.ColourSafe && Settings.Difficulty == 0 && Settings.AutoAccelerate, "the settings were not kept: " + Now()); Check(!_seen.Contains(nameof(FirstRunScreen)), "the first run questions came back"); }
    /// <summary>The window is closed in the middle of a race.</summary>
    async Task LeaveInRace() { var c = await ToYard(); await Press(Act.Accept); await Press(Act.Accept); for (int i = 0; i < 12 && f.Host.Top is not HubScreen; i++) await Press(Act.Accept); Say($"leaves on night {c.Current} with {c.Garage.Scrap} scrap"); _byHand = true; await Press(Act.Accept); await Tap(Act.Accept); if (!await Until(() => f.Race?.View != null, "a race")) return; await InRace(5); Say("closes the window in a race"); }
    async Task BackAfterLeaving() { var c = await ToYard(); Say($"back on night {c.Current} with {c.Garage.Scrap} scrap"); Check(c.Data.RacesStarted > 0 && c.Data.Duel == null | c.Current > 1, "the season was not kept"); await Press(Act.Accept); await Press(Act.Accept); Check(_last?.Rows != null, "the race cannot be driven after all"); }
}
