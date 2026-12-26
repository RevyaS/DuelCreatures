using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using Godot;

/// <summary>What the player did on the counter screen: the counters picked so far, and the [Counter] event swiped up, if that's why it closed.</summary>
public sealed record CounterAnswer(IReadOnlyList<CardBase> Picked, CardBase? Event);

/// <summary>
/// The counter step: the attacking card (%Attacker) and the one attacked (%Attacked) with their powers under them
/// (%AttackerPower, %AttackedPower), the prompt (%Prompt), and one %Grid of the hand cards that can counter. A tap picks a
/// card for its counter, and the attacked card's power shows with the picks; a [Counter] event is swiped up to use it at
/// once. %Buttons: Counter answers the picks, No Counter answers none. A tap also shows a card's details. Laid out in
/// OnePieceCounterView.tscn.
/// </summary>
[Tool]
public partial class OnePieceCounterView : InputView
{
    [Export] public string PromptText { get; set; } = "Tap cards to counter with; swipe a [Counter] event up to use it";
    /// <summary>The attacked card's power while it withstands the attack.</summary>
    [Export] public Color HoldsColor { get; set; } = new(0.35f, 0.7f, 1f);
    /// <summary>The attacked card's power while it loses the battle.</summary>
    [Export] public Color LosesColor { get; set; } = new(1f, 0.35f, 0.3f);

    TappableCard Attacker = null!, Attacked = null!;
    Label AttackerPower = null!, AttackedPower = null!;
    PromptHeader Prompt = null!;
    SelectionGrid Grid = null!;
    PromptButtons Buttons = null!;

    public event Action<CardBase>? CardPressed;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        Attacker = GetNode<TappableCard>($"%{nameof(Attacker)}");
        Attacked = GetNode<TappableCard>($"%{nameof(Attacked)}");
        AttackerPower = GetNode<Label>($"%{nameof(AttackerPower)}");
        AttackedPower = GetNode<Label>($"%{nameof(AttackedPower)}");
        Prompt = GetNode<PromptHeader>($"%{nameof(Prompt)}");
        Grid = GetNode<SelectionGrid>($"%{nameof(Grid)}");
        Buttons = GetNode<PromptButtons>($"%{nameof(Buttons)}");
        foreach(var shown in new[] { Attacker, Attacked }) shown.Pressed += () => CardPressed?.Invoke(shown.Card);
        Grid.CardPressed += item => CardPressed?.Invoke(item.Card);
    }

    /// <summary>
    /// The counters picked among <paramref name="counters"/> against <paramref name="battle"/>'s attack, starting from
    /// <paramref name="picked"/>; or, as soon as one of <paramref name="events"/> is swiped up, that one.
    /// </summary>
    public async Task<CounterAnswer> Ask(OnePieceBattle battle, IReadOnlyList<CardBase> counters, IReadOnlyList<CardBase> events, IReadOnlyList<CardBase> picked, OnePieceCardTags tags)
    {
        var attacked = battle.AttackedUnit ?? throw new InvalidOperationException("A counter was asked for an attack on nothing");
        var offered = counters.Concat(events).ToList();
        var selection = new CardSelection<CardBase>(offered, 0, offered.Count);
        foreach(var card in picked.Where(counters.ContainsSame)) selection.Toggle(card);
        var attackPower = ShowUnit(Attacker, AttackerPower, battle.Attack.Attacker, 0);

        void Preview()
        {
            var power = ShowUnit(Attacked, AttackedPower, attacked, selection.Picks.Sum(CounterOf));
            AttackedPower.AddThemeColorOverride("font_color", power > attackPower ? HoldsColor : LosesColor);
            Buttons.CanConfirm = selection.Count > 0;
        }

        UpdatePrompt(PromptText);
        try
        {
            Prompt.Hint = PromptText;
            Prompt.HideCount();
            Buttons.ShowsOk = true;
            Buttons.CanCancel = true;
            var used = new TaskCompletionSource<CardBase>();
            foreach(var item in Grid.LoadCards(selection, card => card).Where(item => events.ContainsSame(item.Card)))
            {
                item.Selectable = false;
                item.Tag = tags.CounterEvent;
                item.Gestures.Swipes = true;
                item.Gestures.Swiped += direction =>
                {
                    if(direction == GestureDetector.SwipeDirection.Up) used.TrySetResult(item.Card);
                };
            }
            selection.Changed += Preview;
            Preview();

            var pressed = Buttons.NextPress();
            if(await Task.WhenAny(pressed, used.Task) == used.Task) return new(selection.Picks.ToList(), await used.Task);
            return new(await pressed == PromptButton.Ok ? selection.Picks.ToList() : [], null);
        }
        finally
        {
            selection.Changed -= Preview;
            Grid.Clear();
            Close();
        }
    }

    private static int CounterOf(CardBase card) => (card as OnePieceCharacterCard)?.Counter ?? 0;

    // The unit as it is in play, its power raised by what's picked; returns that power
    private static int ShowUnit(TappableCard shown, Label powerLabel, CardInPlay unit, int raisedBy)
    {
        var state = CharacterState.Of(unit);
        state = state with { Power = state.Power + raisedBy };
        if(shown.CardNode?.CurrentCard.IsSame(unit.Card) != true) shown.Show(unit.Card);
        ((OnePieceCardComponent)shown.CardNode!).ShowInPlay(state);
        powerLabel.Text = state.Power.ToString();
        return state.Power;
    }
}
