using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;

namespace ComponentTests.Hololive;

/// <summary>Members in play for the tests, from games between bots.</summary>
public static class HololiveMembers
{
    /// <summary>A member with a cheer and another card attached, and where it is.</summary>
    // A game may end, or go on, without one: a few are played
    public static async Task<(CardInPlay Member, IFieldSpace Zone)> WithAttachments()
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
