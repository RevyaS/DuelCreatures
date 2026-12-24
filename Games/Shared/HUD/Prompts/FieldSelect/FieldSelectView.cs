using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Field selection: the play areas holding the offered spaces are enlarged into %FieldFocus (the real board, scaled) and
/// the spaces are picked there; %CardRow is only for placing cards. How each kind of question is answered is a
/// <see cref="FieldSelectStrategy{TAnswer}"/>, asked one gesture at a time. How the field fits is set on %FieldFocus.
/// Give it the board with <see cref="Attach"/>.
/// </summary>
[Tool]
public partial class FieldSelectView : InputView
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

    PromptHeader header = null!;
    // Null in the editor
    EnlargedField enlarged = null!;
    SelectionGrid cardRow = null!;
    PromptButtons buttons = null!;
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
        header = GetNode<PromptHeader>("%Header");
        enlarged = new(this, GetNode<FieldFocus>("%FieldFocus"));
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

    #region Questions
    /// <summary>
    /// The spaces answering <paramref name="question"/>, in the order picked; nothing when cancelled. The prompt is the
    /// question's unless <paramref name="hint"/> says otherwise.
    /// </summary>
    public Task<IReadOnlyList<ICardSpace>> ChooseZones(Choosing<ICardSpace> question, string? hint = null)
        => Ask(new ZonePickingStrategy(question, hint ?? question.Prompt, ConfirmSinglePick));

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
    /// <paramref name="row"/>: what each pick takes, in order (e.g. the cheer to attach).
    /// </summary>
    public Task<IReadOnlyList<TCard>> PickCardsOnField<TCard>(Choosing<TCard> question, IReadOnlyList<CardBase>? row = null) where TCard : CardBase
        => Ask(new FieldCardPickingStrategy<TCard>(question, row, ConfirmSinglePick, Driver, DropHoverTint));

    // Asks strategy one gesture at a time, until OK, Cancel or the pick that answers
    private async Task<IReadOnlyList<TAnswer>> Ask<TAnswer>(FieldSelectStrategy<TAnswer> strategy)
    {
        await Open(strategy.Prompt, strategy.Spaces, withRow: strategy.Row is not null);
        try
        {
            buttons.ShowsOk = !strategy.AnswersOnPick;
            buttons.CanCancel = strategy.CanCancel;
            while(true)
            {
                if(strategy.ShowsCount) header.ShowCount(strategy.Answer.Count, strategy.Maximum);
                buttons.CanConfirm = strategy.CanConfirm;
                if(strategy.Row is { } row)
                {
                    foreach(var item in cardRow.Show(row)) item.Draggable = strategy.CanDragRow;
                }

                using var scope = Input.Scope();
                strategy.Offer(scope);
                var (gesture, button) = await Next(scope, strategy.OfferDrops());
                if(button == PromptButton.Ok) return strategy.Answer.ToList();
                if(button == PromptButton.Cancel) return [];
                strategy.Take(gesture!);
                if(strategy.AnswersOnPick && strategy.Answer.Count > 0) return strategy.Answer.ToList();
            }
        }
        finally
        {
            strategy.End();
            Shut();
        }
    }

    // The next gesture the scope or the drops allow, or a press of OK / Cancel, whichever comes first
    private async Task<(IGesture? Gesture, PromptButton? Button)> Next(InputScope scope, IReadOnlyList<CardOnCardDrop> drops)
    {
        foreach(var drop in drops) drop.Register();
        try
        {
            var button = buttons.NextPress();
            var first = await Task.WhenAny([ scope.Next(), button, ..drops.Select(drop => drop.Dropped) ]);
            return first == button ? (null, await button) : (await (Task<IGesture>)first, null);
        }
        finally
        {
            foreach(var drop in drops) drop.Dispose();
        }
    }
    #endregion

    #region Screen
    // Opens the screen and enlarges the play areas holding spaces (the whole board for spaces outside them)
    private async Task Open(string hint, IReadOnlyList<ICardSpace> spaces, bool withRow)
    {
        UpdatePrompt(hint);
        header.Hint = hint;
        header.HideCount();
        cardRow.Clear();
        cardRow.Visible = withRow;
        if(EnlargesField) Enlarge(spaces);
        // Laid out first: the field rect is where the screen's layout puts it
        await enlarged.Fit();
    }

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

    private void Shut()
    {
        enlarged.Clear();
        header.HideCount();
        cardRow.Clear();
        Close();
    }
    #endregion
}
