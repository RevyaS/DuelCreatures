using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// A new center when the center is empty (it was downed): on the board, drag a back stage member onto the center
/// (<b>Center</b>), or tap it. Answers the FillCenterWhenEmptyBasePhase question (reset and end phases).
/// </summary>
public sealed class HololiveNewCenterStrategy(HololiveInput input)
{
    public static class Text
    {
        public static string Hint = "Your center is empty: drag a back stage member onto the center";
    }

    public static class Choices
    {
        public static readonly DropChoice Center = new("Center");
    }

    /// <summary>Whether this strategy answers <paramref name="purpose"/>.</summary>
    public static bool Answers(IQuestionPurpose purpose) => purpose is FillCenterWhenEmptyBasePhase;

    public async Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question)
    {
        var area = input.PlayArea;
        bool Offered(CardBase card) => Refs.Has(question.Offered, card);
        using var scope = input.Board.Scope()
            .Cards(area.Back, Offered)
            .Drag(area.Back, Offered)
            .Drop(area.Center, card => Offered(card) ? [ Choices.Center ] : [])
            .Hint(Text.Hint);
        return await scope.Next() switch
        {
            CardDropped { Card: var card } => [ card ],
            CardClicked { Card: var card } => [ card ],
            var other => throw new System.InvalidOperationException($"{nameof(HololiveNewCenterStrategy)} allowed {other} but doesn't handle it"),
        };
    }
}
