using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Field selection: the board's play area holding the offered spaces is enlarged into %FieldFocus (the real board,
/// scaled; the far side's cards turned to face the player), and the spaces are picked on it. Above, the asking skill
/// (a ResolvingSkillDetails banner, if the layout has one) and the %Header; below, the %CardRow (only for placing cards)
/// and the %Buttons. Taps on cards that don't answer show their details in the %DetailsSpace.
/// <list type="bullet">
/// <item><see cref="ChooseZones"/>: one space, a tap answers; several, taps number them (tap again to drop), then OK.</item>
/// <item><see cref="Assign{TCard, TSpace}"/>: ArC's Assigning question. The row holds the cards still to place; a tap on
/// a highlighted space places the leftmost one there, or any row card is dragged onto a space it may go to. A placed card
/// shows on its space (a preview: nothing moves until OK) and a tap on it takes it back.</item>
/// </list>
/// Cancel shows when the question may be declined, and answers nothing. Give it the board with <see cref="Attach"/>.
/// </summary>
[Tool]
public partial class FieldSelectScreen : InputScreen, IFieldFit
{
    /// <summary>The region shown on a space while a row card is dragged over it.</summary>
    [Export] public string PlaceText { get; set; } = "Place";
    /// <summary>
    /// A single pick is numbered instead of answering: a tap on another space moves it, OK answers (e.g. a trigger's
    /// unit, so its would-be numbers can be read first). Off: the tap answers.
    /// </summary>
    [Export] public bool ConfirmSinglePick { get; set; }
    /// <summary>
    /// The play areas holding the spaces are enlarged into %FieldFocus. Off: the board stays as it is and the spaces are
    /// picked on it, the screen's layout leaving it visible around its prompt (e.g. the trigger screen: the opponent's
    /// board above, the player's below, the attack still drawn).
    /// </summary>
    [Export] public bool EnlargesField { get; set; } = true;

    float fieldZoom = 1f, topShare = 0.75f, fieldShare = 1.25f, fieldMarginTop, fieldMarginBottom, fieldMarginSides;
    Color dropHoverTint = new(1f, 0.85f, 0.2f);

    /// <summary>
    /// How much more than fitting the board is enlarged: 1 fits the play areas holding the spaces into the field rect;
    /// more zooms in on the offered spaces (set per game on its instance of this screen).
    /// </summary>
    [ExportGroup("Field")]
    [Export(PropertyHint.Range, "1.0, 3.0, 0.05, or_greater")]
    public float FieldZoom { get => fieldZoom; set { fieldZoom = value; ApplyLayout(); } }
    /// <summary>Off: a zoom above 1 centres on the offered spaces. On: on <see cref="FieldZoomCenter"/>.</summary>
    [Export] public bool FixedZoomCenter { get => fixedZoomCenter; set { fixedZoomCenter = value; ApplyLayout(); } }
    bool fixedZoomCenter;
    /// <summary>
    /// Where a zoom above 1 is centred when <see cref="FixedZoomCenter"/>, as a fraction of the enlarged play areas: 0,0
    /// their top left, 0.5,0.5 their middle, 1,1 their bottom right (kept from showing past their edges).
    /// </summary>
    [Export] public Vector2 FieldZoomCenter { get => fieldZoomCenter; set { fieldZoomCenter = value; ApplyLayout(); } }
    Vector2 fieldZoomCenter = new(0.5f, 0.5f);
    Vector2? IFieldFit.ZoomCenter => fixedZoomCenter ? fieldZoomCenter : null;

