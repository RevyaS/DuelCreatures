using System;
using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;
using static SceneHelper;

/// <summary>
/// One card of any game outside the board, at <see cref="CardScale"/>, that reports presses on it: tap, long press, swipe
/// and drag. Which of them it listens to and how is set on its %Gestures. What's shown over the card goes in %Overlays,
/// designed once at a card's full size (300x420) and scaled with the card; a %Badge there shows <see cref="BadgeText"/>,
/// and a %NameWithoutArt label the card's name while its art isn't in the project.
/// <para>
/// Each look is a scene: TappableCard (the card alone), BadgedCard (a count on its corner, flicks up and down).
/// SelectableCard and CardChoiceOption hold one. In the editor a blank card shows how the settings look.
/// </para>
/// </summary>
[Tool]
public partial class TappableCard : Control
{
    const string BadgedScenePath = "res://Games/Shared/Cards/BadgedCard.tscn";
    const string PreviewName = "PreviewCard";

    /// <summary>The card's size, as a ratio of the card component's own size.</summary>
    [ExportGroup("Card")]
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = 0.35f;

    /// <summary>False shows the card's back, in <see cref="Sleeve"/>.</summary>
    [Export] public bool FaceUp { get; set { field = value; Render(); } } = true;

    /// <summary>The card lies on its side (e.g. Defense Position).</summary>
    [Export] public bool Sideways { get; set { field = value; Render(); } }

    /// <summary>It takes a square as wide as the card is tall, so upright and sideways cards line up.</summary>
    [Export] public bool RoomForSideways { get; set { field = value; Render(); } }

    /// <summary>Only the card's art, without its game's stats over it or the colored border around it. Counts from the next <see cref="Show(CardBase)"/>.</summary>
    [Export] public bool ArtOnly { get; set; }

    /// <summary>Tinted with <see cref="DimmedTint"/>, e.g. when it can't be picked now.</summary>
    [Export] public bool Dimmed { get; set { field = value; Render(); } }
    [Export] public Color DimmedTint { get; set { field = value; Render(); } } = new(0.45f, 0.45f, 0.45f);

    /// <summary>How big what's over the card is, against its designed size.</summary>
    [ExportGroup("Overlays")]
    [Export(PropertyHint.Range, "0.1, 3.0, 0.05, or_greater")]
    public float OverlayScale { get; set { field = value; Render(); } } = 1;

    /// <summary>The text on the scene's %Badge (e.g. the copies in a deck); empty hides it.</summary>
    [Export] public string BadgeText { get; set { field = value; Render(); } } = "";

    /// <summary>Off: it only shows, and presses go through it to whatever holds it.</summary>
    [ExportGroup("Input")]
    [Export] public bool TakesPresses { get; set { field = value; Render(); } } = true;

    /// <summary>Editor only: the art on the blank card shown there.</summary>
    [ExportGroup("Editor preview")]
    [Export] public Texture2D? PreviewArt { get; set { field = value; Render(); } }

    Card? cardNode;
    CardBase? card;
    bool draggable;

    public event Action? Pressed;
    public event Action? LongPressed;
    public event Action? SwipedUp;
    public event Action? SwipedDown;

    /// <summary>A card with a badge on its corner that reports flicks, showing <paramref name="card"/> with its game's stats.</summary>
    public static TappableCard CreateBadged(CardBase card, float scale)
    {
        var view = GetScene<TappableCard>(BadgedScenePath);
        view.CardScale = scale;
        view.Show(card);
        return view;
    }

    public CardBase Card => card ?? throw new InvalidOperationException($"{Name} shows no card yet (Show it one)");

    /// <summary>The game's card node shown (e.g. to switch a Vanguard card to show its shield), once shown.</summary>
    public Card? CardNode => cardNode;

    /// <summary>What it hears: presses, and swipes and drags where the scene or <see cref="Draggable"/> turns them on.</summary>
    public GestureDetector Gestures => GetNode<GestureDetector>("%Gestures");

    /// <summary>The card's border color; null for its normal border.</summary>
    public Color? Outline { get; set { field = value; Render(); } }

    /// <summary>The back a face-down card shows; null for the card's own.</summary>
    public SleeveInfo? Sleeve { get; set { field = value; Render(); } }

