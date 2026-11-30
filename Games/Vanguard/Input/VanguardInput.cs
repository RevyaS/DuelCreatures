using ArC.CardGames.Vanguard;

/// <summary>Everything Vanguard's strategies and prompts work with: what every game has (GameInput), and Vanguard's own screens.</summary>
public sealed class VanguardInput(
    VanguardInputProvider player,
    SelectFromCardList cardPicker,
    SelectCardsComponent handPicker,
    VanguardTriggerSelectScreen triggerSelect,
    VanguardGuardScreen guardScreen,
    VanguardCardTags cardTags)
    : GameInput<VanguardInputProvider, VanguardGameSession, VanguardPlayArea, VanguardBoardView>(player)
{
    /// <summary>Picking cards from a list, then Confirm (a heal, a soul blast, cards from the hand for a skill).</summary>
    public SelectFromCardList CardPicker { get; } = cardPicker;
    /// <summary>Picking cards by dragging them out of the hand into a panel (the mulligan).</summary>
    public SelectCardsComponent HandPicker { get; } = handPicker;
    /// <summary>Where a trigger's unit is picked, with the battle on top.</summary>
    public VanguardTriggerSelectScreen TriggerSelect { get; } = triggerSelect;
    /// <summary>Where guardians and interceptors are picked.</summary>
    public VanguardGuardScreen GuardScreen { get; } = guardScreen;
    /// <summary>The location tags on cards offered to pick.</summary>
    public VanguardCardTags CardTags { get; } = cardTags;
}
