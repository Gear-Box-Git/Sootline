using System.Reflection;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Developer stage for HUD states: --huddemo n, with --hudbg bright|dark|path for contrast checks, --textscale 1.5 and --safe.
/// It writes to the simulation, which nothing else in the game may do. It never runs without the switch.
/// </summary>
sealed class HudDemo
{
    readonly Hud _h; readonly int _n; int _frame; Rocket? _rocket; readonly HudCorners _corners; readonly HudCentre _centre; readonly HudWorld _world;
    public HudDemo(Hud h, LaunchArgs a)
    {
        _h = h; a.Comfort(); _n = (int)a.Num("huddemo", 1); Settings.TextScale = a.Num("textscale", Settings.TextScale); Settings.ColourSafe |= a.Has("safe");
        _corners = h.GetChildren().OfType<HudCorners>().First(); _centre = h.GetChildren().OfType<HudCentre>().First(); _world = h.GetChildren().OfType<HudWorld>().First();
        if (!a.Has("hudbg")) return;
        string bg = a.Get("hudbg", ""); Control c = bg is "bright" or "dark" ? new ColorRect { Color = bg == "bright" ? new("efe6cf") : new("0d0c0a") } : new TextureRect { Texture = ImageTexture.CreateFromImage(Image.LoadFromFile(bg)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
        c.SetAnchorsPreset(Control.LayoutPreset.FullRect); h.AddChild(c); h.MoveChild(c, 0);
    }
    static void Force(object o, string p, object v) => o.GetType().GetField($"<{p}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(o, v);
    static readonly string[] Lines = ["That’s your paint down my side. You still owe me an engine.", "Hold still. I have you covered.", "The storm chose you. I only watched."];

    /// <summary>Sets the scene for this frame and returns the time step, stretched so a still shows settled animation.</summary>
    public float Stage(float dt)
    {
        var me = _h.Me; var sim = _h.Sim; bool first = _frame++ == 0; var rival = sim.Craft[(me.Index + 1) % sim.Craft.Length]; var second = sim.Craft[(me.Index + 2) % sim.Craft.Length];
        // Six quick frames, then a slow hold, so late captures still land inside every card's life.
        dt = _frame < 6 ? .13f : .005f;
        void Put(Craft c, float ahead, float side) { var f = sim.Course.Main.At(me.S + ahead); c.Pos = f.Pos + f.Right * (me.Lat + side) + f.Up * 1.3f; c.Fwd = f.Fwd; c.Up = f.Up; c.Vel = me.Vel; c.S = me.S + ahead; c.Lat = me.Lat + side; c.RouteId = 0; c.State = CraftState.Racing; }
        void Load(params PadKind[] k) { me.DropShots(); foreach (var x in k) me.TryLoad(x); }
        me.ShieldTank = me.ShieldCapacity * .42f; me.TurboTank = me.TurboCapacity * .66f;
        if (_n is not 9 and not 10) Put(rival, 34, -4); if (_n is not 9 and not 10) Put(second, 62, 6);
        switch (_n)
        {
            case 1: Load(PadKind.Hound, PadKind.Slug, PadKind.Slug); break;
            case 2 or 3 or 4:
                Load(PadKind.Slug); if (_rocket == null || !sim.Rockets.Contains(_rocket)) sim.Rockets.Add(_rocket = new Rocket(sim.Craft.Length) { Id = 9000 + me.Index, Kind = PadKind.Hound, Owner = _n == 4 ? rival.Index : second.Index, Target = me.Index, Aim = me.Index });
                float t = _n == 2 ? .85f : _n == 3 ? .12f : .45f; if (_n != 4) Put(second, -40, 5); _rocket.Target = me.Index; _rocket.Age = 0; _rocket.TimeToTarget = _rocket.Impact[me.Index] = t; _rocket.Pos = me.Pos + (_n == 4 ? me.Fwd : -me.Fwd) * (60 * t + 5) + me.Right * 9 * (_n == 4 ? -1 : 1) * t; _rocket.Vel = (_n == 4 ? -me.Fwd : me.Fwd) * 60; _rocket.S = me.S; break;
            case 5: Load(PadKind.Slug, PadKind.Hound); if (first) { _h.ShowRadio("vex", Lines[0], true); _h.ShowMark("vex", "you scraped their paint", 1); _h.ShowMark("hob", "you shielded them", -1); } break;
            case 6 or 7 or 8:
                foreach (var c in sim.Craft) Force(c, "HasMast", true);
                me.Charged = _n != 8; me.ChargeLeft = _n == 6 ? 7.4f : 2.6f; if (_n == 7) { Put(rival, 18, 2); me.ChargeFrom = second.Index; rival.Protect = 0; } else Put(rival, 34, 2);
                if (_n == 8) { rival.Charged = true; rival.ChargeLeft = 4; if (first) _centre.Passed(rival.Index); } if (first && _n == 6) _h.ShowRadio("quill", Lines[2], false); break;
            case 9: me.State = CraftState.Wrecked; me.StateTime = 1.7f; me.Hull = 0; me.Vel = default; _centre.WreckedBy = rival.Index; break;
            case 10: if (first) { me.FinishTime = 151.42f; me.BestLap = 48.27f; me.Finished = true; me.FinishedCharged = true; me.State = CraftState.Finished; _centre.Finish(); } me.Place = 3; break;
            case 11: _corners.DemoSwell = 2; _world.DemoGate((sim.Course.Main.At(me.S + 60).Pos + me.Right * 200).G()); if (first) _h.Warn("Gate missed. You are slowed"); break;
            case 12: me.Hull = 25; me.ShieldTank = 0; me.ShieldLocked = true; me.TurboTank = 0; me.Fwd = -sim.Course.Main.At(me.S).Fwd; break;
            case 13: _h.SetTag(rival.Index, _h.Names[rival.Index] + " owes you 2", rival.Player >= 0 ? Ui.PlayerColour(rival.Player) : Ui.Red); if (first) _h.Warn("Player 1 is coming for you"); break;
            case 14: if (first) _h.ShowPrompt("Hold {accelerate} to go. Tap {turbo} on the straights", 9); Load(PadKind.Slug, PadKind.Slug); if (first) _corners.Loaded(); break;
            case 15: Force(sim.Config, "Mode", RaceMode.Elimination); (sim.Order[^1], sim.Order[Array.IndexOf(sim.Order, me.Index)]) = (me.Index, sim.Order[^1]); me.Place = sim.Craft.Length; break;
            case 16: if (first) { _h.Splash("48.27", "Best lap, 0.41 faster", 3); } break;
            case 17: if (first) _h.Splash("Final lap", "0.32 off your best", 3); me.SlamCd = 1.6f; break;
            case 18: if (first) PlayerInput.OnPadDemo(); break;
            case 19: _centre.DemoStrike = .7f; break;
            case 20: if (first) _world.Perfect(); break;
            // The storm at its busiest: a charge just passed on as the last lap begins.
            case 21: foreach (var c in sim.Craft) Force(c, "HasMast", true); rival.Charged = true; rival.ChargeLeft = 4; if (first) { _centre.Passed(rival.Index); _h.Splash("Final lap", "3.26 off your best", 2.8f); _h.ShowNote(_h.Names[second.Index], "passed you a live charge", true); } break;
            case 22: if (first) { _h.ShowNote(_h.Names[rival.Index], "went into the wall. That hurt more", false); _h.Warn($"{_h.Names[second.Index]} is coming for you"); } break;
            case 23: if (first) _h.ShowPoints(2, $"{_h.Names[rival.Index]} paid back. 1 to go. Turbo"); _h.SetTag(rival.Index, _h.Names[rival.Index] + " owes you 1", rival.Player >= 0 ? Ui.PlayerColour(rival.Player) : Ui.Red); break;
            case 24: if (first) { _h.ShowRadio("vex", Lines[0], true); _h.Splash("Final lap", "3.26 off your best", 2.8f); _h.Warn("Gate missed. You are slowed"); } break;
        }
        return dt;
    }
}
