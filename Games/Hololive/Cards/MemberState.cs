using System.Collections.Generic;
using ArC.CardGames.Hololive;

/// <summary>What a member card shows of the member on the stage: the cheers attached to it and the HP it has left (its HP, with effects, less its damage).</summary>
public sealed record MemberState(IReadOnlyList<CheerCard> Cheers, int HpLeft, int MaxHp);
