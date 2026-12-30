using System.Text.RegularExpressions;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Everything that matters only now. Items flow down from the top centre in a fixed order, so nothing ever overlaps:
/// start lights or charge dial, radio card, notices, then the big splash. Prompts sit at the bottom, "who and why" cards at the side.
/// </summary>
public partial class HudCentre : Control
{
    readonly Hud _h; float _t; bool _drew;
    readonly Rect2[] _busy = new Rect2[12]; int _busyN;
    /// <summary>Spots taken by things that matter now. Labels in the scene keep clear of them.</summary>
    internal ReadOnlySpan<Rect2> Busy => _busy.AsSpan(0, _busyN);
    void Mark(Rect2 r) { if (_busyN < _busy.Length) _busy[_busyN++] = r; }
    void Mark(float cx, float y, float w, float h) => Mark(new Rect2(cx - w * .5f, y, w, h));
    Hud.Metrics M => _h.M;
    public HudCentre(Hud h) { _h = h; SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }

    // Splash
    string _big = "", _small = ""; float _splashAge = 99, _splashLife = 1;
    public void Splash(string big, string small, float life) { _big = big; _small = small; _splashAge = 0; _splashLife = life; }
    // Notice
    string _warn = ""; float _warnAge = 99;
    public void Warn(string s) { if (s == _warn && _warnAge < 2.4f) { _warnAge = Mathf.Min(_warnAge, .3f); return; } _warn = s; _warnAge = 0; }
    public bool WrongWay; public int WreckedBy = -1;
    // Start and finish
    bool _hold;
    bool _aside;
    float _goAge => _h.Sim.Started ? _h.Sim.Clock : 99; float _finishAge = -1; string _finTime = "", _finBest = "";
    public void Finish() { _finishAge = 0; _finTime = Ui.Clock(_h.Me.FinishTime); _finBest = Ui.Clock(_h.Me.BestLap); }
    // Charge
    int _passedTo = -1; float _passAge = 99, _dialIn; string _passText = "", _fromText = ""; int _fromKey = -2, _lockKey = -2; string _lockText = "";
    public void Passed(int to) { _passedTo = to; _passAge = 0; _passText = "Passed to " + _h.Names[to]; }

    /// <summary>Drops everything momentary. Used when the race jumps in time.</summary>
    public void Clear() { _splashAge = _warnAge = _passAge = 99; _queue.Clear(); _card = null; foreach (var n in _notes) n.Age = 99; }

    // Radio
    sealed record Card(string Name, string Line, bool Hostile, Texture2D? Face, float Life);
    readonly Queue<(Card card, float at)> _queue = new(); Card? _card; float _cardAge;
    static readonly Dictionary<string, Texture2D?> Faces = [];
    static Texture2D? Face(string id)
    {
        if (Faces.TryGetValue(id, out var t)) return t;
        string p = $"res://assets/textures/portraits/{id}.png"; return Faces[id] = ResourceLoader.Exists(p) ? GD.Load<Texture2D>(p) : null;
    }
    /// <summary>cut drops the card that is up and any behind it.</summary>
    public void Radio(string id, string line, bool hostile, bool cut = false)
    {
        if (cut) { _queue.Clear(); _card = null; }
        // Three waiting is already a minute of talk; the oldest unheard line gives way.
        while (_queue.Count >= 3) _queue.Dequeue();
        _queue.Enqueue((new Card(Pilots.Get(id).Name, $"“{line}”", hostile, Face(id), 2.4f + line.Length * .055f), _t));
    }

    // Who and why
    sealed class Note { public string Who = "", Why = "", Score = ""; public bool Hostile; public float Age = 99; }
    readonly Note[] _notes = [new(), new(), new()];
    const float NoteLife = 3.4f;
    public void Toast(string who, string why, bool hostile, int delta)
    {
        // Newest first. Compact panes show one.
        (_notes[0], _notes[1], _notes[2]) = (_notes[2], _notes[0], _notes[1]);
        var n = _notes[0]; n.Who = who; n.Why = why; n.Hostile = hostile; n.Age = 0; n.Score = delta == 0 ? "" : delta > 0 ? $"+{delta}" : $"−{-delta}";
    }