    /// <summary>The card can be dragged out (onto drop targets); off, a drag scrolls the list it's in.</summary>
    public bool Draggable
    {
        get => draggable;
        set
        {
            draggable = value;
            Gestures.Drags = value;
            Gestures.ScrollsParent = !value;
        }
    }

    /// <summary>Shows <paramref name="shown"/>, replacing the card it showed.</summary>
    public void Show(CardBase shown)
    {
        cardNode?.QueueFree();
        card = shown;
        cardNode = ArtOnly ? CardScenes.CreateBase(shown) : CardScenes.Create(shown);
        if(ArtOnly) cardNode.FillWithArt();
        AddUnderOverlays(cardNode);
        if(GetNodeOrNull<Label>("%NameWithoutArt") is { } name && name.Owner.IsSame(this))
        {
            name.Text = shown.Name.ToString();
            name.Visible = cardNode.Texture is null;
        }
        Render();
    }

    public override void _Ready()
    {
        Render();
        if(Engine.IsEditorHint()) return;
        var gestures = Gestures;
        gestures.Tapped += () => Pressed?.Invoke();
        gestures.LongPressed += () => LongPressed?.Invoke();
        gestures.Swiped += direction =>
        {
            if(direction == GestureDetector.SwipeDirection.Up) SwipedUp?.Invoke();
            else if(direction == GestureDetector.SwipeDirection.Down) SwipedDown?.Invoke();
        };
        // A drag carries the card (CardDrag) to whatever takes it
        CardDrag.Follow(gestures, () => draggable ? cardNode : null);
    }

    private void AddUnderOverlays(Card node)
    {
        var slot = GetNode<Control>("%CardSlot");
        slot.AddChild(node);
        slot.MoveChild(node, 0);
    }

    // The editor has no game to take a card from: a blank one, never saved into the scene (it has no owner). Found by
    // name, since a C# rebuild forgets the fields but keeps the nodes
    private Card PreviewNode()
    {
        if(GetNode("%CardSlot").GetNodeOrNull<Card>(PreviewName) is { } shown) return shown;
        var node = GetScene<Card>(CardScenes.BaseCardScene);
        node.Name = PreviewName;
        AddUnderOverlays(node);
        return node;
    }

    // Everything the settings say, on the card and what's over it. Settings also arrive while the scene is being
    // made, before its nodes: _Ready renders them
    private void Render()
    {
        if(GetNodeOrNull<Control>("%CardSlot") is null || GetNodeOrNull<Control>("%Overlays") is not { } overlays) return;

        var size = SizeConstants.CardDefaultSize * CardScale;
        var side = Mathf.Max(size.X, size.Y);
        CustomMinimumSize = RoomForSideways ? new Vector2(side, side) : Sideways ? new Vector2(size.Y, size.X) : size;

        // The overlays keep the size they're designed at (a card's shape); they're scaled to the card's width
        var designedWidth = overlays.Size.X > 0 ? overlays.Size.X : SizeConstants.CardDefaultSize.X;
        overlays.Scale = Vector2.One * (size.X / designedWidth * OverlayScale);
        RenderBadge();

        if(Engine.IsEditorHint())
        {
            if(!IsInsideTree()) return;
            cardNode = PreviewNode();
            cardNode.Texture = PreviewArt!;
        }
        else MouseFilter = TakesPresses ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;

        if(cardNode is null) return;
        // The card scene is centered on its parent, and scales and turns around its center
        cardNode.Scale = new Vector2(CardScale, CardScale);
        cardNode.Rotation = Sideways ? Mathf.Pi / 2 : 0;
        cardNode.IsFront = FaceUp;
        if(Sleeve is not null) cardNode.SleeveInfo = Sleeve;
        cardNode.Outline = Outline;
        cardNode.Modulate = Dimmed ? DimmedTint : Colors.White;
    }

    private void RenderBadge()
    {
        var text = string.IsNullOrEmpty(BadgeText) ? null : BadgeText;
        // Only its own: % also finds the scene's this one is in, e.g. SelectableCard's pick number
        if(GetNodeOrNull<SelectionBadge>("%Badge") is { } badge && badge.Owner.IsSame(this)) badge.Text = text;
        else if(text is not null && !Engine.IsEditorHint())
            throw new InvalidOperationException($"{Name} has no %Badge to show \"{text}\" on: use the BadgedCard scene");
    }
}
