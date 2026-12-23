using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// Picks who answers a question: the first strategy that handles it. The lists are in order, the most specific first:
/// the game's own strategies, then the ones every game shares.
/// </summary>
public sealed class QuestionRouter(IReadOnlyList<IQuestionStrategy> questions, IReadOnlyList<IConfirmationStrategy> confirmations)
{
    /// <summary>The player's picks, not checked yet (the caller's Expect does).</summary>
    public Task<IReadOnlyList<T>> Answer<T>(Choosing<T> question)
    {
        if(question.Offered.Count == 0) return Task.FromResult<IReadOnlyList<T>>([]);
        if(typeof(ICardSpace).IsAssignableFrom(typeof(T))) return AnswerAs(question, zone => (ICardSpace)zone!);
        if(typeof(CardBase).IsAssignableFrom(typeof(T))) return AnswerAs(question, card => (CardBase)(object)card!);
        if(question is Choosing<CardInPlay>) return AnswerAs(question, one => ((CardInPlay)(object)one!).Card);
        return AskFirst(question);
    }

    public Task<bool> Confirm(Confirmation question)
        => (confirmations.FirstOrDefault(strategy => strategy.Handles(question))
            ?? throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(bool))).Answer(question);

    // Asks about what each offered one is shown as (a circle as a zone, a unit as its card), and answers with the offered ones
    private async Task<IReadOnlyList<T>> AnswerAs<T, TShown>(Choosing<T> question, Func<T, TShown> show) where TShown : class
    {
        var picked = await AskFirst(question.ShownAs(show));
        return picked.Select(shown => question.Offered.First(one => show(one).IsSame(shown))).ToList();
    }

    private Task<IReadOnlyList<T>> AskFirst<T>(Choosing<T> question)
        => (questions.FirstOrDefault(strategy => strategy.Handles(question))
            ?? throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(T))).Answer(question);
}
