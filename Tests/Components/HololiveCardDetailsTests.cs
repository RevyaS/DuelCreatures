using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using GdUnit4;
using Godot;

/// <summary>A member's details list what's attached to it, except its cheers, where there's something to list them on.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed partial class HololiveCardDetailsTests : ComponentTestBase
{
    const string Details = "res://Games/Hololive/HUD/CardDetails/HololiveCardDetails.tscn";

    sealed partial class Lister : Control, IProvide<ICardLister>, ICardLister
    {
        public IReadOnlyList<CardBase>? Listed { get; private set; }
        ICardLister IProvide<ICardLister>.Value() => this;
        public void List(string title, IReadOnlyList<CardBase> cards) => Listed = cards;
        public void List(string title, ICardSpace zone) => Listed = ZoneSnapshot.Of(zone).Cards.Select(card => card.Card).ToList();
    }

    [TestCase(Timeout = 60000)]
    public async Task TheButtonListsWhatIsAttached_ButNotTheCheers()
    {
        var (member, zone) = await MemberWithAttachments();
        var lister = new Lister();
        Stage.AddChild(lister);
        var details = GD.Load<PackedScene>(Details).Instantiate<HololiveCardDetails>();
        lister.AddChild(details);
        details.Position = new(40, 40);
        details.Size = new(900, 400);

        details.Show(new CardDetail(member.Card, zone, []));
        await LaidOut();
        var button = details.Descendants<CardAttachmentsPart>().Single();
        Check(button.IsVisibleInTree(), "no button for a member with cards attached");
        Check(button.GlobalPosition.Y >= details.GetGlobalRect().End.Y, $"the button {button.GetGlobalRect()} covers the details {details.GetGlobalRect()}");
        await Tap(button.GetGlobalRect().GetCenter());
        SameCards([ ..member.Attached(HololiveAttachments.Supports).Cards, ..member.Attached(HololiveAttachments.Stack).Cards.Reverse() ],
            lister.Listed ?? [], "the cards listed");

        details.Show(new CardDetail(member.Card));
        Check(!button.Visible, "a button for a card that isn't in play");
    }

    [TestCase(Timeout = 60000)]
    public async Task NoButtonWithNothingToListThemOn()
    {
        var (member, zone) = await MemberWithAttachments();
        var details = await Put<HololiveCardDetails>(Details, 900, _ => {});
        details.Show(new CardDetail(member.Card, zone, []));
        Check(!details.Descendants<CardAttachmentsPart>().Single().Visible, "a button that does nothing");
    }

    // A game may end, or go on, without one: a few are played
    private static async Task<(CardInPlay Member, IFieldSpace Zone)> MemberWithAttachments()
    {
        for(int game = 0; game < 20; game++)
        {
            var session = new HololiveSessionBuilder()
                .Player1(TokinoSoraDeckBot.Profile(), services => new TokinoSoraDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
                .Player2(AZKiDeckBot.Profile(), services => new AZKiDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
                .Build().Session;
            await session.StartGame();
            for(int phase = 0; phase < 100 && !session.IsGameOver(); phase++)
            {
                await session.ExecutePhase();
                foreach(var zone in new[] { session.Game.Board.Player1Area, session.Game.Board.Player2Area }.SelectMany(area => area.Zones).OfType<IFieldSpace>())
                {
                    var member = zone.CardsInPlay.FirstOrDefault(card => card.Card is HololiveMemberCard
                        && card.Attached(HololiveAttachments.Cheers).Count > 0
                        && card.Attached(HololiveAttachments.Supports).Count + card.Attached(HololiveAttachments.Stack).Count > 0);
                    if(member is not null) return (member, zone);
                }
            }
        }
        throw new System.InvalidOperationException("No member got a cheer and another card");
    }
}
