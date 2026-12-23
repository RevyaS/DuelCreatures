using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Setup;

/// <summary>
/// One kind of "choose from these" question: <see cref="Handles"/> says whether a question is this kind,
/// <see cref="Answer"/> asks the player. The QuestionRouter asks the first strategy that handles a question.
/// Most derive from <see cref="QuestionStrategy{TAsked}"/>.
/// </summary>
public interface IQuestionStrategy
{
    bool Handles<T>(Choosing<T> question);
    Task<IReadOnlyList<T>> Answer<T>(Choosing<T> question);
}

/// <summary>
/// Answers questions offering <typeparamref name="TAsked"/>, all of them unless it says which (by the purpose, mostly).
/// Zones of any kind are asked as ICardSpace, cards of any kind and cards in play as CardBase (see QuestionRouter).
/// </summary>
public abstract class QuestionStrategy<TAsked> : IQuestionStrategy
{
    public virtual bool Handles(Choosing<TAsked> question) => true;
    /// <summary>The picks; nothing when declined (a question that may be cancelled).</summary>
    public abstract Task<IReadOnlyList<TAsked>> Answer(Choosing<TAsked> question);

    // Past the type check, T is TAsked: only the compiler doesn't know
    bool IQuestionStrategy.Handles<T>(Choosing<T> question) => question is Choosing<TAsked> asked && Handles(asked);
    async Task<IReadOnlyList<T>> IQuestionStrategy.Answer<T>(Choosing<T> question)
        => (IReadOnlyList<T>)await Answer((Choosing<TAsked>)(object)question);
}
