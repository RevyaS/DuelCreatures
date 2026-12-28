using System;
using ArC.CardGames.Vanguard;

/// <summary>Which Imaginary Gift: its type and number.</summary>
public enum GiftKind { ForceI, ForceII, AccelI, AccelII, ProtectI, ProtectII }

public static class GiftKinds
{
    public static GiftKind KindOf(VanguardGift gift) => gift switch
    {
        ForceI => GiftKind.ForceI,
        ForceII => GiftKind.ForceII,
        AccelI => GiftKind.AccelI,
        AccelII => GiftKind.AccelII,
        ProtectI => GiftKind.ProtectI,
        ProtectII => GiftKind.ProtectII,
        _ => throw new NotSupportedException($"{gift} is no Imaginary Gift the board knows"),
    };

    /// <summary>The circle <paramref name="gift"/> would mark; null for one that marks none.</summary>
    public static UnitCircle? CircleOf(VanguardGift gift) => gift switch
    {
        ForceI force => force.Circle,
        ForceII force => force.Circle,
        ProtectII protect => protect.Circle,
        _ => null,
    };
}
