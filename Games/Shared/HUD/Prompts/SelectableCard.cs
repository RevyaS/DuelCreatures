using System;
using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// One card offered on an input view: a TappableCard (%Tappable) with what a pick needs over it (%Badge, %Tag, %Facing).
/// <para>
/// A tap is <see cref="Pressed"/> and, while it may be picked, <see cref="SelectPressed"/> too. It only shows what it's
/// told: whoever owns the selection sets <see cref="PickNumber"/> and <see cref="CanSelect"/>.
/// </para>
/// </summary>
[Tool]
public partial class SelectableCard : Control
{
    /// <summary>The card's size, as a ratio of the card component's own size (SelectionGrid sets it for its cards).</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = 1;

    /// <summary>How big the badge, tag and facing are, against their designed size.</summary>
    [Export(PropertyHint.Range, "0.1, 3.0, 0.05, or_greater")]
    public float OverlayScale { get; set { field = value; Render(); } } = 1;

    /// <summary>The outline of a picked card.</summary>
    [Export] public Color PickedOutline { get; set { field = value; Render(); } } = new(1f, 0.85f, 0.2f);
    /// <summary>How a card that can't be picked now is tinted (the most are picked already).</summary>
    [Export] public Color DimmedTint { get; set { field = value; Render(); } } = new(0.45f, 0.45f, 0.45f);

    /// <summary>Editor only: shown as picked with this number; 0 as not picked.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "0, 99, 1")] public int PreviewPickNumber { get; set { field = value; Render(); } }
    /// <summary>Editor only: shown as one that can't be picked now.</summary>
    [Export] public bool PreviewDimmed { get; set { field = value; Render(); } }
    /// <summary>Editor only: the tag shown.</summary>
    [Export] public CardTag? PreviewTag { get; set { field = value; Render(); } }
    /// <summary>Editor only: the facing shown.</summary>
    [Export] public FacingMark PreviewFacing { get; set { field = value; Render(); } }

    TappableCard Tappable => GetNode<TappableCard>("%Tappable");
    SelectionBadge Badge => GetNode<SelectionBadge>("%Badge");
    CardTagDisplay TagDisplay => GetNode<CardTagDisplay>("%Tag");
    FacingIndicator FacingView => GetNode<FacingIndicator>("%Facing");

    /// <summary>A tap while the card may be picked: pick or drop it.</summary>
    public event Action<SelectableCard>? SelectPressed;
    public event Action<SelectableCard>? Pressed;

    public override void _Ready()
    {
        Render();
        if(Engine.IsEditorHint()) return;
        Tappable.Pressed += () =>
        {
            if(Selectable && CanSelect) SelectPressed?.Invoke(this);
            Pressed?.Invoke(this);
        };
    }

    /// <summary>The card can be dragged out (onto drop targets); off, a drag scrolls the list it's in.</summary>
    public bool Draggable
    {
        get => Tappable.Draggable;
        set => Tappable.Draggable = value;
    }

    /// <summary>What the card hears (e.g. for a screen that uses its drags for something else).</summary>
    public GestureDetector Gestures => Tappable.Gestures;

    public CardBase Card => Tappable.Card;

    /// <summary>The game's card node shown (e.g. to switch a Vanguard card to show its shield), once shown.</summary>
    public Card? CardNode => Tappable.CardNode;

    /// <summary>Whether <paramref name="node"/> is this card's node (e.g. the one a drag carried).</summary>
    public bool Shows(Card node) => CardNode.IsSame(node);

    /// <summary>Shows <paramref name="shown"/>, face up (the player is offered it, so they may read it), in its game's card scene.</summary>
    public void Show(CardBase shown) => Tappable.Show(shown);

    /// <summary>Picked as number N (the badge shows it, the card is outlined), or not picked (null).</summary>
    public int? PickNumber { get; set { field = value; Render(); } }

    /// <summary>A tap may pick or drop the card now (false: dimmed, e.g. the most are picked already).</summary>
    public bool CanSelect { get; set { field = value; Render(); } } = true;

    /// <summary>Taps pick the card at all (false where the card is only to read or to drag).</summary>
    public bool Selectable { get; set { field = value; Render(); } }

    /// <summary>Where the card is or what it's for (icon and/or text), or none.</summary>
    public CardTag? Tag
    {
        get => TagDisplay.Tag;
        set => TagDisplay.Tag = value;
    }

    /// <summary>How the card will face once answered (counter blast / charge), or none.</summary>
    public FacingMark Facing
    {
        get => FacingView.Mark;
        set => FacingView.Mark = value;
    }

    // Picked: numbered and outlined; can't be picked now: dimmed
    private void Render()
    {
        if(!IsNodeReady()) return;
        var editor = Engine.IsEditorHint();
        var number = editor ? (PreviewPickNumber > 0 ? PreviewPickNumber : null) : PickNumber;
        var dimmed = editor ? PreviewDimmed : Selectable && !CanSelect;

        Tappable.CardScale = CardScale;
        Tappable.OverlayScale = OverlayScale;
        Tappable.DimmedTint = DimmedTint;
        Tappable.Outline = number is null ? null : PickedOutline;
        Tappable.Dimmed = dimmed && number is null;
        Badge.Number = number;
        if(!editor) return;
        // A tag with nothing in it yet is still being made
        Tag = PreviewTag is { HasIcon: false, HasText: false } ? null : PreviewTag;
        Facing = PreviewFacing;
    }
}
