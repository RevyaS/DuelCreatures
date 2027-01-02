using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Hololive;
using ArC.Common.Attributes;

/// <summary>Hololive's presentation (see GamePresentation): the stats of a member in play; and how a cheer is attached to one (HololiveEffects). Its other moves and its sounds are the shared ones.</summary>
public sealed class HololivePresentation : GamePresentation
{
    const string DamageBadge = "res://Games/Hololive/Cards/DamageBadge.tscn";

    /// <summary>A cheer going to just below the member it's attached to.</summary>
    public Transition CheerToMember { get; init; } = new(0.45f, Easing.EaseOut);
    /// <summary>There, turning sideways like a rested member.</summary>
    public Transition CheerTurn { get; init; } = new(0.2f, Easing.EaseInOut);
    /// <summary>How long it then stays there to be seen, in seconds.</summary>
    public float CheerHold { get; init; } = 0.2f;
    /// <summary>Then sliding in under the member.</summary>
    public Transition CheerInsert { get; init; } = new(0.35f, Easing.EaseIn);
    /// <summary>The space between the member and the cheer waiting below it, as a ratio of the card's height.</summary>
    public float CheerGap { get; init; } = 0.06f;

    public override IReadOnlyList<FieldStat> FieldStats { get; } =
    [
        // One count per colour of cheer attached
        new(card => card.Card is not HololiveMemberCard ? [] : card.Attached(HololiveAttachments.Cheers).Cards
            .GroupBy(cheer => cheer.Type)
            .OrderBy(cheers => cheers.Key)
            .Select(cheers => new StatReading.Count(CheerIcon(cheers.Key), cheers.Count()))),
        // On top of the footer, clear of the cheers in it
        FieldStat.Text(card => (card as HololiveMemberCard)?.Level.GetEnumName()).At(StatPlace.FooterTopLeft, overflow: new Godot.Vector2(0.15f, 1)),
        FieldStat.Of(HololiveStats.Hp).At(StatPlace.TopRight),
        FieldStat.Badge(HololiveStats.Damage, DamageBadge).At(StatPlace.CenterRight),
    ];

    /// <summary>The icon of a colour of cheer (res:// path).</summary>
    public static string CheerIcon(HololiveColor color) => $"res://Assets/Hololive/Cheers/TCG-ColorArtIcon-{color.ToString()[..1].ToUpperInvariant()}{color.ToString()[1..].ToLowerInvariant()}.png";
}
