using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Hololive;
using ArC.Common.Attributes;

/// <summary>Hololive's presentation (see GamePresentation): the stats of a member in play; its moves and sounds are the shared ones.</summary>
public sealed class HololivePresentation : GamePresentation
{
    const string DamageBadge = "res://Games/Hololive/Cards/DamageBadge.tscn";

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
