using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Skills;
using Godot;

/// <summary>
/// YuGiOh's swipe-up picker: the shared one (effects, options, "activate?"), plus the chain being responded to, shown
/// in the prompt band above the row (%ChainSection's %Chain, a SelectionGrid, only to read): a tap on a link shows the
/// effect it activated, without answering. Its top is see-through: the board shows behind it, and <see cref="ShowField"/>
/// enlarges the play areas worth reading (e.g. the opponent's field while responding) into %FieldFocus, fitted by the
/// Field exports. Give it the board with <see cref="Attach"/>.
/// </summary>
[Tool]
public partial class YuGiOhSwipeUpPicker : SwipeUpPicker, IFieldFit
{
    float fieldZoom = 1f, fieldMarginTop, fieldMarginBottom, fieldMarginSides;
    bool fixedZoomCenter, showFitRect;
    Vector2 fieldZoomCenter = new(0.5f, 0.5f);

    /// <summary>1 fits the shown play areas into %FieldFocus; more zooms in on <see cref="FieldZoomCenter"/>.</summary>
    float chainCardScale;

    /// <summary>
    /// The size of the cards in the chain (%Chain), as a ratio of the card component's. Until set, it reads %Chain's own
    /// CardScale (as set in the layout), so the inspector shows the size in use.
    /// </summary>
    [Export(PropertyHint.Range, "0.0, 2.0, 0.01, or_greater")] public float ChainCardScale
    {
        get => chainCardScale > 0 || !IsInsideTree() ? chainCardScale : GetNodeOrNull<SelectionGrid>("%Chain")?.CardScale ?? 0;
        set { chainCardScale = value; ApplyCardScales(); }
    }

    protected override void ApplyCardScales()
    {
        base.ApplyCardScales();
        if(IsInsideTree() && chainCardScale > 0 && GetNodeOrNull<SelectionGrid>("%Chain") is { } chainGrid) chainGrid.CardScale = chainCardScale;
    }

    [ExportGroup("Field")]
    [Export(PropertyHint.Range, "1.0, 3.0, 0.05, or_greater")]
    public float FieldZoom { get => fieldZoom; set { fieldZoom = value; Refit(); } }
    /// <summary>Off: a zoom above 1 centres on the middle of the shown play areas. On: on <see cref="FieldZoomCenter"/>.</summary>
    [Export] public bool FixedZoomCenter { get => fixedZoomCenter; set { fixedZoomCenter = value; Refit(); } }
    /// <summary>Where a zoom above 1 is centred when <see cref="FixedZoomCenter"/>: 0,0 the play areas' top left, 1,1 their bottom right.</summary>
    [Export] public Vector2 FieldZoomCenter { get => fieldZoomCenter; set { fieldZoomCenter = value; Refit(); } }
    Vector2? IFieldFit.ZoomCenter => fixedZoomCenter ? fieldZoomCenter : null;
    /// <summary>Space kept free at the top of the field rect (outlined in the editor).</summary>
    [Export] public float FieldMarginTop { get => fieldMarginTop; set { fieldMarginTop = value; Refit(); } }
    /// <summary>Space kept free at the bottom of the field rect.</summary>
    [Export] public float FieldMarginBottom { get => fieldMarginBottom; set { fieldMarginBottom = value; Refit(); } }
    /// <summary>Space kept free left and right of the field rect.</summary>
    [Export] public float FieldMarginSides { get => fieldMarginSides; set { fieldMarginSides = value; Refit(); } }
    /// <summary>Outlines the fitted rect while the game runs too (tune the Field values in the Remote inspector, it refits at once).</summary>
    [Export] public bool ShowFitRect { get => showFitRect; set { showFitRect = value; Refit(); } }

    Control chainSection = null!;
    SelectionGrid chain = null!;
    FieldFocus fieldFocus = null!;
    ArcDriver? driver;
    Control? boardRoot;
    List<Control> fieldAreas = [];
    List<PlayAreaView> facing = [];

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        chainSection = GetNode<Control>("%ChainSection");
        chain = GetNode<SelectionGrid>("%Chain");
        fieldFocus = GetNode<FieldFocus>("%FieldFocus");
        chainSection.Hide();
        // Fitted once the screen is up and laid out, and again whenever the field rect moves (the chain, the header)
        fieldFocus.ItemRectChanged += Refit;
        VisibilityChanged += () => { if(Visible) Refit(); else ReleaseField(); };
    }

    /// <summary>The board <see cref="ShowField"/> enlarges: its driver (play area views) and its root node.</summary>
    public void Attach(ArcDriver driver, Control boardRoot)
    {
        this.driver = driver;
        this.boardRoot = boardRoot;
    }

    /// <summary>
    /// Enlarges <paramref name="areas"/> into %FieldFocus while the picker is up, until the result is disposed. One play
    /// area is turned to face the player (the opponent's reads upright); several stay as they sit across the table.
    /// </summary>
    public IDisposable ShowField(IReadOnlyCollection<PlayAreaBase> areas)
    {
        if(driver is null) throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
        if(areas.Count == 0) throw new ArgumentException($"{GetPath()}: no play area to show", nameof(areas));
        ReleaseField();
        fieldAreas = areas.Select(area => driver.AreaViews[area]).ToList();
        facing = fieldAreas.Count == 1 ? fieldAreas.OfType<PlayAreaView>().ToList() : [];
        Refit();
        return new Disposable(() =>
        {
            ReleaseField();
            fieldAreas = [];
            facing = [];
        });
    }

    /// <summary>
    /// Shows <paramref name="links"/> (first to last) until the result is disposed; a tapped link goes to
    /// <paramref name="showLink"/>. No links: nothing shows.
    /// </summary>
    public IDisposable ShowChain(IReadOnlyList<ChainLink> links, Action<ChainLink> showLink)
    {
        if(links.Count == 0) return new Disposable(() => {});
        var items = chain.Show(links.Select(link => link.Activation.Card));
        void OnPressed(SelectableCard pressed)
        {
            var index = items.Select((item, i) => (item, i)).First(entry => ReferenceEquals(entry.item, pressed)).i;
            showLink(links[index]);
        }
        chain.CardPressed += OnPressed;
        chainSection.Show();
        return new Disposable(() =>
        {
            chain.CardPressed -= OnPressed;
            chain.Clear();
            chainSection.Hide();
        });
    }

    // Collapsed, the board shows as it is; back up, it's enlarged again once the layer is back in place
    protected override async void OnCollapsedChanged(bool collapsed)
    {
        if(collapsed)
        {
            ReleaseField();
            return;
        }
        while(Layer is { } layer && !IsCollapsed && !Mathf.IsZeroApprox(layer.Position.Y))
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Refit();
    }

    // Fitted after a frame, so the layout has taken any change first
    private async void Refit()
    {
        if(!IsInsideTree()) return;
        if(GetNodeOrNull<FieldFocus>("%FieldFocus") is { } focus) focus.Redraw();
        if(Engine.IsEditorHint() || fieldAreas.Count == 0) return;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if(!Visible || IsCollapsed || fieldAreas.Count == 0 || boardRoot is null) return;
        foreach(var area in facing) area.FaceViewer(true);
        fieldFocus.Focus(boardRoot, fieldAreas);
    }

    private void ReleaseField()
    {
        if(Engine.IsEditorHint()) return;
        fieldFocus.Release();
        foreach(var area in facing) area.FaceViewer(false);
    }
}
