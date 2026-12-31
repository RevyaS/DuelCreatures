using ArC.CardGames.Hololive;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Vanguard;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.YuGiOh;

/// <summary>The card games this project shows. A new game adds its card type and its style resource here.</summary>
public static class CardGames
{
    public static void RegisterStyles()
    {
        CardStyles.Register<VanguardCard>("res://Games/Vanguard/VanguardStyle.tres", card => new(card.CardNumber, IsNeeded: CardRegistry.Game.IsRemake(card)));
        CardStyles.Register<YuGiOhCard>("res://Games/YuGiOh/YuGiOhStyle.tres");
        CardStyles.Register<HololiveCard>("res://Games/Hololive/HololiveStyle.tres");
        CardStyles.Register<WeissSchwarzCard>("res://Games/WeissSchwarz/WeissSchwarzStyle.tres");
        CardStyles.Register<OnePieceCard>("res://Games/OnePiece/OnePieceStyle.tres");
    }
}
