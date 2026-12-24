using System.Threading.Tasks;
using ArC.CardGames.Bots;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

/// <summary>
/// Debug only: starts at once in an attack phase, with the board <see cref="SetUp"/> puts together, to look at one
/// situation (an attack, the guard screen) without playing up to it. You are player 1, on the real input provider
/// (%InputProviderComponent), against a bot; the game goes on from there. Edit <see cref="SetUp"/> and run it with F6.
/// </summary>
public partial class VanguardDebugBoard : Control
{
    /// <summary>The opponent attacks first (you guard); off, you do.</summary>
    [Export] public bool OpponentAttacks { get; set; } = true;
    [Export] public BotDifficulty Difficulty { get; set; } = BotDifficulty.MASTER;

    // The cards of the situation, over the hands and decks the game started with; no skill triggers
    private static async Task SetUp(BoardEditor board, VanguardPlayArea you, VanguardPlayArea opponent)
    {
        await board.Put(RoyalPaladin.BlasterBlade, you.Vanguard);
        await board.Put(RoyalPaladin.KnightOfSilenceGallatin, you.FrontLeft);
        await board.Put(RoyalPaladin.LittleSageMarron, you.BackCenter);
        await board.Put([ RoyalPaladin.YggdrasilMaidenElaine, RoyalPaladin.BringerOfGoodLuckEpona, RoyalPaladin.Wingal ], you.Hand);

        await board.Put(Kagero.DragonicOverlord, opponent.Vanguard);
        await board.Put(Kagero.EmbodimentOfArmorBahr, opponent.BackCenter);
        await board.Put(Kagero.DragonKnightNehalem, opponent.FrontLeft);
        await board.Put(Kagero.EmbodimentOfArmorBahr, opponent.BackLeft);
        await board.Put(Kagero.WyvernStrikeTejas, opponent.FrontRight);
    }

    public override async void _Ready()
    {
        var provider = GetNode<VanguardInputProvider>("%InputProviderComponent");
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), _ => provider)
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, Difficulty))
            .WithLogger(new GodotLogger())
            .Build().Session;
        provider.SetEventBus(session.EventBus);
        await session.StartGame();

        var board = session.Game.Board;
        await SetUp(new BoardEditor(board), board.Player1Area, board.Player2Area);
        // Past the mulligan and the turns before, without playing them
        var attacker = OpponentAttacks ? session.Game.Player2 : session.Game.Player1;
        while(session.CurrentPhase is not VanguardAttackPhase || !session.IsPlayerTurn(attacker)) session.NextPhase();

        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());
        await SessionLoop.Run(session, provider.Presenter);
    }
}
