using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>What the race shows across the whole screen, over every pane: the curtain, the course title, the duel banner and the flag.</summary>
public partial class RaceOverlay : Control
{
    /// <summary>1 is a closed curtain.</summary>
    public float Curtain = 1;
    string _title = "", _sub = "", _hint = "", _bannerBig = "", _bannerSmall = "", _count = ""; string[] _lines = []; float _titleAge = -1, _titleLife, _flag = -1, _bannerAge = -1, _bannerLife, _t; bool _drew; readonly float _strip;
    /// <summary>Text sizes to rasterise while the curtain is closed. Null once done.</summary>
    public Hud.Metrics? Warming;
    /// <summary>Two players side by side: the right one's name tab sits under the middle of the top edge, so banners start below it.</summary>
    public bool Below;
    public RaceOverlay(float strip) { _strip = strip; SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }

    public void Title(string title, string sub, string[] lines, string hint, float life) { _title = title; _sub = sub; _lines = lines; _hint = hint; _titleAge = 0; _titleLife = life; }
    public void EndTitle() { if (_titleAge >= 0) _titleLife = Mathf.Min(_titleLife, _titleAge + .3f); }
    public void Banner(string big, string small, float life) { _bannerBig = big; _bannerSmall = small; _bannerAge = 0; _bannerLife = life; }
    public void EndBanner() { if (_bannerAge >= 0) _bannerLife = Mathf.Min(_bannerLife, _bannerAge + .3f); }
    /// <summary>Large figure in the middle of the screen, for the last seconds of a duel and for carrying on after a pause.</summary>
    public void Count(string s) => _count = s;
    /// <summary>A chequered band runs across top and bottom.</summary>
    public void Flag() => _flag = 0;
    public void Clear() { _titleAge = _flag = _bannerAge = -1; _count = ""; }
    public void Frame(float dt)
    {
        _t += dt; if (_titleAge >= 0 && (_titleAge += dt) > _titleLife) _titleAge = -1; if (_flag >= 0 && (_flag += dt) > 3) _flag = -1; if (_bannerAge >= 0 && (_bannerAge += dt) > _bannerLife) _bannerAge = -1;
        bool on = Curtain > 0 || _titleAge >= 0 || _flag >= 0 || _bannerAge >= 0 || _count != "" || Warming != null; if (on || _drew) QueueRedraw(); _drew = on;
    }
    static float Fade(float age, float life, float rise, float fall) => Mathf.Clamp(Mathf.Min(age / rise, (life - age) / fall), 0, 1);
    static float Ease(float x) { x = Mathf.Clamp(x, 0, 1); return 1 - (1 - x) * (1 - x) * (1 - x); }

