using System.Collections.Generic;
using ArC.CardGames.Hololive;

/// <summary>What a member card shows of the member on the stage: the cheers attached to it, its HP (with effects) and the damage on it.</summary>
public sealed record MemberState(IReadOnlyList<CheerCard> Cheers, int MaxHp, int Damage);
