using Godot;
using Sootline.Core;
using Sootline.Net;
namespace Sootline.Game;

/// <summary>
/// Real games against each other, each in a process of its own: --walk net --role host or join, --people 3, --name Ann. They find each other by the search, as people
/// would, and run in real time because the network does. Every machine prints the tables it saw; tools/walk.sh compares them.
/// --picture folder saves what is on screen at the interesting moments.
/// </summary>
public partial class Walk
{
    int _pic; float _worst; int _late, _frames9;
    async Task Net()
    {
        bool host = args.Get("role", "host") == "host"; int people = (int)args.Num("people", 2), races = (int)args.Num("races", 2); string name = args.Get("name", host ? "Ann" : "Bob"); _byHand = true; f.Quick = false; SettingsFile.NetName = name; SettingsFile.NetPilot = args.Get("pilot", "seven");
        if (!await To("LAN and internet")) return; await Tap(Act.Accept); await Settle(); if (f.Host.Top is not NetScreen) { _fail = "no page for the network"; return; }
        if (host) { await Snap("find"); if (!await To("Host a game")) return; await Tap(Act.Accept); await Settle(); if (f.Net.Host == null) { _fail = "the game did not open"; return; } Say("code " + new JoinCode(System.Net.IPAddress.Loopback, f.Net.Host.Port, f.Net.Host.Key)); if (!await To("Laps")) return; await Tap(Act.MenuRight); Check("one lap", f.Net.Host.State.Rules.Laps == 1); }
        else
        {
            if (args.Has("code")) { await Settle(); if (!f.Net.Join(args.Get("code", ""))) { _fail = "the code was not understood"; return; } }
            else {
                if (!await Until(() => f.Net.Finder?.Games.Count > 0, "a game to be found", 90)) return; await Settle(); await Snap("found"); if (!await To("g" + f.Net.Finder!.Games[0].Id)) return; await Tap(Act.Accept);
            }
        }
        if (!await Until(() => f.Host.Top is LobbyScreen && f.Net.Room is { } r && r.State.People.Count == people, "the lobby", 90)) return; await Settle(); Check("our name is there", f.Net.Room!.Mine!.Name == name); if (host) await Snap("lobby");
        for (int n = 1; n <= races && _fail == ""; n++)
        {
            if (host) { if (!await Until(() => f.Net.Room!.State.People.All(p => p.Id == 0 || p.Ready), "everyone to be ready", 60)) return; if (n == 2) Owe(); if (!await To("go")) { Say("focus: " + string.Join(", ", f.Host.Top!.Items().Select(i => i.Key)) + " at " + f.Host.Top.Focus?.Key); return; } await Tap(Act.Accept); } else { await To("go"); await Tap(Act.Accept); if (n == 1) { await Frames(20); await Snap("lobby"); } }
            await Drive9($"race {n}", n == 1); if (_fail != "") return; if (!await Until(() => f.Host.Top is NetResultsScreen, "the results", 60)) return; await Frames(90); await Settle(); Say($"table {n}: {Table9()}"); await Snap("results"); await To("go"); await Tap(Act.Accept);
            if (!await Until(() => f.Host.Top is LobbyScreen or NetBackingScreen && !f.Host.Frozen, "the next page", 60)) return; if (f.Host.Top is NetBackingScreen) await Settle9();
        }
        if (_fail != "") return; Say($"at the end: {Table9()}"); if (args.Get("part", "leave") == "stay") { await Until(() => f.Net.Room == null, "the host to close", 60); await Settle(); Check("the player is told", f.Host.Top is AskScreen); await Snap("closed"); return; }
        if (host) { await Frames(60); await Tap(Act.Back); await Settle(); await Tap(Act.MenuDown); if (f.Host.Top is AskScreen) { await Tap(Act.MenuRight); await Tap(Act.Accept); } await Until(() => f.Net.Room == null, "the game to close", 10); await Settle(); Check("back where games are found", f.Host.Top is NetScreen); }
        else { await Until(() => f.Net.Room == null, "the host to close", 60); await Settle(); Check("the player is told", f.Host.Top is AskScreen); }
    }
    /// <summary>Puts an old debt in the book, so that the next race ends in a duel.</summary>
    void Owe() { var n = f.Net.Host!.Night!; n.Book.Set(n.Seats[1].Id, n.Seats[0].Id, 5); }
    string Table9() { var n = f.Net.Room!.Night!; return string.Join(", ", n.Table.Table().Select(r => $"{r.Id} {r.Points}")) + ". " + string.Join(", ", n.Book.Debts.OrderBy(d => d.From + d.To).Select(d => $"{d.From}>{d.To} {d.Marks}")); }
    async Task Drive9(string what, bool first)
    {
        if (!await Until(() => f.Race?.View != null && f.Race.Racing, what, 200)) return; var h = f.Race!; var v = h.View; var net = h.Request.Net!; v.AutoDrive = true; var me = v.Panes[0]; _worst = 0; _late = _frames9 = 0; int ticks = 0; v.Presented += _ => { _frames9++; if (net.Guest is { } g) { if (g.Waiting) _late++; } }; v.Ticked += _ => ticks++; Check($"{what}: one pane", v.Panes.Length == (net.Seat < 0 && v.Sim.Config.Mode == RaceMode.Duel ? 2 : 1));
        if (!await Until(() => f.Race != h || v.Sim.Clock > 4, $"{what} to start", 60)) return; await Snap("race");
        if (first) { await Tap(Act.Pause); await Frames(20); float c = v.Sim.Clock; await Frames(30); Check($"{what}: the menu does not stop it", v.Sim.Clock > c && net.Menu); await Snap("menu"); await Tap(Act.Back); await Frames(10); Check($"{what}: hands on again", !net.Menu); }
        await Until(() => f.Race != h || v.Sim.Clock > 20, what, 60); if (f.Race == h) await Snap("later"); await Until(() => f.Race != h, $"{what} to end", 400); Say($"{what}: {ticks} ticks, {_frames9} frames" + (net.Guest is { } q ? $", {q.Repairs} repairs, {_late} frames waiting, trip {net.Trip * 1000:0.0} ms" : "")); if (net.Guest is { } z) Check($"{what}: no repairs", z.Repairs == 0);
    }
    async Task Settle9()
    {
        await Frames(40); var r = f.Net.Room!; await Snap("backing"); string me = r.Mine!.Key; if (r.Night!.CanBet(me)) { await To("bet" + r.Night.Duel!.Owed); await Tap(Act.Accept); } else { await To("go"); await Tap(Act.Accept); }
        await Drive9("duel", false); if (_fail != "") return; if (!await Until(() => f.Host.Top is NetSpoilsScreen && !f.Host.Frozen, "the spoils", 60)) return; await Frames(60); await Snap("spoils"); if (r.State.Duel is { Settled: false } d && d.Winner == me) await Tap(Act.Accept); await Until(() => r.State.Duel is not { Settled: false }, "the part", 30); await Frames(20); Say($"duel: {r.State.Duel?.Winner} takes {r.State.Duel?.Part}. {Table9()}"); await To("go"); await Tap(Act.Accept); await Until(() => f.Host.Top is LobbyScreen, "the lobby", 40); await Settle();
    }
    async Task Snap(string what)
    {
        if (!args.Has("picture")) return; await Frames(12); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{args.Get("picture", "")}/{args.Get("name", "Ann")}_{_pic++:00}_{what}.png");
    }
}
