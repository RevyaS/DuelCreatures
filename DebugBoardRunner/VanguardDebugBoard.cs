using System.Threading.Tasks;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

/// <summary>
/// Debug only: starts at once in an attack phase (or your ride phase, to Stride), with the board <see cref="SetUp"/> puts together, to look at one
/// situation (an attack, the guard screen) without playing up to it. You are player 1, on the real input provider
/// (%InputProviderComponent), against a bot; the game goes on from there. Edit <see cref="SetUp"/> and run it with F6.
/// </summary>
public partial class VanguardDebugBoard : Control
{
    /// <summary>The opponent attacks first (you guard); off, you do.</summary>
    [Export] public bool OpponentAttacks { get; set; } = true;
    /// <summary>Starts at your ride phase instead: Next Phase, then the Stride Step.</summary>
    [Export] public bool StartAtRide { get; set; }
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

    // To Stride: both vanguards grade 3, grades to discard in your hand, a G unit in your G zone, and a G guardian with a heal for the bot's turn
    private static async Task SetUpStride(BoardEditor board, VanguardPlayArea you, VanguardPlayArea opponent)
    {
        await board.Put(RoyalPaladin.BlueSkyKnightAltmile, you.Vanguard);
        await board.Put([ RoyalPaladin.LittleSageMarron, RoyalPaladin.BlasterBlade, RoyalPaladin.YggdrasilMaidenElaine ], you.Hand);
        await board.Put<VanguardGZoneCard>([ RoyalPaladin.ShroudedDivineKnightGablade, RoyalPaladin.ShroudedDivineKnightGablade, Kagero.SupremeHeavenlyEmperorDragonAdvanceGuardDragon ], you.GZone);
        await board.Put([ RoyalPaladin.BlasterBlade, RoyalPaladin.Wingal ], you.DamageZone);
        await board.Put(Kagero.DragonicOverlord, opponent.Vanguard);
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
        await (StartAtRide ? SetUpStride(new(board), board.Player1Area, board.Player2Area) : SetUp(new(board), board.Player1Area, board.Player2Area));
        // Past the mulligan and the turns before, without playing them
        var first = OpponentAttacks && !StartAtRide ? session.Game.Player2 : session.Game.Player1;
        while(!(StartAtRide ? session.CurrentPhase is RidePhase : session.CurrentPhase is VanguardAttackPhase) || !session.IsPlayerTurn(first)) session.NextPhase();

        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());
        await SessionLoop.Run(session, provider.Presenter);
    }
}