    /// <summary>The top area's share of the height (skill banner, details, header), against <see cref="FieldShare"/>.</summary>
    [Export(PropertyHint.Range, "0.0, 4.0, 0.05, or_greater")]
    public float TopShare { get => topShare; set { topShare = value; ApplyLayout(); } }
    /// <summary>The field rect's share of the height, against <see cref="TopShare"/>; the bottom row and buttons take what they need.</summary>
    [Export(PropertyHint.Range, "0.1, 4.0, 0.05, or_greater")]
    public float FieldShare { get => fieldShare; set { fieldShare = value; ApplyLayout(); } }
    /// <summary>Space kept free at the top of the field rect (outlined in the editor).</summary>
    [Export] public float FieldMarginTop { get => fieldMarginTop; set { fieldMarginTop = value; ApplyLayout(); } }
    /// <summary>Space kept free at the bottom of the field rect.</summary>
    [Export] public float FieldMarginBottom { get => fieldMarginBottom; set { fieldMarginBottom = value; ApplyLayout(); } }
    /// <summary>Space kept free left and right of the field rect.</summary>
    [Export] public float FieldMarginSides { get => fieldMarginSides; set { fieldMarginSides = value; ApplyLayout(); } }
    /// <summary>
    /// Outlines the fitted rect while the game runs too (for tuning the fit: change the Field values in the Remote
    /// inspector while the screen is open and it refits at once).
    /// </summary>
    [Export] public bool ShowFitRect { get => showFitRect; set { showFitRect = value; ApplyLayout(); } }
    bool showFitRect;
    /// <summary>The tint of a card a dragged card would be dropped on (picking cards on the field).</summary>
    [ExportGroup("")]
    [Export] public Color DropHoverTint { get => dropHoverTint; set => dropHoverTint = value; }

    // The layout follows the exports, in the editor too (looked up each time: fields reset after a C# rebuild)
    private void ApplyLayout()
    {
        if(!IsInsideTree()) return;
        if(GetNodeOrNull<Control>("%SwipeArea") is { } top) top.SizeFlagsStretchRatio = topShare;
        if(GetNodeOrNull<FieldFocus>("%FieldFocus") is { } focus)
        {
            focus.SizeFlagsStretchRatio = fieldShare;
            focus.Redraw();
        }
        Refit();
    }

    // While open, the board is fitted again to the new values, once the layout has taken them
    private async void Refit()
    {
        if(Engine.IsEditorHint() || !ReferenceEquals(Current, this) || IsCollapsed) return;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if(ReferenceEquals(Current, this) && !IsCollapsed) ApplyFocus();
    }

    /// <summary>The spaces picked so far changed (in picking order), e.g. to preview what they'd do.</summary>
    public event Action<IReadOnlyList<ICardSpace>>? PicksChanged;

    /// <summary>Shows a card's details at the top (a part of the layout was tapped, e.g. a subclass's).</summary>
    protected void ShowDetailsOf(CardBase card) => CardPressed?.Invoke(card);

    PromptHeader header = null!;
    FieldFocus fieldFocus = null!;
    SelectionGrid cardRow = null!;
    PromptButtons buttons = null!;
    DropChoice place = null!;

    InputBoard? input;
    ArcDriver? driver;
    Control? boardRoot;
    List<Control> focusAreas = [];
    List<Control> focusSpaces = [];
    List<PlayAreaView> facing = [];

    /// <summary>A card in the row was tapped: show its details.</summary>
    public event Action<CardBase>? CardPressed;

    InputBoard Input => input ?? throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
    ArcDriver Driver => driver ?? throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
    Control BoardRoot => boardRoot ?? throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");

    public override void _Ready()
    {
        base._Ready();
        ApplyLayout();
        if(Engine.IsEditorHint()) return;
        header = GetNode<PromptHeader>("%Header");
        fieldFocus = GetNode<FieldFocus>("%FieldFocus");
        // The field rect moves or resizes as the screen fills in (the row, the header, the buttons) or the layout changes:
        // the board is fitted again to where it ends up
        fieldFocus.ItemRectChanged += Refit;
        cardRow = GetNode<SelectionGrid>("%CardRow");
        buttons = GetNode<PromptButtons>("%Buttons");
        place = new DropChoice(PlaceText);
        cardRow.CardPressed += card => CardPressed?.Invoke(card.Card);
    }

    /// <summary>The board this screen enlarges: its input, its driver (zone views, play area views) and its root node.</summary>
    public void Attach(InputBoard input, ArcDriver driver, Control boardRoot)
    {
        this.input = input;
        this.driver = driver;
        this.boardRoot = boardRoot;
    }

