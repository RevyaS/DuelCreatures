using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
using GdUnit4;
using static ComponentTestBase;

/// <summary>Which animation a move gets.</summary>
[TestSuite]
public sealed class MoveRulesTests
{
    record Reason : IMoveReason;
    record SpecialReason : Reason;

    static readonly CardMove General = new(nameof(General));
    static readonly CardMove Special = new(nameof(Special));

    readonly Hand hand = new(null!);
    readonly Deck deck = new([], null!, null!, null!);
    readonly TestZone zone = new();

    // Deck to hand is a draw, whatever the reason
    [TestCase]
    public void Draws()
    {
        var rules = new MoveRules().Animate<Reason>(General).Animate<Reason, Deck, Hand>(Special);
        Same(CardMoves.DeckToHand, rules.MoveFor(new Reason(), deck, hand), "deck to hand");
        Same(General, rules.MoveFor(new Reason(), zone, hand), "another zone to hand");
    }

    // Without a rule: to the hand, to the deck, or the default
    [TestCase]
    public void Defaults()
    {
        var rules = new MoveRules();
        Same(CardMoves.ToHand, rules.MoveFor(new Reason(), zone, hand), "to the hand");
        Same(CardMoves.ToDeck, rules.MoveFor(new Reason(), hand, deck), "to the deck");
        Same(MoveRules.DefaultMove, rules.MoveFor(new Reason(), hand, zone), "elsewhere");
    }

    // The most specific reason wins, zones before reasons
    [TestCase]
    public void PicksMostSpecific()
    {
        var rules = new MoveRules().Animate<Reason>(General).Animate<SpecialReason>(Special);
        Same(Special, rules.MoveFor(new SpecialReason(), hand, zone), "the derived reason");
        Same(General, rules.MoveFor(new Reason(), hand, zone), "the base reason");
        rules.Animate<Reason, Hand, TestZone>(Special);
        Same(Special, rules.MoveFor(new Reason(), hand, zone), "between its zones");
    }
}
