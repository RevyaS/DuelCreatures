using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;


/// <summary>Hololive's own answers to Choose and Confirm; every question it doesn't answer goes to the shared prompts.</summary>
public sealed class HololiveChoices(HololiveInput input) : GameChoices
{
    public override async Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question)
    {
        if(question.Purpose is HololiveMulliganQuestion purpose)
        {
            IReadOnlyList<CardBase> target = await new HololiveMulliganStrategy(input, purpose).Answer(question);
            return target;
        }
        return await base.ChooseCards(question);
    }
}
