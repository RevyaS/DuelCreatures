using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Hololive;

/// <summary>
/// How many of a player's cheers of each colour both players have seen: those on their members and in their archive.
/// Life and the cheer deck are face down, so they aren't counted.
/// </summary>
public sealed class SeenCheers
{
    /// <summary>The colours a cheer can have.</summary>
    public static readonly IReadOnlyList<HololiveColor> Colors =
        [ HololiveColor.WHITE, HololiveColor.GREEN, HololiveColor.RED, HololiveColor.BLUE, HololiveColor.YELLOW, HololiveColor.PURPLE ];

    readonly ILookup<HololiveColor, CheerCard> seen;

    private SeenCheers(ILookup<HololiveColor, CheerCard> seen) => this.seen = seen;

    public static SeenCheers Of(HololivePlayArea area) => new(
        area.MembersInPlay.SelectMany(member => member.Attached(HololiveAttachments.Cheers).Cards)
            .Concat(area.Archive.Cards.OfType<CheerCard>())
            .ToLookup(cheer => cheer.Type));

    public int Of(HololiveColor color) => seen[color].Count();
}