    #region Choosing spaces
    /// <summary>
    /// Between <paramref name="minimum"/> and <paramref name="maximum"/> of <paramref name="candidates"/>, in the order
    /// picked; nothing when cancelled (<paramref name="canCancel"/>).
    /// </summary>
    public async Task<IReadOnlyList<ICardSpace>> ChooseZones(IReadOnlyList<ICardSpace> candidates, int minimum, int maximum, string hint, bool canCancel)
    {
        await Begin(hint, candidates, withRow: false);
        try
        {
            buttons.CanCancel = canCancel;
            if(minimum == 1 && maximum == 1 && ConfirmSinglePick)
            {
                // One, confirmed: a tap picks (numbered), a tap elsewhere moves the pick, OK answers
                ICardSpace? pick = null;
                buttons.ShowsOk = true;
                while(true)
                {
                    buttons.CanConfirm = pick is not null;
                    using var scope = Input.Scope().Zones(candidates).Numbered(pick is null ? [] : [ pick ]);
                    var (gesture, button) = await Next(scope);
                    if(button == PromptButton.Cancel) return [];
                    if(button == PromptButton.Ok && pick is not null) return [ pick ];
                    if(gesture is ZoneClicked { Zone: var zone })
                    {
                        pick = ReferenceEquals(pick, zone) ? null : zone;
                        PicksChanged?.Invoke(pick is null ? [] : [ pick ]);
                    }
                }
            }
            if(minimum == 1 && maximum == 1)
            {
                // One: the tap answers
                buttons.ShowsOk = false;
                while(true)
                {
                    using var scope = Input.Scope().Zones(candidates);
                    var (gesture, button) = await Next(scope);
                    if(button == PromptButton.Cancel) return [];
                    if(gesture is ZoneClicked { Zone: var zone }) return [ zone ];
                }
            }

            var chosen = new CardSelection<ICardSpace>(candidates, minimum, maximum);
            buttons.ShowsOk = true;
            buttons.ListenToUpdates(chosen);
            header.ListenToUpdates(chosen);
            while(true)
            {
                // Picked spaces can always be tapped again to drop them; the others while there's room
                using var scope = Input.Scope().Zones(chosen.CanPickMore ? candidates : chosen.Picks).Numbered(chosen.Picks);
                var (gesture, button) = await Next(scope);
                switch(button, gesture)
                {
                    case (PromptButton.Ok, _):
                        return chosen.Picks.ToList();
                    case (PromptButton.Cancel, _):
                        return [];
                    case (_, ZoneClicked { Zone: var zone }):
                        chosen.Toggle(zone);
                        PicksChanged?.Invoke(chosen.Picks);
                        break;
                }
            }
        }
        finally
        {
            End();
        }
    }
    #endregion

    #region Placing cards
    /// <summary>The placements answering <paramref name="question"/> (checked by the caller with its Expect); none when cancelled.</summary>
    public async Task<IReadOnlyList<Placement<TCard, TSpace>>> Assign<TCard, TSpace>(Assigning<TCard, TSpace> question)
        where TCard : CardBase
        where TSpace : class, ISingleSpace, ICardDestination<TCard>
    {
        await Begin(question.Prompt, question.Spaces.Cast<ICardSpace>().ToList(), withRow: true);
        var placements = new List<Placement<TCard, TSpace>>();
        try
        {
            buttons.ShowsOk = true;
            buttons.CanCancel = question.CanCancel;
            while(true)
            {
                var unplaced = question.Cards.Where(card => !placements.Any(placed => ReferenceEquals(placed.Card, card))).ToList();
                bool IsFree(TSpace space) => !placements.Any(placed => ReferenceEquals(placed.Space, space));
                bool roomLeft = placements.Count < question.Maximum;
                // A tap on a space places the leftmost card still in the row
                var next = roomLeft ? unplaced.FirstOrDefault() : null;

                header.ShowCount(placements.Count, question.Maximum);
                buttons.CanConfirm = placements.Count >= question.Minimum;
                foreach(var item in cardRow.Show(unplaced)) item.Draggable = roomLeft;

                using var scope = Input.Scope();
                if(next is not null) scope.Zones(question.FindSpacesForCard(next).Where(IsFree));
                foreach(var placed in placements) scope.Cards(placed.Space);
                scope.Numbered(placements.Select(placed => (ICardSpace)placed.Space));
                if(roomLeft)
                {
                    foreach(var space in question.Spaces.Where(IsFree))
                    {
                        scope.Drop(space, card => card is TCard dragged && Refs.Has(unplaced, dragged) && question.CanPlace(dragged, space) ? [ place ] : []);
                    }
                }

                var (gesture, button) = await Next(scope);
                switch(button, gesture)
                {
                    case (PromptButton.Ok, _):
                        return placements;
                    case (PromptButton.Cancel, _):
                        return [];
                    case (_, ZoneClicked { Zone: TSpace space }) when next is not null:
                        Place(placements, next, space);
                        break;
                    case (_, CardDropped { Card: TCard card, To: TSpace space }):
                        Place(placements, card, space);
                        break;
                    case (_, CardClicked { Zone: var zone }):
                        placements.RemoveAll(placed => ReferenceEquals(placed.Space, zone));
                        Driver.ViewOf(zone).Resync();
                        break;
                }
            }
        }
        finally
        {
            // The previews go: the board shows the game again (the placements arrive as moves once answered)
            foreach(var space in question.Spaces) Driver.ViewOf(space).Resync();
            End();
        }
    }

