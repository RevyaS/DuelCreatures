using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;

/// <summary>
/// Which Imaginary Gift to get (GiftQuestion), which ArC asks as every gift on every circle at once: first the kind, on the gift screen,
/// then the circle it marks, if it marks one, on the enlarged field. With one kind left (every later gift is the same as the first) only the circle is asked.
/// </summary>
public sealed class GiftStrategy(GiftSelectView kindScreen, FieldSelectView circleScreen) : QuestionStrategy<VanguardGift>
{
    public static class Text
    {
        /// <summary>{0} is the gift's name.</summary>
        public static string Circle = "Tap the circle to put {0} on";
    }

    public override async Task<IReadOnlyList<VanguardGift>> Answer(Choosing<VanguardGift> question)
    {
        var kinds = question.Offered.Select(GiftKinds.KindOf).Distinct().ToList();
        var kind = kinds is [ var only ] ? only : await kindScreen.ChooseKind(question.Prompt, kinds);
        var gifts = question.Offered.Where(gift => GiftKinds.KindOf(gift) == kind).ToList();
        if(gifts.Count == 1) return gifts;

        var circles = gifts.Select(gift => (ICardSpace)GiftKinds.CircleOf(gift)!).ToList();
        var asked = new Choosing<ICardSpace>(circles, Quantity.Exactly(1), string.Format(Text.Circle, gifts[0].Name), question.Purpose) { AskedBy = question.AskedBy };
        var picked = (await circleScreen.ChooseZones(asked)).Single();
        return [ gifts.Single(gift => GiftKinds.CircleOf(gift).IsSame(picked)) ];
    }
}
