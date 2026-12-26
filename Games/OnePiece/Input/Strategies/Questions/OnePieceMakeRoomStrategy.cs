using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>Who makes room for a Character on a full row, when the player already picked it as they played that Character (OnePieceMakingRoom).</summary>
public sealed class OnePieceMakeRoomStrategy(OnePieceMakingRoom makingRoom) : QuestionStrategy<CardBase>
{
    public override bool Handles(Choosing<CardBase> question) => Planned(question) is not null;
    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question) => Task.FromResult<IReadOnlyList<CardBase>>([ Planned(question)! ]);

    private CardBase? Planned(Choosing<CardBase> question)
        => question.Purpose is MakeRoomQuestion room && makingRoom.PlannedFor(room) is { } planned && question.CanAnswer([ planned ]) ? planned : null;
}
