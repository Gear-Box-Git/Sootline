using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Walks in odd orders: leaving a race that friends started, racing an act's last night twice, and going back to an ending.</summary>
public partial class Walk
{
    async Task JoinBoth() { await Tap(Left, Act.Accept); await Frames(20); await Tap(Right, Act.Accept); await Frames(30); await Tap(Left, Act.Accept); await Tap(Right, Act.Accept); }
    /// <summary>Two on one keyboard leave a race. The join page must take them again, for a quick race and for a duel.</summary>
    async Task JoinAgain()
    {
        foreach (string kind in new[] { "Quick race", "Duel" })
        {
            _byHand = true; if (!await Pick(kind) || !await To("People")) return; await Tap(Act.MenuRight); await Settle(); if (!await To("go")) return; await Press(Act.Accept);
            for (int i = 1; i <= 2; i++)
            {
                if (!Check(f.Host.Top is JoinScreen, $"{kind}: no join page but {At}")) return; await JoinBoth(); if (!await Until(() => f.Race?.View != null, $"{kind}, start {i}", 30)) return;
                await InRace(2); await PauseAnd(-1); await Settle(); Say($"{kind} left {i}, at {At}");
            }
            // Nobody has a place now, so it is the bare Escape key that leaves.
            foreach (bool d in new[] { true, false }) { Input.ParseInputEvent(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = d }); await Frames(4); } await Settle(); if (!Check(f.Host.Top is QuickScreen, $"{kind}: Back from the empty join page leads to {At}")) return; await To("People"); await Tap(Act.MenuLeft); await Settle(); await Home(); if (_fail != "") return;
        }
    }
    /// <summary>Night 5 ends act 1. Raced twice, the page for act 2 must still come. After the season its ending can be seen again.</summary>
    async Task ActAgain()
    {
        var c = await ToYard(); for (int i = 1; i < 5; i++) c.Data.Events[i.ToString()] = new() { Done = true, BestPlace = 3 }; c.Data.DuelRest = 99; f.Hub(); await Settle(); _hands = Temper("ace").hands; bool saw = false; f.Host.Changed += () => saw |= f.Host.Top is ActScreen;
        await Press(Act.Accept); for (int i = 0; i < 5 && c.Act < 2 && _fail == ""; i++) { if (f.Host.Top is ResultsScreen) await Pick("again"); else await Press(Act.Accept); c.Data.Duel = null; } if (!Check(c.Act == 2 && f.Host.Top is ResultsScreen, $"night 5 was not won, at {At}")) return; int raced = _races; for (int i = 0; i < 2 && _races == raced; i++) if (!await Pick("again")) return; // The first press may only finish the counting.
        Check(_races == raced + 1, "night 5 was not raced again");
        if (!Check(!saw && f.Host.Top is ResultsScreen, $"no second result but {At}")) return; for (int i = 0; i < 2 && f.Host.Top is ResultsScreen; i++) await Pick("next"); Check(saw && f.Host.Top is ActScreen, $"the page of act 2 was lost, at {At}"); await Press(Act.Accept); Check(f.Host.Top is HubScreen, $"the act page leads to {At}"); if (_fail != "") return;
        for (int i = 5; i <= 16; i++) c.Data.Events[i.ToString()] = new() { Done = true, BestPlace = 1 }; c.Data.SeasonWon = true; c.Data.Ending = Ending.Balanced; f.Hub(); await Settle(); if (!await Pick("See the ending again")) return; Check(f.Host.Top is EndingScreen, $"no ending but {At}"); for (int i = 0; i < 30 && f.Host.Top is EndingScreen && _fail == ""; i++) { await Press(Act.Accept); await Frames(12); } Check(f.Host.Top is HubScreen, $"the ending leads to {At}");
    }
}
