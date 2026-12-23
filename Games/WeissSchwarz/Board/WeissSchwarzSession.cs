using System;
using System.Collections.Generic;
using ArC.CardGames.Bots;
using ArC.CardGames.Setup;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;

/// <summary>A Weiss Schwarz game: the NIKKE trial deck against the NIKKE trial deck bot (see GameSessionScreen).</summary>
public partial class WeissSchwarzSession : GameSessionScreen<WeissSchwarzGameSession, WeissSchwarzServices, WeissSchwarzPlayArea, WeissSchwarzBoardView, WeissSchwarzInputProvider, WeissSchwarzCard>
{
    protected override SessionSetup<WeissSchwarzGameSession, WeissSchwarzServices> Build(Func<WeissSchwarzServices, IPlayerInput> player)
        => new WeissSchwarzSessionBuilder()
            .Player1(new(WeissSchwarzDeckFactory.NIKKETrialDeck), player)
            .Player2(new(NikkeTrialDeckBot.NikkeTrialDeck), services => new NikkeTrialDeckBot(services.Game.Player2, services.DataQuery, Difficulty))
            .WithLogger(new GodotLogger())
            .Build();

    protected override void PlayNextGame() => GetTree().ReloadCurrentScene();

    protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => [];
}
