using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Puts radio lines on air one at a time: card, garbled voice and dipped music start together. One line may wait. An urgent
/// line takes the waiting place from small talk, and nothing waits long enough to be about something forgotten.
/// </summary>
public sealed class RadioDesk(Hud hud)
{
    const float Patience = 5, Breath = .9f;
    struct Waiting { public string Who, Text; public int Score; public bool Urgent, Cut; public float Age; }
    Waiting _next; bool _has; float _busy;
    /// <summary>Seconds a card stays up. Same sum as the HUD's, so voice and card end together.</summary>
    public static float CardTime(string text) => 2.4f + text.Length * .055f;
    /// <summary>cut takes the air at once, whoever is talking. For the one entrance that cannot wait.</summary>
    public void Say(string pilot, string text, int score, bool urgent = false, bool cut = false)
    {
        if (cut) _busy = 0; else
        if (_has && (_next.Cut || _next.Urgent && !urgent)) return;
        _next = new() { Who = pilot, Text = text, Score = score, Urgent = urgent, Cut = cut }; _has = true;
    }
    public void Frame(float dt)
    {
        _busy -= dt; if (!_has) return; _next.Age += dt;
        if (_next.Age > Patience && !_next.Urgent) { _has = false; return; }
        // While a live charge burns on this craft the dial has the driver's whole attention.
        if (_busy > 0 || hud.Me.Charged || hud.Me.State == CraftState.Wrecked && !_next.Urgent) return;
        _has = false; hud.ShowRadio(_next.Who, _next.Text, _next.Score > 0, _next.Cut); float t = CardTime(_next.Text);
        AudioDirector.Radio(_next.Who, -Math.Sign(_next.Score), Math.Min(t - 1.2f, .5f + _next.Text.Length * .052f)); _busy = t + Breath;
    }
}
