using System.Threading.Tasks;
using ArC.CardGames.Setup;

/// <summary>One kind of Yes or No question. The QuestionRouter asks the first strategy that handles it.</summary>
public interface IConfirmationStrategy
{
    bool Handles(Confirmation question);
    Task<bool> Answer(Confirmation question);
}
