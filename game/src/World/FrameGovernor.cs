using Godot;
namespace Sootline.Game;

/// <summary>
/// Decides the 3D resolution from how long the graphics card takes. No engine calls inside, so it can be tested with made-up numbers.
/// It goes down in one step sized to fit, and comes back one small step at a time, only after a long quiet spell and only if the next step is sure to fit.
/// The gap between "too slow" and "room to spare" is wider than any step, so it cannot swing. If a step up has to be taken back, the next try waits twice as long.
/// </summary>
public sealed class FrameGovernor
{
    /// <summary>One picture size. Each change makes the card set up new buffers, so changes are few.</summary>
    public const float Step = .05f; const int Window = 24; const float Slow = .96f, Aim = .84f, Room = .82f;
    readonly float[] _ms = new float[Window], _sorted = new float[Window]; int _n; int _hot; float _rest, _quiet, _patience = 5, _sinceUp = 999;
    /// <summary>Share of the player's own resolution, Floor to 1.</summary>
    public float Scale { get; private set; } = 1;
    public float Floor = .6f;
    /// <summary>Typical milliseconds of the last full window. 0 before there is one.</summary>
    public float Typical { get; private set; }
    public void Reset(float scale = 1) { Scale = scale; _n = _hot = 0; _rest = _quiet = 0; _patience = 5; _sinceUp = 999; Typical = 0; }

    /// <summary>One drawn frame. ms is the card's own time, budget what it may take. True when Scale changed.</summary>
    public bool Frame(float dt, float ms, float budget)
    {
        // A hitch says nothing about resolution.
        if (dt > .2f || ms <= 0) return false; _rest -= dt; _sinceUp += dt; _quiet += dt; _ms[_n++] = ms; if (_n < Window) return false; _n = 0;
        // The slower half counts, but not the two worst frames.
        _ms.CopyTo(_sorted, 0); Array.Sort(_sorted); float sum = 0; for (int i = Window / 2; i < Window - 2; i++) sum += _sorted[i]; Typical = sum / (Window / 2 - 2);
        if (_rest > 0) { _quiet = 0; return false; }
        if (Typical > budget * Slow)
        {
            _quiet = 0; if (++_hot < 2 && Typical < budget * 1.4f || Scale <= Floor) return false;
            if (_sinceUp < 25) _patience = MathF.Min(120, _patience * 2);
            // Most of the work follows the number of pixels, some does not.
            float want = Scale * MathF.Sqrt(budget * Aim / Typical); return Set(MathF.Max(MathF.Max(want, Scale - .2f), Floor), 1.2f);
        }
        _hot = 0; float next = MathF.Min(1, Scale + Step), k = next / Scale;
        if (Scale >= 1 || Typical * k * k > budget * Room) { _quiet = 0; return false; }
        if (_quiet < _patience) return false; _sinceUp = 0; return Set(next, 1.2f);
    }
    bool Set(float s, float rest) { s = MathF.Max(Floor, MathF.Floor(s / Step + .001f) * Step); _hot = 0; _quiet = 0; _rest = rest; if (MathF.Abs(s - Scale) < .01f) return false; Scale = s; return true; }
}

/// <summary>
/// First launch: finds the picture quality this machine can hold. It runs behind the curtain of the first race, on the real scene, by timing the card
/// at High, then Medium, then Low until one fits. The result goes into the player's settings and is never measured again unless they ask.
/// </summary>
public sealed class QualityProbe
{
    const int Settle = 4, Take = 10; int _frame; readonly List<float> _ms = []; double _spent;
    public bool Done { get; private set; }
    /// <summary>One drawn frame. crisp is the picture's height in units of 1080 lines. Changes quality through set and returns true when the choice stands.</summary>
    public bool Frame(float dt, float ms, float budget, int quality, float crisp, Action<int, float> set)
    {
        if (Done) return true; _spent += dt;
        if (++_frame > Settle && ms > 0) _ms.Add(ms);
        bool late = _spent > 6; if (_ms.Count < Take && !late && _frame < 60) return false;
        // A driver that keeps no time leaves the player's settings alone. The governor still helps.
        if (_ms.Count < 3) { Done = true; return true; }
        _ms.Sort(); float typical = _ms[_ms.Count * 2 / 3], share = typical / (budget * .80f); _ms.Clear(); _frame = 0;
        float fits = MathF.Floor(MathF.Sqrt(1 / share) * 20 + .001f) / 20, scale = Math.Clamp(fits, .5f, 1);
        // A softer picture at the same quality beats losing shadows, as long as about 1080 lines are left. Below that, step down and measure again.
        if (share <= 1 || fits * crisp >= (quality < 2 ? .85f : 1) || quality == 0 || late) { Done = true; set(quality, scale); return true; }
        set(quality - 1, 1); return false;
    }
}
