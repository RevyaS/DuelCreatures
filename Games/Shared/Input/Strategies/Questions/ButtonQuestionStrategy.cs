using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Setup;
using Godot;

/// <summary>Exactly one of anything no other strategy takes (e.g. the top or the bottom of the deck): a button each, in a dialog.</summary>
public sealed class ButtonQuestionStrategy(Node dialogParent) : IQuestionStrategy
{
    public bool Handles<T>(Choosing<T> question) => question.Minimum == 1 && question.Maximum == 1;

    public async Task<IReadOnlyList<T>> Answer<T>(Choosing<T> question)
        => [ await Prompts.Choose(dialogParent, question.Prompt, question.Offered.Select(item => new Prompts.Option<T>(item?.ToString() ?? "", item)).ToList()) ];
}