    // Prompt with inline buttons
    readonly record struct Bit(string Text, bool Key);
    string _prompt = ""; float _promptLeft, _promptAge; readonly List<Bit> _bits = []; int _bitsVersion = -1;
    public void Prompt(string s, float seconds) { if (s != _prompt) _promptAge = 0; _prompt = s; _promptLeft = s == "" ? 0 : seconds; _bitsVersion = -1; }
    [GeneratedRegex(@"\{(\w+)\}")] private static partial Regex Braces();
    void ParsePrompt()
    {
        if (_bitsVersion == PlayerInput.Version) return;
        _bitsVersion = PlayerInput.Version; _bits.Clear(); int at = 0;
        foreach (Match m in Braces().Matches(_prompt))
        {
            if (m.Index > at) _bits.Add(new(_prompt[at..m.Index], false)); at = m.Index + m.Length;
            string w = m.Groups[1].Value; int who = _h.Device;
            if (w == "steer")
            {
                // One stick, or two keys.
                string l = PlayerInput.Glyph(who, Act.SteerLeft), r = PlayerInput.Glyph(who, Act.SteerRight);
                if (l.EndsWith(" left") && r == l[..^5] + " right") _bits.Add(new(l[..^5].ToLowerInvariant(), true)); else { _bits.Add(new(l, true)); _bits.Add(new(" and ", false)); _bits.Add(new(r, true)); }
                continue;
            }
            _bits.Add(Enum.TryParse<Act>(w, true, out var a) ? new(PlayerInput.Glyph(who, a), true) : new(w, false));
        }
        if (at < _prompt.Length) _bits.Add(new(_prompt[at..], false));
    }
    public bool PromptUp => _promptLeft > 0;
    public void Reflow() => QueueRedraw();

    // ---------------------------------------------------------------- time
    bool DialOn => _h.Me.Charged || _passAge < 2f || StruckIn >= 0;
    internal float DemoStrike = -1;
    float StruckIn => DemoStrike >= 0 ? DemoStrike : _h.Sim.PendingStrike is var (c, t) && c == _h.Me.Index ? Mathf.Max(0, t) : -1;
    public void Present(float dt)
    {
        _t += dt; _splashAge += dt; _warnAge += dt; _passAge += dt; if (_finishAge >= 0) _finishAge += dt;
        // A small pane has room for the dial and one more line. The lap goes first, the note waits its turn.
        _hold = _h.Compact && DialOn && _splashAge < _splashLife; foreach (var n in _notes) if (!_hold || n.Age >= NoteLife) n.Age += dt;
        if (_promptLeft > 0) { _promptLeft -= dt; _promptAge += dt; }
        _dialIn = DialOn ? Mathf.MoveToward(_dialIn, 1, dt * 7) : 0;
        // Small panes cannot hold the dial and a card, and the dial is what kills you.
        bool hold = _h.Compact && DialOn;
        if (_card != null && !hold && (_cardAge += dt) > _card.Life) _card = null;
        while (_card == null && !hold && _queue.Count > 0) { var (c, at) = _queue.Dequeue(); if (_t - at < 12) { _card = c; _cardAge = 0; _aside = false; } }
        // On the grid and beside the goal card the radio keeps left, so that the road, the lamps and the goal all stay in view.
        if (_h.Panes == 1 && (!_h.Sim.Started || _h.GoalUp)) _aside = true;
        bool any = !_h.Sim.Started || _goAge < 1.2f || DialOn || _card != null || _warnAge < 2.4f || WrongWay || _splashAge < _splashLife || _promptLeft > 0 || _finishAge >= 0 || _notes[0].Age < NoteLife || _notes[1].Age < NoteLife || _notes[2].Age < NoteLife
            || _h.Me.State is CraftState.Wrecked or CraftState.Eliminated || _h.Me.StuckTime > .7f || _h.InDanger() || _h.Race.PadGone || EndsIn <= 15;
        if (any || _drew) QueueRedraw(); else _busyN = 0; _drew = any;
    }

