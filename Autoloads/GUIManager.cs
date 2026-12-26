using System;
using ArC.CardGames.Hololive;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Vanguard;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.YuGiOh;
using Godot;

public partial class GUIManager : Node
{
    public static GUIManager Get(Node node) => node.GetTree().Root.GetNode<GUIManager>(nameof(GUIManager));

    public void PlayVanguardGame(VanguardDeckBuilder playerDeck, VanguardOpponentType opponentType)
    {
        ChangeScene<VanguardSession>("res://Games/Vanguard/Board/VanguardSession.tscn", session => session.Initialize(playerDeck, opponentType));
    }

    public void PlayYuGiOhGame(YuGiOhDeckBuilder playerDeck, YuGiOhOpponentType opponent)
    {
        ChangeScene<YuGiOhSession>("res://Games/YuGiOh/YuGiOhSession.tscn", session => session.Initialize(playerDeck, opponent));
    }

    public void PlayHololiveGame(DeckChoice<HololiveDeckBuilder> playerDeck, HololiveOpponentType opponent)
    {
        ChangeScene<HololiveSession>("res://Games/Hololive/Board/HololiveSession.tscn", session => session.Initialize(playerDeck, opponent));
    }

    public void PlayWeissSchwarzGame(DeckChoice<WeissSchwarzDeckBuilder> playerDeck, WeissSchwarzOpponentType opponent)
    {
        ChangeScene<WeissSchwarzSession>("res://Games/WeissSchwarz/Board/WeissSchwarzSession.tscn", session => session.Initialize(playerDeck, opponent));
    }

    public void PlayOnePieceGame(DeckChoice<OnePieceDeckBuilder> playerDeck, OnePieceOpponentType opponent)
    {
        ChangeScene<OnePieceSession>("res://Games/OnePiece/Board/OnePieceSession.tscn", session => session.Initialize(playerDeck, opponent));
    }

    public void OpenMainScreen()
    {
        ChangeScene<MainScreen>("res://Screens/MainScreen.tscn");
    }

    /// <summary>The main screen on the tab of <paramref name="game"/>.</summary>
    public void OpenMainScreen(DeckGame game)
    {
        ChangeScene<MainScreen>("res://Screens/MainScreen.tscn", screen => screen.Initialize(game));
    }

    /// <summary>A null index makes the deck a new one in the profile when saved.</summary>
    public void OpenDeckBuilder(DeckGame game, DeckInfo deck, int? deckIndex)
    {
        ChangeScene<DeckBuilderScreen>("res://Screens/DeckBuilder/DeckBuilderScreen.tscn", screen => screen.Initialize(game, deck, deckIndex));
    }

    public void OpenGacha(GachaGame game)
    {
        ChangeScene<GachaScreen>("res://Screens/Gacha/Gacha.tscn", screen => screen.Initialize(game));
    }

    private void ChangeScene<T>(string path, Action<T>? initialize = null) where T : Node
    {
        T newScene = GD.Load<PackedScene>(path).Instantiate<T>();
        initialize?.Invoke(newScene);

        Node currentScene = GetTree().CurrentScene;
        GetTree().Root.AddChild(newScene);
        GetTree().CurrentScene = newScene;
        currentScene.QueueFree();
    }
}
