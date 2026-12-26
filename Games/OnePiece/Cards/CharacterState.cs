using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Stats;

/// <summary>What a Character's card shows of it in play: its power (with effects) beside the printed one, and how many DON!! are given to it.</summary>
public sealed record CharacterState(int Power, int PrintedPower, int Dons)
{
    public static CharacterState Of(CardInPlay character) => new(
        StatService.ValueOf(character, OnePieceStats.Power),
        character.Stats.Printed(OnePieceStats.Power),
        character.Attached(OnePieceAttachments.Dons).Count);
}