    /// <summary>
    /// Between <paramref name="minimum"/> and <paramref name="maximum"/> of <paramref name="cards"/> put on one zone that
    /// holds several (e.g. a back stage), in the order placed; nothing when cancelled. The row holds the cards still to
    /// place: a tap on the zone places the leftmost one, or a row card is dragged onto it. Placed cards show in the zone
    /// after the ones already there (a preview: nothing moves until OK), and a tap on one takes it back.
    /// </summary>
    public async Task<IReadOnlyList<TCard>> PlaceInGroup<TCard>(IReadOnlyList<TCard> cards, ICardSpace space, int minimum, int maximum, string hint, bool canCancel)
        where TCard : CardBase
    {
        await Begin(hint, [ space ], withRow: true);
        var placed = new List<TCard>();
        try
        {
            buttons.ShowsOk = true;
            buttons.CanCancel = canCancel;
            while(true)
            {
                var unplaced = cards.Where(card => !Refs.Has(placed, card)).ToList();
                bool roomLeft = placed.Count < maximum && unplaced.Count > 0;

                header.ShowCount(placed.Count, maximum);
                buttons.CanConfirm = placed.Count >= minimum;
                foreach(var item in cardRow.Show(unplaced)) item.Draggable = roomLeft;

                using var scope = Input.Scope();
                if(roomLeft)
                {
                    scope.Zones([ space ]);
                    scope.Drop(space, card => card is TCard dragged && Refs.Has(unplaced, dragged) ? [ place ] : []);
                }
                scope.Cards(space, card => card is TCard shown && Refs.Has(placed, shown));

                var (gesture, button) = await Next(scope);
                switch(button, gesture)
                {
                    case (PromptButton.Ok, _):
                        return placed;
                    case (PromptButton.Cancel, _):
                        return [];
                    case (_, ZoneClicked) when roomLeft:
                        placed.Add(unplaced[0]);
                        break;
                    case (_, CardDropped { Card: TCard card }):
                        placed.Add(card);
                        break;
                    case (_, CardClicked { Card: TCard card }):
                        Refs.Remove(placed, card);
                        break;
                }
                PreviewGroup(space, placed);
            }
        }
        finally
        {
            // The previews go: the board shows the game again (the cards arrive as moves once answered)
            Driver.ViewOf(space).Resync();
            End();
        }
    }

