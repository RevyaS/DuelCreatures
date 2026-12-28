using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using Origin = ArC.CardGames.Actions.Origin;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

/// <summary>Imaginary Gifts on the board: picking one, its circle, the badges and circles that show it, and the hand that folds away.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardGiftTests : VanguardBoardTestBase
{
    private static VanguardGift ForceIOn(UnitCircle circle) => new ForceI(circle);

    private static Task Gain(Game game, VanguardGift gift, bool opponent = false)
        => game.Session.Actions.Do(new GainGiftRequest(opponent ? game.Session.Game.Player2 : game.Session.Game.Player1, gift) { By = Origin.Game });

    private static VanguardPlayAreaView AreaOf(Game game, bool opponent = false) => game.Provider.Board.GetNode<VanguardPlayAreaView>(opponent ? "%Player2Area" : "%Player1Area");
    private static CardSlot SlotOf(Game game, UnitCircle circle) => game.Provider.Board.Descendants<CardSlot>().Single(slot => ReferenceEquals(slot.Space, circle));
    private static GiftBadge[] BadgesOn(Game game, UnitCircle circle) => SlotOf(game, circle).GetNode("%Gifts").Descendants<GiftBadge>().Where(badge => !badge.IsQueuedForDeletion()).ToArray();
    private static FoldingHand Hand(Game game, bool opponent = false) => (FoldingHand)game.Provider.Board.GetNode(opponent ? "%OppHand" : "%PlayerHand").GetParent();

    // Your own ask: which gift, by its picture, then the circle
    [TestCase]
    public async Task PicksTheKindThenTheCircle() => await Fast(async () =>
    {
        var game = await Start<VanguardMainPhase>(yourTurn: true, []);
        var offered = new[] { (UnitCircle)game.You.Vanguard, game.You.FrontLeft }.SelectMany(circle => new VanguardGift[] { new ForceI(circle), new ForceII(circle) }).ToList();
        var kinds = game.Provider.GetNode<GiftSelectView>("%GiftSelect");
        var circles = game.Provider.GetNode<FieldSelectView>("%FieldSelect");
        var asked = new GiftStrategy(kinds, circles).Answer(new(offered, Quantity.Exactly(1), "Choose your Imaginary Gift", new GiftQuestion(ImaginaryGift.FORCE)));
        await LaidOut();

        Check(kinds.IsShowing, "the gifts are asked first");
        var options = kinds.Descendants<GiftOption>().ToList();
        Same(2, options.Count, "gifts to pick");
        Check(Ok(kinds).Disabled, "nothing is picked yet");
        Check(!kinds.GetNode<PromptButtons>("%Buttons").CanCancel, "a gift can't be declined");
        await Tap(options[0].GetGlobalRect().GetCenter());
        await Tap(options[1].GetGlobalRect().GetCenter());
        Check(!options[0].Picked && options[1].Picked, "a tap moves the pick");
        await Tap(Ok(kinds).GetGlobalRect().GetCenter());

        await Until(() => circles.IsShowing, "the circle is asked");
        Check(!asked.IsCompleted, "the circle is still to be picked");
        await Until(() => circles.IsVisibleInTree() && SlotOf(game, game.You.FrontLeft).IsVisibleInTree(), "the field shows");
        await Seconds(0.5f);
        await Tap(SlotOf(game, game.You.FrontLeft).GetGlobalRect().GetCenter());
        await Until(() => asked.IsCompleted, "the gift is answered");
        Check((await asked).Single() is ForceII force && ReferenceEquals(force.Circle, game.You.FrontLeft), "Force II on the front left circle");
    });

    // Later gifts are the same as the first
    [TestCase]
    public async Task AsksNothingWithOneGiftLeft() => await Fast(async () =>
    {
        var game = await Start<VanguardMainPhase>(yourTurn: true, []);
        var asked = new GiftStrategy(game.Provider.GetNode<GiftSelectView>("%GiftSelect"), game.Provider.GetNode<FieldSelectView>("%FieldSelect"))
            .Answer(new([ new AccelI() ], Quantity.Exactly(1), "Choose your Imaginary Gift", new GiftQuestion(ImaginaryGift.ACCEL)));
        Check(asked.IsCompleted && (await asked).Single() is AccelI, "the only gift left is taken without asking");
    });

    [TestCase]
    public async Task MarksStackOnTheirCircle() => await Fast(async () =>
    {
        var game = await Start<VanguardMainPhase>(yourTurn: true, []);
        await Gain(game, ForceIOn(game.You.Vanguard));
        await Gain(game, ForceIOn(game.You.Vanguard));
        await Gain(game, ForceIOn(game.You.BackCenter));
        await Until(() => BadgesOn(game, game.You.BackCenter).Length == 1, "the marks show");
        Same(2, BadgesOn(game, game.You.Vanguard).Single().Count, "Force I on the vanguard circle");
        Same(1, BadgesOn(game, game.You.BackCenter).Single().Count, "Force I on the back circle");
        Same(0, BadgesOn(game, game.You.FrontLeft).Length, "marks on another circle");
    });

    // Three on each side, all within the screen, on both sides of the board; a seventh is an error
    [TestCase]
    public async Task AccelAddsSixCircles() => await Fast(async () =>
    {
        var game = await Start<VanguardMainPhase>(yourTurn: true, []);
        foreach(var opponent in new[] { false, true })
        {
            for(int i = 0; i < 6; i++) await Gain(game, new AccelI(), opponent);
            var area = opponent ? game.Session.Game.Board.Player2Area : game.You;
            await Until(() => area.AccelCircles.All(circle => SlotOf(game, circle).IsVisibleInTree()), "the circles show");
            await Seconds(1);
            var places = area.AccelCircles.Select(circle => new Rect2(Outline(SlotOf(game, circle)).Aggregate((a, b) => a.Min(b)), Outline(SlotOf(game, circle)).Aggregate((a, b) => a.Max(b)) - Outline(SlotOf(game, circle)).Aggregate((a, b) => a.Min(b)))).ToList();
            var screen = Stage.GetViewportRect();
            foreach(var place in places) Check(screen.Encloses(place), $"{place} is on the screen");
            var all = AreaOf(game, opponent).Descendants<CardSlot>().Where(slot => slot.IsVisibleInTree() && slot.Space is UnitCircle).ToList();
            Same(12, all.Count, "circles");
            foreach(var one in all) foreach(var other in all.Where(other => other != one)) Apart(one, other, 0);
            // The first on their left, the second on their right
            var left = places[0].GetCenter().X < places[1].GetCenter().X;
            Same(!opponent, left, "the first circle is on the player's left");
        }
        AccelCircles row = AreaOf(game).GetNode<AccelCircles>("%AccelCircles");
        Fails<InvalidOperationException>(() => row.Next(), "a seventh circle");
    });

    // Called to like any other rear-guard circle
    [TestCase]
    public async Task CallsToAnAccelCircle() => await Fast(async () =>
    {
        var unit = RoyalPaladin.LittleSageMarron;
        var game = await Start<VanguardMainPhase>(yourTurn: true, [], unit);
        await Gain(game, new AccelI());
        var circle = game.You.AccelCircles.Single();
        await Until(() => SlotOf(game, circle).IsVisibleInTree(), "the circle shows");
        await Seconds(1);
        var playing = SessionLoop.Run(game.Session, game.Provider.Presenter);
        await Seconds(1);
        var hand = game.Provider.Board.GetNode<ZoneView>("%PlayerHand");
        await Drag(hand.FindCardNode(unit)!.GetGlobalRect().GetCenter(), SlotOf(game, circle).GetGlobalRect().GetCenter());
        await Until(() => circle.InPlay is not null, "the unit is called there");
        await Until(() => SlotOf(game, circle).FindCardNode(unit) is not null, "the unit shows there");
    });

    [TestCase]
    public async Task ProtectIGoesToTheHand() => await Fast(async () =>
    {
        var game = await Start<VanguardMainPhase>(yourTurn: true, []);
        await Gain(game, new ProtectI());
        var hand = game.Provider.Board.GetNode<ZoneView>("%PlayerHand");
        var protect = game.You.Hand.Cards.Single();
        await Until(() => hand.FindCardNode(protect) is not null, "the Protect I is in the hand");
        await Seconds(1);
        Check(hand.FindCardNode(protect)!.GetNode<Control>("%GiftFace").Visible, "it shows the gift's picture");
    });

    // A press on the board folds your hand, one on the fan opens it; the opponent's stays folded
    [TestCase]
    public async Task HandFoldsAndOpens() => await Fast(async () =>
    {
        var cards = new VanguardCard[] { RoyalPaladin.LittleSageMarron, RoyalPaladin.BlasterBlade, RoyalPaladin.Wingal };
        var game = await Start<VanguardMainPhase>(yourTurn: true, [], cards);
        var (hand, view) = (Hand(game), game.Provider.Board.GetNode<ZoneView>("%PlayerHand"));
        Check(!hand.Folded, "the hand starts open");
        await Tap(view.FindCardNode(cards[1])!.GetGlobalRect().GetCenter());
        Check(!hand.Folded, "a press on a card keeps it open");
        // The tap showed its details, and the first press beside them only closes them (they may still be sliding in)
        var details = game.Provider.GetNode<Control>("%CardDetails");
        Check(details.IsVisibleInTree(), "the card's details show");
        await Tap(new(5, 5));
        await Until(() => !details.IsVisibleInTree(), "the details close");
        Check(!hand.Folded, "closing the details keeps the hand open");
        await Tap(SlotOf(game, game.You.FrontRight).GetGlobalRect().GetCenter());
        await Until(() => hand.Folded, "a press on the board folds it");
        await Seconds(1);
        var middle = Stage.GetViewportRect().Size.X / 2;
        foreach(var card in cards) Check(view.FindCardNode(card)!.GetGlobalTransform() * (SizeConstants.CardDefaultSize / 2) is var at && at.X < middle, "the folded hand is on the left");
        await Tap(view.FindCardNode(cards[1])!.GetGlobalTransform() * (SizeConstants.CardDefaultSize / 2));
        await Until(() => !hand.Folded, "a press on the fan opens it");
        Check(Hand(game, opponent: true).Folded, "the opponent's hand is folded");
        Hand(game, opponent: true).Open();
        Check(Hand(game, opponent: true).Folded, "the opponent's hand stays folded");
    });
}
