using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using GdUnit4;
using Godot;

/// <summary>A member's details: swiping sideways goes through the cards attached to it.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class HololiveInspectedCardTests : ComponentTestBase
{
    [TestCase(Timeout = 60000)]
    public async Task SwipingShowsTheNextAttachedCard()
    {
        var (member, zone) = await MemberWithAttachments();
        var details = await Put<HololiveCardDetails>("res://Games/Hololive/HUD/CardDetails/HololiveCardInspector.tscn", 0, _ => {});
        details.Show(new CardDetail(member.Card, zone, []));
        await LaidOut();

        var inspected = details.GetNode<HololiveInspectedCard>("%Inspected");
        var count = inspected.GetNode<Label>("%Count");
        var total = count.Text.Split(" / ")[1];
        Same($"1 / {total}", count.Text, "the member first");

        // High on the card, clear of the texts over its lower part
        var at = inspected.GetGlobalRect().Position + inspected.Size * new Vector2(0.5f, 0.25f);
        await Drag(at, at + Vector2.Left * inspected.SwipeDistance * 1.5f);
        Same($"2 / {total}", count.Text, "swiped left");
        await Drag(at, at + Vector2.Left * inspected.SwipeDistance * 0.5f);
        Same($"2 / {total}", count.Text, "moved too little");
        await Drag(at, at + Vector2.Right * inspected.SwipeDistance * 1.5f);
        Same($"1 / {total}", count.Text, "swiped back");
    }

    private static async Task<(CardInPlay Member, IFieldSpace Zone)> MemberWithAttachments()
    {
        var session = new HololiveSessionBuilder()
            .Player1(TokinoSoraDeckBot.Profile(), services => new TokinoSoraDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(AZKiDeckBot.Profile(), services => new AZKiDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();
        for(int phase = 0; phase < 60 && !session.IsGameOver(); phase++)
        {
            await session.ExecutePhase();
            foreach(var zone in session.Game.Board.Player1Area.Zones.OfType<IFieldSpace>())
            {
                var member = zone.CardsInPlay.FirstOrDefault(card => card.Card is HololiveMemberCard && card.Attached(HololiveAttachments.Cheers).Cards.Count > 0);
                if(member is not null) return (member, zone);
            }
        }
        throw new System.InvalidOperationException("No member got a cheer");
    }
}