    #region Picking cards on the field
    /// <summary>
    /// Between <paramref name="minimum"/> and <paramref name="maximum"/> of <paramref name="targets"/> (cards on the field,
    /// in zones of one card or several), in the order picked; nothing when cancelled. The play areas holding them are
    /// enlarged and they're tapped. With <paramref name="row"/> (e.g. the cheer to attach), the row shows what each pick
    /// takes: a tap on a target picks it for the leftmost card left in the row, or a row card is dragged onto a target.
    /// One pick answers at once (unless <see cref="ConfirmSinglePick"/>); several are counted, a tap on a picked card drops
    /// it, then OK.
    /// </summary>
    public async Task<IReadOnlyList<TCard>> PickCardsOnField<TCard>(IReadOnlyList<TCard> targets, int minimum, int maximum, string hint, bool canCancel, IReadOnlyList<CardBase>? row = null)
        where TCard : CardBase
    {
        var zoneOf = targets.ToDictionary(target => (CardBase)target, ZoneShowing, ReferenceEqualityComparer.Instance);
        var zones = zoneOf.Values.Distinct(ReferenceEqualityComparer.Instance).Cast<ICardSpace>().ToList();
        bool answersOnPick = maximum == 1 && !ConfirmSinglePick;
        await Begin(hint, zones, withRow: row is not null);
        var picked = new List<TCard>();
        try
        {
            buttons.ShowsOk = !answersOnPick;
            buttons.CanCancel = canCancel;
            while(true)
            {
                bool roomLeft = picked.Count < maximum && (row is null || picked.Count < row.Count);
                header.ShowCount(picked.Count, maximum);
                buttons.CanConfirm = picked.Count >= minimum;
                if(row is not null)
                {
                    foreach(var item in cardRow.Show(row.Skip(picked.Count))) item.Draggable = roomLeft;
                }

                using var scope = Input.Scope();
                foreach(var zone in zones)
                {
                    scope.Cards(zone, card => card is TCard target && Refs.Has(targets, target) && (roomLeft || Refs.Has(picked, target)));
                }
                scope.Numbered(picked.Select(target => zoneOf[target]).OfType<ISingleSpace>().Cast<ICardSpace>());

                // A row card dropped on a target that's still free
                var dropped = new TaskCompletionSource<TCard>();
                var dropTargets = row is null || !roomLeft ? [] : targets.Where(target => !Refs.Has(picked, target))
                    .Select(target => new CardOnCardDrop(NodeShowing(target, zoneOf[target]), dragged => Refs.Has(row, dragged), DropHoverTint, () => dropped.TrySetResult(target)))
                    .ToList();
                foreach(var target in dropTargets) CardDrag.Register(target);
                try
                {
                    var next = Next(scope);
                    var first = await Task.WhenAny(next, dropped.Task);
                    TCard? pick = null;
                    if(first == dropped.Task) pick = await dropped.Task;
                    else
                    {
                        var (gesture, button) = await next;
                        switch(button, gesture)
                        {
                            case (PromptButton.Ok, _):
                                return picked;
                            case (PromptButton.Cancel, _):
                                return [];
                            case (_, CardClicked { Card: TCard card }) when Refs.Has(picked, card):
                                Refs.Remove(picked, card);
                                break;
                            case (_, CardClicked { Card: TCard card }):
                                pick = card;
                                break;
                        }
                    }
                    if(pick is null) continue;
                    if(answersOnPick) return [ pick ];
                    picked.Add(pick);
                }
                finally
                {
                    foreach(var target in dropTargets) target.Release();
                }
            }
        }
        finally
        {
            End();
        }
    }

    // The zone on the board showing card
    private ICardSpace ZoneShowing(CardBase card)
        => Driver.Views.FirstOrDefault(view => view.Displayed.Cards.Any(shown => ReferenceEquals(shown.Card, card)))?.Space
            ?? throw new InvalidOperationException($"{card} isn't shown on the board, so it can't be picked on the field");

    // The card node showing card in zone's view
    private Card NodeShowing(CardBase card, ICardSpace zone)
        => ((Node)Driver.ViewOf(zone)).Descendants<Card>().FirstOrDefault(node => ReferenceEquals(node.CurrentCard, card))
            ?? throw new InvalidOperationException($"{card} has no card node in {((Node)Driver.ViewOf(zone)).Name}");

    /// <summary>A card on the board taking a dragged card onto itself: tinted while one it takes hovers, dropping picks it.</summary>
    private sealed class CardOnCardDrop(Card node, Func<CardBase, bool> takes, Color hoverTint, Action dropped) : ICardDropTarget
    {
        readonly Color normal = node.Modulate;

        public Control DropRegion => node;
        public bool AcceptsCard(Card card) => card.CurrentCard is { } dragged && takes(dragged);
        public void DropCard(Card card)
        {
            SetCardHovering(false);
            dropped();
        }
        public void SetCardHovering(bool hovering)
        {
            if(GodotObject.IsInstanceValid(node)) node.Modulate = hovering ? hoverTint : normal;
        }

