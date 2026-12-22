using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// The part of the board an input screen enlarges into its %FieldFocus: fitted while the screen is up (and again whenever
/// the field rect moves), put back while the screen is hidden or its layer collapsed. The screen says what to show
/// (<see cref="Show"/>) and passes its layer's collapsing on (<see cref="OnCollapsedChanged"/>).
/// </summary>
public sealed class EnlargedField
{
    // Turned: the play areas turned to face the player while enlarged
    sealed record Shown(Control Board, IReadOnlyCollection<Control> Areas, IReadOnlyCollection<Control>? Spaces, IReadOnlyCollection<PlayAreaView> Turned);

    readonly InputScreen screen;
    readonly FieldFocus focus;
    Shown? shown;

    public EnlargedField(InputScreen screen, FieldFocus focus)
    {
        this.screen = screen;
        this.focus = focus;
        focus.ItemRectChanged += Refit;
        screen.VisibilityChanged += () => { if(screen.Visible) Refit(); else Release(); };
    }

    /// <summary>
    /// What to enlarge from the next <see cref="Fit"/> on: <paramref name="areas"/> (nodes of <paramref name="board"/>),
    /// a zoom above 1 centred on <paramref name="spaces"/>, with <paramref name="turned"/> facing the player.
    /// </summary>
    public void Show(Control board, IReadOnlyCollection<Control> areas, IReadOnlyCollection<Control>? spaces = null, IReadOnlyCollection<PlayAreaView>? turned = null)
    {
        Release();
        shown = new(board, areas, spaces, turned ?? []);
    }

    /// <summary>Puts the board back, with nothing to enlarge any more.</summary>
    public void Clear()
    {
        Release();
        shown = null;
    }

    /// <summary>Fits the board after a frame, once the layout has taken any change; nothing while the screen isn't up.</summary>
    public async Task Fit()
    {
        if(!screen.IsInsideTree()) return;
        focus.Redraw();
        await screen.ToSignal(screen.GetTree(), SceneTree.SignalName.ProcessFrame);
        if(shown is not { } now || !GodotObject.IsInstanceValid(screen) || !screen.Visible || screen.IsCollapsed) return;
        foreach(var area in now.Turned) area.FaceViewer(true);
        focus.Focus(now.Board, now.Areas, now.Spaces);
    }

    /// <summary><see cref="Fit"/>, not waited for.</summary>
    public async void Refit() => await Fit();

    /// <summary>Collapsed, the board shows as it is; back up, it's enlarged again once the layer is back in place.</summary>
    public async void OnCollapsedChanged(bool collapsed)
    {
        if(collapsed)
        {
            Release();
            return;
        }
        while(screen.Layer is { } layer && !screen.IsCollapsed && !Mathf.IsZeroApprox(layer.Position.Y))
        {
            await screen.ToSignal(screen.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        await Fit();
    }

    private void Release()
    {
        focus.Release();
        foreach(var area in shown?.Turned ?? []) area.FaceViewer(false);
    }
}
