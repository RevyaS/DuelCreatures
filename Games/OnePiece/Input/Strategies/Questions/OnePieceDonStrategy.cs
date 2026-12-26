using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Setup;

/// <summary>
/// Which DON!! of a cost area: a cost to rest, some to stand or give by a skill. They're all alike, so they aren't asked
/// for: as many as the question takes, rested ones first.
/// </summary>
public sealed class OnePieceDonStrategy(OnePieceInput input) : QuestionStrategy<CardBase>
{
    public override bool Handles(Choosing<CardBase> question)
        => question.Offered.All(card => card is OnePieceDonCard) && Areas.Any(area => question.Offered.All(area.Cards.ContainsSame));

    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question)
    {
        var area = Areas.First(area => question.Offered.All(area.Cards.ContainsSame));
        var restedFirst = question.Offered.OrderByDescending(don => area.OrientationOf(don) == Orientation.HORIZONTAL).ToList();
        for(int count = question.Maximum; count >= question.Minimum; count--)
        {
            var picks = restedFirst.Take(count).ToList();
            if(question.CanAnswer(picks)) return Task.FromResult<IReadOnlyList<CardBase>>(picks);
        }
        throw new InvalidOperationException($"No number of the {question.Offered.Count} DON!! offered answers \"{question.Prompt}\"");
    }

    private IEnumerable<DonArea> Areas => [ input.PlayArea.DonArea, input.OpponentPlayArea.DonArea ];
}
