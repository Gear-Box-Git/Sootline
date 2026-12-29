using Godot;
namespace Sootline.Game;

/// <summary>A 3D scene that can stand behind the menus.</summary>
public interface IStageScene { Camera3D Camera { get; } void Tune(); }

/// <summary>
/// Draws one 3D scene behind the menus through the game's own lens (grade, vignette, grain), at the resolution the player chose.
/// Swapping scenes dips through black.
/// </summary>
public partial class Stage : CanvasLayer
{
    readonly SubViewport _v = new() { RenderTargetUpdateMode = SubViewport.UpdateMode.Always, OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa2X, ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa, HandleInputLocally = false };
    readonly TextureRect _r = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore }; readonly ColorRect _black = new() { Color = new("0d0c0a"), MouseFilter = Control.MouseFilterEnum.Ignore }; ShaderMaterial _lens = null!;
    Node3D? _scene, _next; float _dip; readonly FrameGovernor _gov = new() { Floor = .5f };
    /// <summary>What is on stage, or about to be: a swap waits for the dip to black, and pages must not plan around the old scene meanwhile.</summary>
    public Node3D? Scene => _next ?? _scene;
    internal bool Swapping => _next != null;
    /// <summary>The scene that is only taken off, never freed, so it can come back at once.</summary>
    public Node3D? Home { get; set; }
    public override void _Ready()
    {
        Layer = 0; AddChild(_v); RenderingServer.ViewportSetMeasureRenderTime(_v.GetViewportRid(), true); _r.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _black.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); AddChild(_r); AddChild(_black); _r.Texture = _v.GetTexture(); _r.Material = _lens = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/world_lens.gdshader") }; _lens.SetShaderParameter("blur", 0f); Tune(); GetTree().Root.SizeChanged += Fit; Fit();
    }
    public override void _ExitTree() { GetTree().Root.SizeChanged -= Fit; Drop(_next); _next = null; if (Home is { } h && IsInstanceValid(h) && !h.IsInsideTree()) h.QueueFree(); }
    void Fit() { var s = GetWindow().Size; float k = Settings.RenderScale * (Settings.Quality == 0 ? .8f : 1); _v.Size = new(Math.Max(64, s.X), Math.Max(64, s.Y)); _v.Scaling3DScale = MathF.Max(.4f, k * _gov.Scale); }
    public void Tune() { _lens.SetShaderParameter("grain", Settings.FilmGrain ? .045f : 0f); _v.Msaa3D = Settings.Quality == 2 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; Fit(); (_scene as IStageScene)?.Tune(); }
    /// <summary>Puts a scene on stage. A scene still waiting for its turn is dropped: only the latest wish counts.</summary>
    public void Show(Node3D scene, bool cut = false)
    {
        if (Scene == scene) return; if (_next != scene) Drop(_next); _next = null; if (_scene == scene) return; _next = scene; if (cut || _scene == null) { Swap(); _dip = 1; }
    }
    void Swap() { var old = _scene; _scene = _next!; _next = null; if (old != null) { _v.RemoveChild(old); Drop(old); } _v.AddChild(_scene); (_scene as IStageScene)!.Camera.Current = true; }
    void Drop(Node3D? s) { if (s == null || s == Home || !IsInstanceValid(s)) return; if (s.IsInsideTree()) s.QueueFree(); else s.Free(); }
    /// <summary>The scene takes no time while a race runs.</summary>
    public void Run(bool on) { Visible = on; _v.RenderTargetUpdateMode = on ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; ProcessMode = on ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled; }
    public override void _Process(double delta)
    {
        // The shed and the backdrops hold their speed the same way a race does.
        if (Settings.AutoQuality && WorldEnv.MayAdapt && _gov.Frame((float)delta, (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(_v.GetViewportRid()), 14.5f)) Fit();
        float dt = Math.Min((float)delta, .05f); if (_next != null) { _dip = Math.Min(1, _dip + dt * 5); if (_dip >= 1) Swap(); } else _dip = Math.Max(0, _dip - dt * 2.6f); _black.Modulate = new(1, 1, 1, _dip);
    }
}
