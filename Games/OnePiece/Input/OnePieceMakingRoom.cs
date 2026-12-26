using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;

/// <summary>
/// Which Character makes room for one played onto a full row. The player picks it before the play is answered, so it can
/// still be taken back; ArC asks only once the play is under way (MakeRoomQuestion), and gets that pick
/// (OnePieceMakeRoomStrategy).
/// </summary>
public sealed class OnePieceMakingRoom(OnePieceInput input)
{
    public static class Text
    {
        /// <summary>{0} is the Character being played.</summary>
        public static string Which = "Your Characters are full: tap the one to trash for {0}";
    }

    sealed record Plan(CardBase Arriving, CardBase Leaving);
    Plan? plan;

    /// <summary>Whether <paramref name="play"/> may go on: there's room, or the player picked who leaves. False when they cancelled.</summary>
    public async Task<bool> Ask(PlayUnitRequest play)
    {
        plan = null;
        var row = input.PlayArea.CharacterArea;
        if(row.Count < input.PlayArea.RoomIn(row)) return true;
        var question = new Choosing<CardBase>(row.Cards.ToList<CardBase>(), Quantity.Exactly(1), string.Format(Text.Which, OnePieceInput.NameOf(play.Card)), play, CanCancel: true);
        var picked = await input.Views.FieldSelect.PickCardsOnField(question);
        if(picked.Count == 0) return false;
        plan = new(play.Card, picked[0]);
        return true;
    }

    /// <summary>The Character picked to leave for <paramref name="question"/>'s arriving card; null when none was (e.g. a skill plays one).</summary>
    public CardBase? PlannedFor(MakeRoomQuestion question) => plan is not null && question.Arriving.ContainsSame(plan.Arriving) ? plan.Leaving : null;
}
