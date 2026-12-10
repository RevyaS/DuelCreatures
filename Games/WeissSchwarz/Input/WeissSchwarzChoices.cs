using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// Weiss Schwarz's own answers: every card pick goes to WeissSchwarzCardSelection (the mulligan, stage characters on the
/// field selection screen, the rest on the card selection screen). Choose and Confirm go to the shared prompts.
/// </summary>
public sealed class WeissSchwarzChoices(WeissSchwarzInput input) : GameChoices
{
    readonly WeissSchwarzCardSelection cardSelection = new(input);

    public override async Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question) => await cardSelection.Choose(question);
}