    // ---------------------------------------------------------------- drawing
    static float Ease(float x) { x = Mathf.Clamp(x, 0, 1); return 1 - (1 - x) * (1 - x) * (1 - x); }
    static float Fade(float age, float life, float rise = .12f, float fall = .3f) => Mathf.Clamp(Mathf.Min(age / rise, (life - age) / fall), 0, 1);
    public override void _Draw()
    {
        _busyN = 0; var s = _h.Safe; float cx = Size.X * .5f, y = s.Position.Y - (_h.Compact ? 4 : 8);
        var me = _h.Me;
        if (!_h.Sim.Started || _goAge < 1.1f) y = DrawLights(cx, y);
        if (DialOn) y = DrawDial(cx, y);
        if (_card != null && !(_h.Compact && DialOn)) y = DrawCard(cx, y);
        if (_h.Compact) y = _hold ? y : DrawNotesCompact(cx, y); else DrawNotes(_card != null && !(_h.Panes == 1 && DialOn) ? y + 10 : 0);
        y = DrawNotices(cx, y + M.Tag * .4f);
        if (_finishAge >= 0 || me.State == CraftState.Eliminated) DrawFinish(cx);
        else if (me.State == CraftState.Wrecked) DrawWreck(cx);
        else if (_splashAge < _splashLife) DrawSplash(cx, y);
        if (_promptLeft > 0) DrawPrompt(cx);
        if (_h.Race.PadGone) DrawPadLost(cx);
    }

