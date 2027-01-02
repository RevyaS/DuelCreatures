using System.Threading.Tasks;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

/// <summary>
/// Debug only: starts at once in an attack phase (or your ride phase, to Stride, get an Imaginary Gift or put cards in order, or your main phase, to Legion), with the board <see cref="SetUp"/> puts together, to look at one
/// situation (an attack, the guard screen) without playing up to it. You are player 1, on the real input provider
/// (%InputProviderComponent), against a bot; the game goes on from there. Edit <see cref="SetUp"/> and run it with F6.
/// </summary>
public partial class VanguardDebugBoard : Control
{
    /// <summary>The opponent attacks first (you guard); off, you do.</summary>
    [Export] public bool OpponentAttacks { get; set; } = true;
    /// <summary>Starts at your ride phase instead: Next Phase, then the Stride Step.</summary>
    [Export] public bool StartAtRide { get; set; }
    /// <summary>Starts at your main phase instead: tap your vanguard and activate its Legion.</summary>
    [Export] public bool StartAtLegion { get; set; }
    /// <summary>Starts at your ride phase instead, with a unit of each Imaginary Gift in your hand: ride one.</summary>
    [Export] public bool StartAtGift { get; set; }
    /// <summary>Starts at your ride phase instead, with a vanguard that looks for its next ride: put the rest in order under the deck.</summary>
    [Export] public bool StartAtArrange { get; set; }
    [Export] public BotDifficulty Difficulty { get; set; } = BotDifficulty.MASTER;

    // The cards of the situation, over the hands and decks the game started with; no skill triggers
    private static async Task SetUp(BoardEditor board, VanguardPlayArea you, VanguardPlayArea opponent)
    {
        await board.Put(RoyalPaladin.BlasterBlade, you.Vanguard);
        await board.Put(RoyalPaladin.KnightOfSilenceGallatin, you.FrontLeft);
        await board.Put(RoyalPaladin.KnightOfSilenceGallatin, you.FrontRight);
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

    // To Legion: a vanguard with the skill, its mate and another Seeker in your deck, four cards in your drop zone
    private static async Task SetUpLegion(BoardEditor board, VanguardPlayArea you, VanguardPlayArea opponent)
    {
        await board.Put(RoyalPaladin.SeekerSacredWingal, you.Vanguard);
        await board.Put([ RoyalPaladin.BlasterBladeSeeker, RoyalPaladin.BlasterBladeSeeker ], you.Deck);
        await board.Put([ RoyalPaladin.LittleSageMarron, RoyalPaladin.LittleSageMarron, RoyalPaladin.BlasterBlade, RoyalPaladin.Wingal ], you.DropZone);
        await board.Put(Kagero.DragonicOverlord, opponent.Vanguard);
    }

    // To an Imaginary Gift: a grade 2 vanguard, and in your hand a grade 3 with each gift and rear-guards to call
    private static async Task SetUpGift(BoardEditor board, VanguardPlayArea you, VanguardPlayArea opponent)
    {
        await board.Put(RoyalPaladin.BlasterBlade, you.Vanguard);
        await board.Put(RoyalPaladin.KnightOfSilenceGallatin, you.FrontLeft);
        await board.Put([ Kagero.V_DragonicOverlord, NovaGrappler.V_AsuraKaiser, OracleThinkTank.V_CEOAmaterasu, RoyalPaladin.LittleSageMarron, RoyalPaladin.BlasterBlade ], you.Hand);
        await board.Put(Kagero.DragonicOverlord, opponent.Vanguard);
    }

    // To the card arrange screen: a vanguard whose next ride isn't in the deck, so all five cards seen are put in order
    private static async Task SetUpArrange(BoardEditor board, VanguardPlayArea you, VanguardPlayArea opponent)
    {
        await board.Put(RoyalPaladin.Drangal, you.Vanguard);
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
        var editor = new BoardEditor(board);
        await (StartAtRide ? SetUpStride(editor, board.Player1Area, board.Player2Area)
            : StartAtGift ? SetUpGift(editor, board.Player1Area, board.Player2Area)
            : StartAtArrange ? SetUpArrange(editor, board.Player1Area, board.Player2Area)
            : StartAtLegion ? SetUpLegion(editor, board.Player1Area, board.Player2Area)
            : SetUp(editor, board.Player1Area, board.Player2Area));
        // Past the mulligan and the turns before, without playing them
        var first = OpponentAttacks && !StartAtRide && !StartAtGift && !StartAtArrange && !StartAtLegion ? session.Game.Player2 : session.Game.Player1;
        while(!(StartAtRide || StartAtGift || StartAtArrange ? session.CurrentPhase is RidePhase : StartAtLegion ? session.CurrentPhase is VanguardMainPhase : session.CurrentPhase is VanguardAttackPhase) || !session.IsPlayerTurn(first)) session.NextPhase();

        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());
        await SessionLoop.Run(session, provider.Presenter);
    }
}
