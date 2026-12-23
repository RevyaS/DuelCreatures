using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Skills;
using Godot;

/// <summary>
/// YuGiOh's swipe-up picker: the shared one (effects, options, "activate?"), plus the chain being responded to, shown
/// in the prompt band above the row (%ChainSection's %Chain, a SelectionGrid, only to read): a tap on a link shows the
/// effect it activated, without answering; %ChainTargets names what each link targets. Its top is see-through: the board shows behind it, and <see cref="ShowField"/>
/// enlarges the play areas worth reading (e.g. the opponent's field while responding) into %FieldFocus, fitted by the
/// Field exports. Give it the board with <see cref="Attach"/>.
/// </summary>
[Tool]
public partial class YuGiOhSwipeUpPicker : SwipeUpPicker, IFieldFit
{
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

    /// <summary>A link's line in %ChainTargets: {0} its number, {1} its card, {2} its targets.</summary>
    [Export] public string TargetsFormat { get; set; } = "{0}. {1} targets {2}";
    /// <summary>What a face-down target reads as.</summary>
    [Export] public string FaceDownText { get; set; } = "a face-down card";

    /// <summary>1 fits the shown play areas into %FieldFocus; more zooms in on <see cref="FieldZoomCenter"/>.</summary>
    [ExportGroup("Field")]
    [Export(PropertyHint.Range, "1.0, 3.0, 0.05, or_greater")]
    public float FieldZoom { get; set { field = value; Refit(); } } = 1f;
    /// <summary>Off: a zoom above 1 centres on the middle of the shown play areas. On: on <see cref="FieldZoomCenter"/>.</summary>
    [Export] public bool FixedZoomCenter { get; set { field = value; Refit(); } }
    /// <summary>Where a zoom above 1 is centred when <see cref="FixedZoomCenter"/>: 0,0 the play areas' top left, 1,1 their bottom right.</summary>
    [Export] public Vector2 FieldZoomCenter { get; set { field = value; Refit(); } } = new(0.5f, 0.5f);
    Vector2? IFieldFit.ZoomCenter => FixedZoomCenter ? FieldZoomCenter : null;
    /// <summary>Space kept free at the top of the field rect (outlined in the editor).</summary>
    [Export] public float FieldMarginTop { get; set { field = value; Refit(); } }
    /// <summary>Space kept free at the bottom of the field rect.</summary>
    [Export] public float FieldMarginBottom { get; set { field = value; Refit(); } }
    /// <summary>Space kept free left and right of the field rect.</summary>
    [Export] public float FieldMarginSides { get; set { field = value; Refit(); } }
    /// <summary>Outlines the fitted rect while the game runs too (tune the Field values in the Remote inspector, it refits at once).</summary>
    [Export] public bool ShowFitRect { get; set { field = value; Refit(); } }

    Control chainSection = null!;
    SelectionGrid chain = null!;
    Label chainTargets = null!;
    // Null in the editor
    EnlargedField enlarged = null!;
    ArcDriver? driver;
    Control? boardRoot;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        chainSection = GetNode<Control>("%ChainSection");
        chain = GetNode<SelectionGrid>("%Chain");
        chainTargets = GetNode<Label>("%ChainTargets");
        enlarged = new(this, GetNode<FieldFocus>("%FieldFocus"));
        chainSection.Hide();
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
        if(driver is null || boardRoot is null) throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
        if(areas.Count == 0) throw new ArgumentException($"{GetPath()}: no play area to show", nameof(areas));
        var views = areas.Select(area => driver.AreaViews[area]).ToList();
        enlarged.Show(boardRoot, views, turned: views.Count == 1 ? views.OfType<PlayAreaView>().ToList() : []);
        enlarged.Refit();
        return new Disposable(enlarged.Clear);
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
            var index = items.Select((item, i) => (item, i)).First(entry => entry.item.IsSame(pressed)).i;
            showLink(links[index]);
        }
        chain.CardPressed += OnPressed;
        chainTargets.Text = string.Join("\n", links.Select(TargetsOf).OfType<string>());
        chainTargets.Visible = chainTargets.Text.Length > 0;
        chainSection.Show();
        return new Disposable(() =>
        {
            chain.CardPressed -= OnPressed;
            chain.Clear();
            chainSection.Hide();
        });
    }

    // Null for a link that targets nothing; a face-down card isn't named
    private string? TargetsOf(ChainLink link)
    {
        var names = link.Targets.Select(target => target.TargetedCard).OfType<CardBase>().Select(card => card.IsFaceUp ? card.Name : FaceDownText).ToList();
        return names.Count == 0 ? null : string.Format(TargetsFormat, link.Number, link.Activation.Card.Name, string.Join(", ", names));
    }

    protected override void OnCollapsedChanged(bool collapsed) => enlarged.OnCollapsedChanged(collapsed);

    // The field follows the exports, in the editor too (looked up each time: fields reset after a C# rebuild)
    private void Refit()
    {
        if(!IsInsideTree()) return;
        GetNodeOrNull<FieldFocus>("%FieldFocus")?.Redraw();
        enlarged?.Refit();
    }
}
