using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;

/// <summary>"Attack or Defense Position?": the monster in each position offered, on the card choice panel.</summary>
public sealed class YuGiOhBattlePositionStrategy(YuGiOhInput input) : QuestionStrategy<BattlePosition>
{
    public static class Text
    {
        public static string Attack = "Attack";
        public static string Defense = "Defense";
    }

    public override bool Handles(Choosing<BattlePosition> question) => question.Purpose is BattlePositionQuestion && ChoicesOf(question).Count > 0;

    public override async Task<IReadOnlyList<BattlePosition>> Answer(Choosing<BattlePosition> question)
    {
        var monster = ((BattlePositionQuestion)question.Purpose).Monster;
        // A face-down card shows the player's own back
        var sleeve = input.ViewOf(input.PlayArea.Deck).Sleeve;
        var picked = await input.CardChoice.Choose(monster, question.Prompt, ChoicesOf(question), cancellable: false, sleeve);
        return [ picked!.Value ];
    }

    // Attack: the monster upright; Defense: lying sideways, face up (or face down when that's the only Defense offered)
    private static List<CardChoice<BattlePosition>> ChoicesOf(Choosing<BattlePosition> question)
    {
        List<CardChoice<BattlePosition>> choices = [];
        if(question.Offered.Contains(BattlePosition.FaceUpAttack)) choices.Add(new(BattlePosition.FaceUpAttack, Text.Attack, FaceUp: true, Sideways: false));
        if(question.Offered.Contains(BattlePosition.FaceUpDefense)) choices.Add(new(BattlePosition.FaceUpDefense, Text.Defense, FaceUp: true, Sideways: true));
        else if(question.Offered.Contains(BattlePosition.FaceDownDefense)) choices.Add(new(BattlePosition.FaceDownDefense, Text.Defense, FaceUp: false, Sideways: true));
        return choices;
    }
}