    public override void _Draw()
    {
        if (Warming is { } m) Warm(m);
        if (Curtain > 0) DrawRect(new(Vector2.Zero, Size), new Color(.055f, .05f, .045f, Mathf.Min(1, Curtain)));
        if (_flag >= 0) DrawFlag();
        if (_titleAge >= 0) DrawTitle();
        if (_bannerAge >= 0) DrawBanner();
        if (_count != "") Ui.WriteMid(this, Ui.Stencil, _count, Size * new Vector2(.5f, .5f * (1 - _strip)), Ui.PxBig(150), Ui.Bone);
    }
    void DrawTitle()
    {
        float a = Fade(_titleAge, _titleLife, .25f, .3f), e = 1 - Ease(_titleAge / .5f); int big = Ui.PxBig(150), sub = Ui.Px(44), line = Ui.Px(38); float x = Size.X * .055f - e * 60, y = Size.Y * .70f - _lines.Length * line * .75f;
        // A soft dark foot under the words keeps them readable over any course.
        DrawTextureRect(Shade, new(0, Size.Y * .42f, Size.X, Size.Y * .58f), false, new Color(1, 1, 1, .85f * a));
        DrawRect(new(x, y - big * .8f, 10, big * .8f + sub * 1.6f + _lines.Length * line * 1.35f), Ui.Red with { A = a }); x += 38;
        Ui.Write(this, Ui.Stencil, _title, new(x, y), big, Ui.Bone with { A = a }); y += sub * 1.5f; Ui.Write(this, Ui.Text, _sub, new(x, y), sub, Ui.Lamp with { A = a });
        for (int i = 0; i < _lines.Length; i++) { y += line * 1.35f; Ui.Write(this, Ui.Text, _lines[i], new(x, y), line, Ui.Bone with { A = a * Fade(_titleAge - .25f - i * .15f, 99, .25f, 1) }); }
        if (_hint != "") { int h = Ui.Px(30); Ui.Write(this, Ui.Text, _hint, new(Size.X - Size.X * .03f - Ui.Width(Ui.Text, _hint, h), Size.Y - Size.Y * .04f), h, Ui.Bone with { A = a * .85f }); }
    }
    void DrawBanner()
    {
        float a = Fade(_bannerAge, _bannerLife, .15f, .3f), up = (1 - Ease(_bannerAge / .35f)) * 40 + (1 - Mathf.Clamp((_bannerLife - _bannerAge) / .3f, 0, 1)) * 40; int big = Ui.PxBig(86), small = Ui.Px(36);
        float w = Mathf.Max(Ui.Width(Ui.Stencil, _bannerBig, big), Ui.Width(Ui.Text, _bannerSmall, small)) + 76, h = big * 1.05f + (_bannerSmall == "" ? 0 : small * 1.35f) + 14; var r = new Rect2((Size.X - w) * .5f, (_strip > 0 || Below ? 70 : 22) - up, w, h);
        Ui.Plate(this, r, Ui.PanelColor with { A = .94f * a }); DrawRect(new(r.Position, new(w, 7)), Ui.Red with { A = a }); Ui.WriteMid(this, Ui.Stencil, _bannerBig, new(Size.X * .5f, r.Position.Y + 7 + big * .56f), big, Ui.Bone with { A = a }, 0); if (_bannerSmall != "") Ui.WriteMid(this, Ui.Text, _bannerSmall, new(Size.X * .5f, r.Position.Y + 7 + big * 1.02f + small * .45f), small, Ui.Lamp with { A = a }, 0);
    }
    void DrawFlag()
    {
        // Two rows of chequers chase across and settle into thin bands. No flashing, so it needs no reduced version.
        const int Rows = 2; float q = Size.Y * .034f, a = Fade(_flag, 3, .05f, .6f), run = Ease(_flag / .8f) * (Size.X + q * 4); int n = (int)(Size.X / q) + 3; float bottom = Size.Y * (1 - _strip);
        for (int side = 0; side < 2; side++) for (int row = 0; row < Rows; row++) for (int i = 0; i < n; i++)
                {
                    float x = i * q; if (x > run) break; if (side == 1) x = Size.X - x - q; bool light = (i + row + side) % 2 == 0; float y = side == 0 ? row * q : bottom - (row + 1) * q;
                    DrawRect(new(x, y, q + .5f, q + .5f), (light ? Ui.Bone : Ui.Ink) with { A = a * .92f });
                }
    }
    static GradientTexture2D? _shade;
    static GradientTexture2D Shade => _shade ??= new GradientTexture2D { Width = 4, Height = 64, FillFrom = Vector2.Zero, FillTo = Vector2.Down, Gradient = new Gradient { Offsets = [0, 1], Colors = [new(.04f, .035f, .03f, 0), new(.04f, .035f, .03f, .9f)] } };
    /// <summary>Glyphs are made the first time they are drawn, outlines too. Drawing them under the curtain moves that cost out of the race.</summary>
    void Warm(Hud.Metrics m)
    {
        const string Digits = "0123456789,.:/+−", Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:’“”+−"; var ghost = new Color(1, 1, 1, .004f); float y = 40;
        void Line(Font f, string s, int size, float halo) { Ui.Write(this, f, s, new(0, y), size, ghost, halo); y = (y + 23) % Size.Y; }
        foreach (int s in (int[])[Ui.PxBig(m.Speed), Ui.PxBig(m.Place), Ui.PxBig(m.Of)]) foreach (char c in Digits) Line(Ui.Stencil, c.ToString(), s, 1);
        foreach (int s in (int[])[Ui.Px(m.Lap), Ui.Px(m.Lap * .8f)]) foreach (char c in Digits) Line(Ui.Text, c.ToString(), s, 1);
        Line(Ui.Stencil, "km/h", Ui.PxBig(m.Kmh), 1); Line(Ui.Stencil, "Go", Ui.PxBig(m.Splash * 1.5f), 1); Line(Ui.Stencil, "123", Ui.PxBig(m.Splash * 1.5f), 1); Line(Ui.Stencil, Letters, Ui.PxBig(m.Splash), 1); Line(Ui.Text, Letters, Ui.Px(m.Name), 1); Line(Ui.Text, Letters, Ui.Px(m.Tag), 1); Line(Ui.Text, Letters, Ui.Px(m.Lap * .8f), 1);
        Line(Ui.Stencil, Letters, Ui.Px(m.RadioName), 0); Line(Ui.Text, Letters, Ui.Px(m.RadioLine), 0); Line(Ui.Text, Letters, Ui.Px(m.Prompt), 0); Line(Ui.Stencil, Letters, Ui.Px(m.Name * 1.25f), 0); Line(Ui.Text, Letters, Ui.Px(m.Name * 1.12f), 0); Line(Ui.Stencil, Digits, (int)(Ui.Px(m.Name * 1.25f) * 1.3f), 0);
        Line(Ui.Stencil, "0123456789stndrh", Ui.PxBig(m.Splash * 1.9f), 0); Line(Ui.Stencil, "Finished", (int)(Ui.PxBig(m.Splash * 1.9f) * .4f), 0); Line(Ui.Stencil, Letters, Ui.PxBig(m.Splash * 1.1f), 1); Line(Ui.Stencil, Digits, Ui.Px(m.Tag), 0);
    }
}

