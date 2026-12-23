using System.Threading.Tasks;
using ArC.CardGames.Setup;
using Godot;

/// <summary>Any Yes or No question: a dialog with <paramref name="yes"/> and <paramref name="no"/>.</summary>
public sealed class YesNoConfirmationStrategy(Node dialogParent, string yes, string no) : IConfirmationStrategy
{
    public bool Handles(Confirmation question) => true;
    public Task<bool> Answer(Confirmation question)
        => Prompts.Choose<bool>(dialogParent, question.Prompt, [ new Prompts.Option<bool>(yes, true), new Prompts.Option<bool>(no, false) ]);
}