    float DrawLights(float cx, float y)
    {
        // Three lamps fill, then all turn at once. Position and count carry the signal, not only colour.
        float clock = _h.Sim.Clock, r = M.Dial * .36f, gap = r * 2.7f, a = _h.Sim.Started ? Fade(_goAge, 1.1f, .01f, .35f) : 1; bool go = _h.Sim.Started;
        int lit = go ? 3 : Mathf.Clamp(4 - Mathf.CeilToInt(-clock), 0, 3); var box = new Rect2(cx - gap * 1.72f, y, gap * 3.44f, r * 3.1f);
        Ui.Plate(this, box, Ui.PanelColor with { A = .93f * a }); Mark(box);
        for (int i = 0; i < 3; i++)
        {
            var p = new Vector2(cx + (i - 1) * gap, box.GetCenter().Y); bool on = i < lit; var c = go ? Ui.Ally : Ui.Amber;
            if (on) DrawCircle(p, r * 1.25f, c with { A = .22f * a }, true, -1, true);
            DrawCircle(p, r, on ? c with { A = a } : new Color(.2f, .19f, .17f, a), true, -1, true);
            DrawArc(p, r * 1.02f, 0, Mathf.Tau, 40, Ui.Bone with { A = (on ? .9f : .25f) * a }, r * .1f, true);
        }
        if (go) { int size = Ui.PxBig(M.Splash * 1.5f); Ui.WriteMid(this, Ui.Stencil, "Go", new(cx, box.End.Y + size * .7f), size, Ui.Bone with { A = a }); }
        else if (clock > -3.05f)
        {
            int n = Mathf.CeilToInt(-clock), size = Ui.PxBig(M.Splash * 1.5f); float f = -clock - (n - 1);
            Ui.WriteMid(this, Ui.Stencil, Digits[Mathf.Clamp(n, 0, 9)], new(cx, box.End.Y + size * .7f), size, Ui.Bone with { A = Mathf.Clamp(f * 2.5f, 0, 1) });
        }
        return box.End.Y + (go ? 0 : M.Splash * 2f);
    }
    static readonly string[] Digits = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];

    float DrawDial(float cx, float y)
    {
        var me = _h.Me; float R = M.Dial, strike = StruckIn; var c = new Vector2(cx, y + R); int cap = Ui.Px(M.Tag);
        bool mine = me.Charged, warn = !mine && strike >= 0; float left = mine ? me.ChargeLeft : _passedTo >= 0 ? _h.Sim.Craft[_passedTo].ChargeLeft : 0;
        if (warn) left = strike;
        bool hot = mine && left <= 3; float beat = Settings.ReducedFlash ? 0 : hot ? 1 - left % 1 : warn ? Mathf.PosMod(_t * 3, 1) : 0;
        Mark(cx, y, R * 2.2f, R * 2 + cap * 2.4f);
        var ring = hot ? Ui.RedText : Ui.Violet; float a = mine || warn ? 1 : Fade(_passAge, 2, .01f, .4f), k = .6f + .4f * Ease(_dialIn);
        DrawCircle(c + new Vector2(0, 4), R * k * 1.02f, new Color(0, 0, 0, .3f * a), true, -1, true);
        DrawCircle(c, R * k, new Color(.09f, .1f, .1f, .92f * a), true, -1, true);
        float w = R * .17f, rr = (R - w * .5f) * k, frac = Mathf.Clamp(left / (warn ? Tuning.StrikeWarn : Tuning.ChargeTime), 0, 1);
        if (hot && beat < .5f) DrawArc(c, rr + w * (.7f + beat), 0, Mathf.Tau, 64, ring with { A = (.5f - beat) * a }, w * .5f, true);
        if (frac > .003f) DrawArc(c, rr, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * frac, 72, ring with { A = a }, w, true);
        if (warn) Ui.Icon(this, UiIcon.Bolt, c, R * (.95f + .1f * beat), Ui.Violet with { A = a });
        else { int size = Ui.PxBig(R * .98f); Ui.WriteMid(this, Ui.Stencil, Digits[Mathf.Clamp(Mathf.CeilToInt(left), 0, 9)], c, size, (hot ? Ui.RedText : Ui.Bone) with { A = a }, 0); }

        float ty = c.Y + R + cap * .95f; int target = mine ? _h.Sim.PassTarget(me) : -1;
        if (target >= 0)
        {
            // The one moment the charge can be thrown: say who gets it and which button does it.
            int key = target * 1000 + PlayerInput.Version % 1000; if (_lockKey != key) { _lockKey = key; _lockText = $"{PlayerInput.Glyph(_h.Device, Act.Fire)}: pass to {_h.Names[target]}"; }
            var r = Ui.Tag(this, _lockText, new(cx, ty + cap * .1f), cap, TagStyle.Red); Mark(r); return r.End.Y + 4;
        }
        if (mine && me.ChargeFrom != _fromKey) { _fromKey = me.ChargeFrom; _fromText = _fromKey >= 0 ? "Live charge from " + _h.Names[_fromKey] : "Live charge"; }
        // On a plate: lightning is the brightest thing on screen, and it is always near this text.
        var note = Ui.Tag(this, warn ? "Strike coming" : mine ? _fromText : _passText, new(cx, ty + cap * .1f), cap, TagStyle.Dark, a); Mark(note); return note.End.Y + 4;
    }

    float DrawCard(float cx, float y)
    {
        var card = _card!; var s = _h.Safe; bool small = !_h.Compact && _h.Panes == 1 && (DialOn || _aside); float top = Mathf.Max(s.Position.Y + 170, _h.GoalBottom + 12);
        float a = Fade(_cardAge, card.Life, .1f, .25f), w = Mathf.Min(M.RadioW, Size.X - (_h.Compact ? 270 : 60)), h = M.RadioH, slide = (1 - Ease(_cardAge / .22f)) * -h * .35f;
        // With the dial up, the card moves under the place figure instead of covering the road.
        if (small) { w = 620; h = 128; }
        int name = Ui.Px(small ? 34 : M.RadioName), line = Ui.Px(small ? 28 : M.RadioLine); float pad = h * .15f, edge = h * .055f;
        // Without subtitles the card only says who is talking.
        if (!Settings.Subtitles) { h = small ? 96 : h * .7f; pad = h * .15f; edge = h * .055f; w = edge + h + pad * 2 + Ui.Width(Ui.Stencil, card.Name, name); }
        var r = new Rect2(small ? s.Position.X : cx - w * .5f, (small ? top : y) + slide, w, h); bool talk = Settings.Subtitles;
        float tx = r.Position.X + edge + h + pad, tw = r.End.X - tx - pad;
        // Long lines and large text get a taller card, never a clipped one.
        float need = Ui.Cap(Ui.Stencil, name) + pad * 1.6f + (talk ? Ui.Text.GetMultilineStringSize(card.Line, HorizontalAlignment.Left, tw, line).Y + pad * .3f : 0);
        if (need > h) r.Size = new(w, h = need);
        float face = Mathf.Min(h, M.RadioH); 
        Ui.Plate(this, r, Ui.PanelColor with { A = .93f * a }); Mark(r);
        var fr = new Rect2(r.Position + new Vector2(edge, 0), new(!talk ? h : small ? 128 : face, h)); DrawRect(fr, Ui.Ash.Darkened(.55f) with { A = a });
        if (card.Face is { } tex)
        {
            var ts = tex.GetSize(); float asp = fr.Size.X / fr.Size.Y; var src = ts.X / ts.Y > asp ? new Rect2((ts.X - ts.Y * asp) * .5f, 0, ts.Y * asp, ts.Y) : new Rect2(0, (ts.Y - ts.X / asp) * .5f, ts.X, ts.X / asp);
            DrawTextureRectRegion(tex, fr, src, Colors.White with { A = a });
        }
        else DrawHelmet(fr, a);
        Ui.Edge(this, new(r.Position, new(edge, h)), card.Hostile, a);
        float ny = talk ? r.Position.Y + pad * .85f + Ui.Cap(Ui.Stencil, name) : r.Position.Y + (h + Ui.Cap(Ui.Stencil, name)) * .5f;
        Ui.Write(this, Ui.Stencil, card.Name, new(tx, ny), name, Ui.Amber with { A = a }, 0);
        if (talk) DrawMultilineString(Ui.Text, new(tx, ny + line * 1.18f), card.Line, HorizontalAlignment.Left, tw, line, -1, Ui.Bone with { A = a });
        return small ? y : r.End.Y;
    }
    /// <summary>Stand-in bust until the portrait exists: helmet, one visor slot, collar.</summary>
    void DrawHelmet(Rect2 r, float a)
    {
        float u = r.Size.Y; var c = r.GetCenter(); var dark = Ui.Ink with { A = a };
        DrawCircle(c + new Vector2(0, -u * .06f), u * .27f, dark, true, -1, true); DrawRect(new(c.X - u * .4f, c.Y + u * .27f, u * .8f, u * .23f), dark); DrawRect(new(c.X - u * .2f, c.Y - u * .13f, u * .4f, u * .12f), Ui.Lamp with { A = a });
    }

    static readonly string[] Ends = [.. Enumerable.Range(0, 16).Select(i => $"Race ends in {i}")];
    /// <summary>Seconds left once others are home. Only for someone still driving.</summary>
    float EndsIn => _h.Me.Finished || _h.Me.State == CraftState.Eliminated || _h.Sim.Over || _h.Sim.Config.Mode == RaceMode.Duel ? 99 : _h.Sim.EndsIn;
    static readonly string[] LastIn = [.. Enumerable.Range(0, 11).Select(i => i == 0 ? "You are last. Out now" : $"You are last. Out in {i * 100} m")];
    /// <summary>The leader's mark can be half a lap from the line, so the notice counts down to it.</summary>
    string LastText() { int k = Mathf.CeilToInt(_h.Sim.NextOut.metres / 100); return k <= 10 ? LastIn[k] : "Last place goes out next"; }
    float DrawNotices(float cx, float y)
    {
        int size = Ui.Px(M.Tag); var me = _h.Me;
        void Row(string s, UiIcon icon, bool red, float a)
        {
            // Red plate for "act now", dark plate for news. The icon keeps them apart without colour.
            var (fill, text) = Ui.Style(red ? TagStyle.Red : TagStyle.Dark); float h = size * 1.58f, w = Ui.Width(Ui.Text, s, size) + size * 2.3f; var r = new Rect2(cx - w * .5f, y, w, h);
            Ui.Plate(this, r, fill with { A = fill.A * a }); Mark(r); Ui.Icon(this, icon, new(r.Position.X + size * .95f, r.GetCenter().Y), size * .8f, (red ? Ui.White : Ui.RedText) with { A = a });
            Ui.Write(this, Ui.Text, s, new(r.Position.X + size * 1.75f, r.GetCenter().Y + Ui.Cap(Ui.Text, size) * .5f), size, text with { A = a }, 0); y += h + size * .35f;
        }
        if (WrongWay) Row("Wrong way", UiIcon.UTurn, true, 1);
        else if (me.StuckTime > .7f && me.State == CraftState.Racing) Row("Putting you back on course", UiIcon.UTurn, false, 1);
        if (_h.InDanger()) Row(LastText(), UiIcon.Down, true, Settings.ReducedFlash ? 1 : .82f + .18f * Mathf.Sin(_t * 7));
        if (EndsIn <= 15) Row(Ends[Mathf.Clamp(Mathf.CeilToInt(EndsIn), 0, 15)], UiIcon.Alert, false, 1);
        if (_warnAge < 2.4f) Row(_warn, UiIcon.Alert, false, Fade(_warnAge, 2.4f));
        return y;
    }

    void DrawNotes(float under)
    {
        var s = _h.Safe; int who = Ui.Px(M.Name * 1.25f), why = Ui.Px(M.Name * 1.12f); float h = who * 1.9f, y = s.Position.Y + M.Lap * Settings.TextScale * 2.9f + _h.BoardHeight, edge = 7; if (_h.Panes == 2) y = Mathf.Max(y, under);
        foreach (var n in _notes)
        {
            if (n.Age >= NoteLife) continue;
            float a = Fade(n.Age, NoteLife), nw = Ui.Width(Ui.Stencil, n.Who, who), yw = Ui.Width(Ui.Text, n.Why, why), sw = n.Score == "" ? 0 : Ui.Width(Ui.Stencil, n.Score, (int)(who * 1.3f)) + who * .6f;
            float w = edge + who * 1.3f + nw + yw + sw; if (s.End.X - w < (Size.X + M.RadioW) * .5f + 12) y = Mathf.Max(y, under); var r = new Rect2(s.End.X - w + (1 - Ease(n.Age / .2f)) * 60, y, w, h);
            Ui.Plate(this, r, Ui.PanelColor with { A = .88f * a }); Mark(r); Ui.Edge(this, new(r.Position, new(edge, h)), n.Hostile, a);
            float x = r.Position.X + edge + who * .55f, mid = r.GetCenter().Y;
            Ui.Write(this, Ui.Stencil, n.Who, new(x, mid + Ui.Cap(Ui.Stencil, who) * .5f), who, Ui.Amber with { A = a }, 0);
            Ui.Write(this, Ui.Text, n.Why, new(x + nw + who * .3f, mid + Ui.Cap(Ui.Text, why) * .5f), why, Ui.Bone with { A = a }, 0);
            if (sw > 0) { int ss = (int)(who * 1.3f); Ui.Write(this, Ui.Stencil, n.Score, new(r.End.X - sw + who * .15f, mid + Ui.Cap(Ui.Stencil, ss) * .5f), ss, (n.Hostile ? Ui.RedText : Ui.Ally) with { A = a }, 0); }
            y += h + 8;
        }
    }
    float DrawNotesCompact(float cx, float y)
    {
        var n = _notes[0]; if (n.Age >= NoteLife) return y;
        int size = Ui.Px(M.Name); float a = Fade(n.Age, NoteLife), nw = Ui.Width(Ui.Stencil, n.Who, size), yw = Ui.Width(Ui.Text, n.Why, size), sw = n.Score == "" ? 0 : Ui.Width(Ui.Stencil, n.Score, size) + size * .4f, h = size * 1.6f, w = 6 + size * 1.2f + nw + yw + sw;
        var r = new Rect2(cx - w * .5f, y + 6, w, h); Ui.Plate(this, r, Ui.PanelColor with { A = .88f * a }); Mark(r); Ui.Edge(this, new(r.Position, new(6, h)), n.Hostile, a);
        float x = r.Position.X + 6 + size * .5f, mid = r.GetCenter().Y; Ui.Write(this, Ui.Stencil, n.Who, new(x, mid + size * .4f), size, Ui.Amber with { A = a }, 0); Ui.Write(this, Ui.Text, n.Why, new(x + nw + size * .25f, mid + size * .35f), size, Ui.Bone with { A = a }, 0);
        if (sw > 0) Ui.Write(this, Ui.Stencil, n.Score, new(r.End.X - sw + size * .05f, mid + size * .4f), size, (n.Hostile ? Ui.RedText : Ui.Ally) with { A = a }, 0);
        return r.End.Y;
    }

    void DrawSplash(float cx, float top)
    {
        float a = Fade(_splashAge, _splashLife, .08f, .35f), e = 1 - Ease(_splashAge / .25f); int big = Ui.PxBig(M.Splash), small = Ui.Px(M.Tag);
        if (DialOn || top + big * .55f > Size.Y * .34f || _card != null && _h.Panes > 1 || _warnAge < 2.4f && _h.Compact)
        {
            // Something more urgent holds the middle. Say it in one line underneath.
            int s = Ui.Px(M.Tag * 1.1f); float w1 = Ui.Width(Ui.Stencil, _big, s), w2 = _small == "" ? 0 : Ui.Width(Ui.Text, _small, small) + s * .6f, w = w1 + w2 + s * 1.2f; var r = new Rect2(cx - w * .5f, top + 6, w, s * 1.6f);
            Ui.Plate(this, r, Ui.PanelColor with { A = .9f * a }); Mark(r); float bl = r.GetCenter().Y; Ui.Write(this, Ui.Stencil, _big, new(r.Position.X + s * .6f, bl + s * .4f), s, Ui.Bone with { A = a }, 0); if (w2 > 0) Ui.Write(this, Ui.Text, _small, new(r.Position.X + s * 1.2f + w1, bl + small * .35f), small, Ui.Lamp with { A = a }, 0); return;
        }
        float y = Mathf.Max(Size.Y * (_h.Compact ? .25f : .24f), top + big * .55f);
        DrawSetTransform(new(cx, y), 0, Vector2.One * (1 + (Settings.ReducedFlash ? 0 : e * .35f)));
        Ui.WriteMid(this, Ui.Stencil, _big, Vector2.Zero, big, Ui.Bone with { A = a }); DrawSetTransform(Vector2.Zero);
        Mark(cx, y - big * .5f, Ui.Width(Ui.Stencil, _big, big), big); if (_small != "") Mark(Ui.Tag(this, _small, new(cx, y + big * .62f + small * .8f), small, Ui.PanelColor with { A = .8f }, Ui.Lamp, a));
    }
    string _wreckText = ""; int _wreckKey = -9;
    void DrawWreck(float cx)
    {
        int big = Ui.PxBig(M.Splash * 1.1f), small = Ui.Px(M.Tag); float y = Size.Y * .33f, left = Mathf.Clamp(Tuning.WreckTime - _h.Me.StateTime, 0, Tuning.WreckTime);
        if (_wreckKey != WreckedBy) { _wreckKey = WreckedBy; _wreckText = WreckedBy < 0 || WreckedBy == _h.Me.Index ? "Your hull gave out" : _h.Names[WreckedBy] + " finished you off"; }
        float pw = Mathf.Max(Mathf.Max(M.Pitch * 12, Ui.Width(Ui.Text, _wreckText, small)), Ui.Width(Ui.Stencil, "Wrecked", big)) + small * 2.4f, ph = big * 1.15f + small * 2.7f;
        Mark(cx, y - big * .68f, pw, ph); Ui.Plate(this, new(cx - pw * .5f, y - big * .68f, pw, ph), Ui.PanelColor with { A = .86f }); DrawRect(new(cx - pw * .5f, y - big * .68f, pw, 8), Ui.Red);
        Ui.WriteMid(this, Ui.Stencil, "Wrecked", new(cx, y), big, Ui.RedText); Ui.WriteMid(this, Ui.Text, _wreckText, new(cx, y + big * .5f + small * .75f), small, Ui.Bone);
        float w = M.Pitch * 12, by = y + big * .5f + small * 1.6f; Ui.Pips(this, new(cx - w * .5f, by), 12, (1 - left / Tuning.WreckTime) * 12, M.Pitch, M.PipH * .8f, Ui.Bone);
    }
    void DrawFinish(float cx)
    {
        var me = _h.Me; bool fin = me.Finished; float a = fin ? Ease(_finishAge / .3f) : 1; int huge = Ui.PxBig(M.Splash * (_h.Compact ? 1.4f : 1.9f)), body = Ui.Px(M.Tag);
        bool lap = fin && !_h.Compact && _h.Sim.Course.Main.Closed && float.IsFinite(me.BestLap); float w = Mathf.Max(M.Splash * 6.8f, body * (_h.Compact ? 12 : 15)), rows = fin ? (lap ? 2 : 1) + (me.FinishedCharged ? 1 : 0) : 1, h = huge * 1.12f + body * (1.5f * rows + .9f);
        // Clear of the finish shot: alone at the right under the chequers, in a split at the top of the pane. The clock and place make room, the card says both.
        float top = fin ? Mathf.Max(_h.Compact ? 56 : 100, _h.Panes == 1 ? _h.RowsBottom + 8 : 0) : Size.Y * (_h.Compact ? .42f : .4f) - h * .5f; if (fin && _h.Panes == 1) cx = _h.Safe.End.X - w * .5f;
        var r = new Rect2(cx - w * .5f, top, w, h); Mark(r); Ui.Plate(this, r, Ui.PanelColor with { A = .93f * a }); DrawRect(new(r.Position, new(w, 8)), (_h.Panes > 1 && me.Player >= 0 ? Ui.PlayerColour(me.Player) : me.Place <= 3 && fin ? Ui.Amber : Ui.Ash) with { A = a });
        string ord = Ui.Ordinal(me.Place); float y = r.Position.Y + huge * .62f; string tail = fin ? "Finished" : "Out"; int th = (int)(huge * .4f);
        float ow = Ui.Width(Ui.Stencil, ord, huge), tw = Ui.Width(Ui.Stencil, tail, th), x = cx - (ow + tw + th * .5f) * .5f, bl = y + Ui.Cap(Ui.Stencil, huge) * .5f;
        Ui.Write(this, Ui.Stencil, ord, new(x, bl), huge, (me.Place == 1 && fin ? Ui.Amber : Ui.Bone) with { A = a }, 0); Ui.Write(this, Ui.Stencil, tail, new(x + ow + th * .5f, bl), th, Ui.Bone with { A = a }, 0);
        float ry = r.Position.Y + huge * 1.16f + body * .2f, lx = r.Position.X + body, rx = r.End.X - body;
        void Row(string k, string v, Color c)
        {
            DrawRect(new(lx, ry, rx - lx, 2), Ui.Rule); float b = ry + body * 1.05f;
            Ui.Write(this, Ui.Text, k, new(lx, b), body, Ui.Bone with { A = a }, 0); Ui.Write(this, Ui.Stencil, v, new(rx - Ui.Width(Ui.Stencil, v, body), b), body, c with { A = a }, 0); ry += body * 1.5f;
        }
        if (!fin) { Row(_h.Sim.EndsIn <= 0 ? "And that settles the race" : me.Salvage ? "Back in a moment, as salvage" : "Last when it counted", "", Ui.Bone); return; }
        Row("Time", _finTime, Ui.Bone); if (lap) Row("Best lap", _finBest, Ui.Lamp); if (me.FinishedCharged) Row("Live charge", "Points doubled", Ui.Violet);
    }

    void DrawPrompt(float cx)
    {
        ParsePrompt(); int size = Ui.Px(M.Prompt); float pad = size * .6f, w = 0, gap = size * .12f, s = 1, a = Fade(_promptAge, _promptAge + _promptLeft, .15f, .25f);
        foreach (var b in _bits) w += Ui.Width(Ui.Text, b.Text, size) + (b.Key ? size * .7f + gap * 2 : 0);
        // Fits between the bars and the speed; tall panes put it above them instead.
        float room = _h.Panes switch { 1 => _h.Safe.Size.X - 1010, 2 => _h.Safe.Size.X - 40, _ => _h.Safe.Size.X - 440 }; if (w + pad * 2 > room) s = Mathf.Max(.62f, room / (w + pad * 2));
        float h = size * 1.75f, y = _h.Safe.End.Y - h * s * .5f - (_h.Panes == 2 ? M.Row * 5.4f : 0) + (1 - Ease(_promptAge / .2f)) * 20;
        DrawSetTransform(new(cx, y), 0, Vector2.One * s);
        Ui.Plate(this, new(-w * .5f - pad, -h * .5f, w + pad * 2, h), Ui.Bone with { A = a }); float x = -w * .5f, bl = Ui.Cap(Ui.Text, size) * .5f;
        foreach (var b in _bits)
        {
            float bw = Ui.Width(Ui.Text, b.Text, size);
            if (!b.Key) { DrawString(Ui.Text, new(x, bl), b.Text, HorizontalAlignment.Left, -1, size, Ui.Ink with { A = a }); x += bw; continue; }
            // A key cap: dark block with a lighter lip along the bottom.
            var k = new Rect2(x + gap, -size * .62f, bw + size * .7f, size * 1.24f); DrawRect(k, Ui.Ink with { A = a }); DrawRect(new(k.Position.X, k.End.Y - 4, k.Size.X, 4), Ui.Ash with { A = a });
            DrawString(Ui.Text, new(k.Position.X + size * .35f, bl - 1), b.Text, HorizontalAlignment.Left, -1, size, Ui.White with { A = a }); x += k.Size.X + gap * 2;
        }
        DrawSetTransform(Vector2.Zero);
    }
    bool Playing(int p) { foreach (var c in _h.Sim.Craft) if (_h.Race.LocalOf(c) == p) return true; return false; }
    static readonly string[] Lost = ["Player 1’s controller is gone", "Player 2’s controller is gone", "Player 3’s controller is gone", "Player 4’s controller is gone"];
    void DrawPadLost(float cx)
    {
        int who = 0; while (who < 3 && !(PlayerInput.IsLost(who) && Playing(who))) who++;
        DrawRect(new(Vector2.Zero, Size), new Color(.05f, .045f, .04f, .62f)); int big = Ui.PxBig(M.Splash * .62f), small = Ui.Px(M.Tag * .92f);
        Ui.WriteMid(this, Ui.Stencil, _h.Race.Net != null ? "Your controller is gone" : Lost[who], new(cx, Size.Y * .45f), big, Ui.Bone);
        Ui.WriteMid(this, Ui.Text, _h.Race.Net != null ? "The computer drives until you plug it in or press a button on another device" : "Plug it back in, or press a button on another device", new(cx, Size.Y * .45f + big * .6f + small * .7f), small, Ui.Lamp);
    }
}