/// <summary>The floor of a party duel: everyone who is not driving, and whom they back.</summary>
public partial class DuelStrip : Control
{
    readonly PartySession _night; readonly Seat[] _who; readonly Texture2D?[] _face; readonly PendingPartyDuel _duel;
    public DuelStrip(PartySession night, float share)
    {
        _night = night; _duel = night.Duel!; _who = [.. night.Seats.Where(s => s.Id != _duel.Owed && s.Id != _duel.Debtor)];
        _face = [.. _who.Select(s => { string p = $"res://assets/textures/portraits/{s.Pilot}.png"; return ResourceLoader.Exists(p) ? GD.Load<Texture2D>(p) : null; })];
        SetAnchorsPreset(LayoutPreset.FullRect); AnchorTop = 1 - share; OffsetTop = 3; MouseFilter = MouseFilterEnum.Ignore;
    }
    public static bool Needed(PartySession night) => night.Seats.Count > 2 || night.Duel is { } d && night.Seats.Count(s => s.Id == d.Owed || s.Id == d.Debtor) < night.Seats.Count;
    int Seat(string id) { for (int i = 0; i < _night.Seats.Count; i++) if (_night.Seats[i].Id == id) return i; return -1; }
    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero, Size), new("16130f")); if (_who.Length == 0) return; int n = Math.Max(2, _who.Length); float gap = 6, w = (Size.X - gap * (n - 1)) / n, h = Size.Y; int name = Math.Min(Ui.Px(h * .30f), (int)(h * .36f)), tag = Math.Min(Ui.Px(h * .22f), (int)(h * .27f)); float used = 0;
        for (int i = 0; i < n; i++)
        {
            var r = new Rect2(i * (w + gap), 0, w, h); DrawRect(r, new("2a2621")); if (i >= _who.Length) continue; var s = _who[i];
            // The last card looks inward, as in a mirror.
            bool right = i == n - 1 && n > 1; float fx = right ? r.End.X - h : r.Position.X; var fr = new Rect2(fx, 0, h, h); DrawRect(fr, Ui.Ash.Darkened(.5f)); if (_face[i] is { } t) DrawTextureRect(t, fr, false);
            string bet = _night.BetOf(s.Id) is { } b ? "Backing " + _night.NameOf(b) : "Backing nobody"; var ts = Ui.TagSize(bet, tag); float pad = h * .17f, nw = Ui.Width(Ui.Stencil, s.Name, name), x = right ? fr.Position.X - pad : fr.End.X + pad;
            Ui.Write(this, Ui.Stencil, s.Name, new(right ? x - nw : x, h * .40f), name, Ui.Bone, 0); int seat = _night.BetOf(s.Id) is { } c ? Seat(c) : -1; var fill = seat >= 0 ? Ui.PlayerColour(seat) : _night.BetOf(s.Id) != null ? Ui.Amber : Ui.PanelColor;
            Ui.Tag(this, bet, new(right ? x - ts.X * .5f : x + ts.X * .5f, h * .74f), tag, fill, Ui.On(fill)); used = Math.Max(used, h + pad + Math.Max(nw, ts.X));
        }
        // What is at stake, here where it hides nobody's place or clock.
        if (n > 2) return; const string Head = "Settle it", Stake = "Winner borrows a part"; int small = Ui.Px(h * .18f); float need = Math.Max(Ui.Width(Ui.Stencil, Head, name), Ui.Width(Ui.Text, Stake, small)) + 40, mid = _who.Length == 1 ? Size.X * .75f : Size.X * .5f, room = _who.Length == 1 ? w : Size.X - 2 * used - 30;
        if (need > room) return; DrawRect(new(mid - need * .5f, 0, need, h), new("16130f")); Ui.WriteMid(this, Ui.Stencil, Head, new(mid, h * .36f), name, Ui.Bone, 0); Ui.WriteMid(this, Ui.Text, Stake, new(mid, h * .74f), small, Ui.Amber, 0);
    }
}