        public void Release()
        {
            CardDrag.Unregister(this);
            SetCardHovering(false);
        }
    }
    #endregion

    // Shows the zone as it is with placed after its cards, until the board is resynced
    private void PreviewGroup<TCard>(ICardSpace space, IReadOnlyList<TCard> placed) where TCard : CardBase
    {
        var zoneView = Driver.ViewOf(space);
        var view = zoneView as CardLineStatic
            ?? throw new NotSupportedException($"{((Node)zoneView).Name} can't preview placed cards: show its zone with a {nameof(CardLineStaticBound)}");
        zoneView.Resync();
        foreach(var card in placed)
        {
            var node = CardScenes.Create(card);
            node.IsFront = true;
            view.AddCard(node);
        }
    }

    // Shows card on space, until the board is resynced
    private void Place<TCard, TSpace>(List<Placement<TCard, TSpace>> placements, TCard card, TSpace space)
        where TCard : CardBase
        where TSpace : class, ISingleSpace, ICardDestination<TCard>
    {
        placements.Add(new Placement<TCard, TSpace>(card, space));
        var view = Driver.ViewOf(space) as CardArea
            ?? throw new NotSupportedException($"{((Node)Driver.ViewOf(space)).Name} can't preview a placed card: show its zone with a {nameof(CardArea)}");
        view.ClearCard();
        var node = CardScenes.Create(card);
        node.IsFront = true;
        view.AddCard(node);
    }
    #endregion

    #region Screen
    // Opens the screen and enlarges the play areas holding spaces (the whole board for spaces outside them)
    private async Task Begin(string hint, IReadOnlyList<ICardSpace> spaces, bool withRow)
    {
        UpdatePrompt(hint);
        header.Hint = hint;
        header.HideCount();
        buttons.Unfollow();
        cardRow.Clear();
        cardRow.Visible = withRow;

        // A space outside every play area (e.g. YuGiOh's Extra Monster Zones, between both sides) adds only its own view,
        // so the field shown is the player's side and that zone, not the whole board
        focusAreas = [];
        foreach(var space in spaces)
        {
            var spaceView = (Node)Driver.ViewOf(space);
            var area = Driver.AreaHolding(spaceView);
            var view = area is not null ? Driver.AreaViews[area] : spaceView as Control ?? BoardRoot;
            if(!focusAreas.Contains(view)) focusAreas.Add(view);
        }
        if(focusAreas.Contains(BoardRoot)) focusAreas = [ BoardRoot ];
        focusSpaces = spaces.Select(space => Driver.ViewOf(space)).OfType<Control>().ToList();
        facing = focusAreas.OfType<PlayAreaView>().ToList();

        // Laid out first: the focus rect is where the screen's layout puts it
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        ApplyFocus();
    }

    private void End()
    {
        ReleaseFocus();
        header.HideCount();
        buttons.Unfollow();
        cardRow.Clear();
        Close();
    }

    private void ApplyFocus()
    {
        if(!EnlargesField || IsCollapsed || focusAreas.Count == 0) return;
        foreach(var area in facing) area.FaceViewer(true);
        fieldFocus.Focus(BoardRoot, focusAreas, focusSpaces);
    }

    private void ReleaseFocus()
    {
        fieldFocus.Release();
        foreach(var area in facing) area.FaceViewer(false);
    }

    // Collapsed, the board shows as it is; back up, it's enlarged again once the layer is back in place
    protected override async void OnCollapsedChanged(bool collapsed)
    {
        if(!ReferenceEquals(Current, this)) return;
        if(collapsed)
        {
            ReleaseFocus();
            return;
        }
        while(Layer is { } layer && !IsCollapsed && !Mathf.IsZeroApprox(layer.Position.Y))
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        if(ReferenceEquals(Current, this) && !IsCollapsed) ApplyFocus();
    }

    // The next gesture the scope allows, or a press of OK / Cancel, whichever comes first
    private async Task<(IGesture? Gesture, PromptButton? Button)> Next(InputScope scope)
    {
        var gesture = scope.Next();
        var button = buttons.NextPress();
        var first = await Task.WhenAny(gesture, button);
        return first == button ? (null, await button) : (await gesture, null);
    }
    #endregion
}
