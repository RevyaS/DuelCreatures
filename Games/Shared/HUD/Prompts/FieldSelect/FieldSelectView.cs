using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Field selection: the play areas holding the offered spaces are enlarged into %FieldFocus (the real board, scaled) and
/// the spaces are picked there (<see cref="FieldPicker"/>); %CardRow is only for placing cards. How each kind of
/// question is answered is a <see cref="FieldSelectStrategy{TAnswer}"/>. How the field fits is set on %FieldFocus.
/// Give it the board with <see cref="Attach"/>.
/// </summary>
[Tool]
public partial class FieldSelectView : InputView
{
    /// <summary>The region shown on a space while a row card is dragged over it.</summary>
    [Export] public string PlaceText { get; set; } = "Place";
    /// <summary>The tag on the card selected, where it's confirmed before it answers (<see cref="ConfirmCardOnField"/>).</summary>
    [Export] public string SelectedText { get; set; } = "Selected";
    /// <summary>What OK reads there.</summary>
    [Export] public string ConfirmText { get; set; } = "Confirm";

    [ExportGroup("Field")]
    /// <summary>The top area's share of the height (skill banner, details, header), against <see cref="FieldShare"/>.</summary>
    [Export(PropertyHint.Range, "0.0, 4.0, 0.05, or_greater")]
    public float TopShare { get; set { field = value; ApplyLayout(); } } = 0.75f;
    /// <summary>The field rect's share of the height, against <see cref="TopShare"/>; the bottom row and buttons take what they need.</summary>
    [Export(PropertyHint.Range, "0.1, 4.0, 0.05, or_greater")]
    public float FieldShare { get; set { field = value; ApplyLayout(); } } = 1.25f;
    /// <summary>The tint of a card a dragged card would be dropped on (picking cards on the field).</summary>
    [ExportGroup("")]
    [Export] public Color DropHoverTint { get; set; } = new(1f, 0.85f, 0.2f);

    // The layout follows the exports, in the editor too (looked up each time: fields reset after a C# rebuild)
    private void ApplyLayout()
    {
        if(!IsInsideTree()) return;
        if(GetNodeOrNull<Control>("%SwipeArea") is { } top) top.SizeFlagsStretchRatio = TopShare;
        if(GetNodeOrNull<FieldFocus>("%FieldFocus") is { } focus) focus.SizeFlagsStretchRatio = FieldShare;
    }

    // Null in the editor
    EnlargedField enlarged = null!;
    FieldPicker picker = null!;
    DropChoice place = null!;

    InputBoard? input;
    ArcDriver? driver;
    Control? boardRoot;

    public event Action<CardBase>? CardPressed;

    InputBoard Input => input ?? throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
    ArcDriver Driver => driver ?? throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
    Control BoardRoot => boardRoot ?? throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");

    public override void _Ready()
    {
        base._Ready();
        ApplyLayout();
        if(Engine.IsEditorHint()) return;
        enlarged = new(this, GetNode<FieldFocus>("%FieldFocus"));
        var cardRow = GetNode<SelectionGrid>("%CardRow");
        picker = new(GetNode<PromptHeader>("%Header"), GetNode<PromptButtons>("%Buttons"), cardRow);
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

    #region Questions
    /// <summary>
    /// The spaces answering <paramref name="question"/>, in the order picked; nothing when cancelled. The prompt is the
    /// question's unless <paramref name="hint"/> says otherwise.
    /// </summary>
    public Task<IReadOnlyList<ICardSpace>> ChooseZones(Choosing<ICardSpace> question, string? hint = null)
        => Ask(new ZonePickingStrategy(question, hint ?? question.Prompt));

    /// <summary>The placements answering <paramref name="question"/> (checked by the caller with its Expect); none when cancelled.</summary>
    public Task<IReadOnlyList<Placement<TCard, TSpace>>> Assign<TCard, TSpace>(Assigning<TCard, TSpace> question)
        where TCard : CardBase
        where TSpace : class, ISingleSpace, ICardDestination<TCard>
        => Ask(new CardPlacingStrategy<TCard, TSpace>(question, place, Driver));

    /// <summary>The cards answering <paramref name="question"/> put on <paramref name="space"/>, a zone holding several, in the order placed; nothing when cancelled.</summary>
    public Task<IReadOnlyList<TCard>> PlaceInGroup<TCard>(Choosing<TCard> question, ICardSpace space) where TCard : CardBase
        => Ask(new GroupPlacingStrategy<TCard>(question, space, place, Driver));

    /// <summary>
    /// The cards on the field answering <paramref name="question"/>, in the order picked; nothing when cancelled.
    /// <paramref name="row"/>: what each pick takes, in order (e.g. the cheer to attach). <paramref name="declineText"/>:
    /// what Cancel reads, when it isn't the screen's own.
    /// </summary>
    public Task<IReadOnlyList<TCard>> PickCardsOnField<TCard>(Choosing<TCard> question, IReadOnlyList<CardBase>? row = null, string? declineText = null) where TCard : CardBase
        => Ask(new FieldCardPickingStrategy<TCard>(question, row, Driver, DropHoverTint, declineText));

    /// <summary>
    /// The one card on the field answering <paramref name="question"/>, selected and then confirmed, so the cards can be read
    /// before choosing: a tap also shows the card's details with <paramref name="read"/>. <paramref name="row"/>: what it takes.
    /// </summary>
    public Task<IReadOnlyList<TCard>> ConfirmCardOnField<TCard>(Choosing<TCard> question, Action<CardDetail> read, IReadOnlyList<CardBase>? row = null) where TCard : CardBase
        => question is { Minimum: 1, Maximum: 1 }
            ? Ask(new FieldCardPickingStrategy<TCard>(question, row, Driver, DropHoverTint, confirmation: new(SelectedText, ConfirmText, read)))
            : throw new ArgumentException($"\"{question.Prompt}\" asks for {question.Minimum}-{question.Maximum} cards, not exactly one", nameof(question));

    /// <summary>The answer <paramref name="strategy"/> gathers on the enlarged field (a game's own way to pick there); nothing when cancelled.</summary>
    public async Task<IReadOnlyList<TAnswer>> Ask<TAnswer>(FieldSelectStrategy<TAnswer> strategy)
    {
        UpdatePrompt(strategy.Prompt);
        try
        {
            picker.Show(strategy);
            Enlarge(strategy.Spaces);
            // Laid out first: the field rect is where the screen's layout puts it
            await enlarged.Fit();
            return await picker.Pick(strategy, Input);
        }
        finally
        {
            enlarged.Clear();
            Close();
        }
    }
    #endregion

    #region Enlarging
    // The play areas holding spaces (the whole board for spaces outside them)
    private void Enlarge(IReadOnlyList<ICardSpace> spaces)
    {
        // A space outside every play area (e.g. YuGiOh's Extra Monster Zones, between both sides) adds only its own view,
        // so the field shown is the player's side and that zone, not the whole board
        List<Control> areas = [];
        foreach(var space in spaces)
        {
            var spaceView = (Node)Driver.ViewOf(space);
            var area = Driver.AreaHolding(spaceView);
            var view = area is not null ? Driver.AreaViews[area] : spaceView as Control ?? BoardRoot;
            if(!areas.Contains(view)) areas.Add(view);
        }
        if(areas.Contains(BoardRoot)) areas = [ BoardRoot ];
        enlarged.Show(BoardRoot, areas, spaces.Select(space => Driver.ViewOf(space)).OfType<Control>().ToList(), areas.OfType<PlayAreaView>().ToList());
    }
    #endregion
}
