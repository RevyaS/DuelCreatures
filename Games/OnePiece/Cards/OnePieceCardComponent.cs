using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using Godot;

/// <summary>
/// A One Piece card: its cost, power and counter in the scene's face texts (%Cost, %Power, %Counter), each hidden on cards
/// without it. A Character in play shows its state there (<see cref="ShowInPlay"/>: its power with effects, coloured when it
/// isn't the printed one, and the DON!! given to it on %Dons). A DON!! card without art says so (%Don).
/// </summary>
[Tool]
public partial class OnePieceCardComponent : Card
{
    [Export] public Color PowerColor { get; set { field = value; Render(); } } = Colors.White;
    /// <summary>The power above the printed one.</summary>
    [Export] public Color RaisedColor { get; set { field = value; Render(); } } = new(0.35f, 0.7f, 1f);
    /// <summary>The power below the printed one.</summary>
    [Export] public Color LoweredColor { get; set { field = value; Render(); } } = new(1f, 0.6f, 0.15f);

    CardFaceText Cost = null!, Power = null!, Counter = null!, Don = null!;
    StatNumberBadge Dons = null!;
    CharacterState? inPlay;

    protected override void FindNodes()
    {
        base.FindNodes();
        Cost = GetNode<CardFaceText>($"%{nameof(Cost)}");
        Power = GetNode<CardFaceText>($"%{nameof(Power)}");
        Counter = GetNode<CardFaceText>($"%{nameof(Counter)}");
        Don = GetNode<CardFaceText>($"%{nameof(Don)}");
        Dons = GetNode<StatNumberBadge>($"%{nameof(Dons)}");
    }

    public void ShowInPlay(CharacterState state)
    {
        inPlay = state;
        Render();
    }

    protected override void ShowFace(CardBase card)
    {
        Cost.Show((card as IHasCost)?.Cost);
        Power.Show(inPlay?.Power ?? (card as OnePieceUnitCard)?.Power);
        Power.AddThemeColorOverride("font_color", inPlay is null || inPlay.Power == inPlay.PrintedPower ? PowerColor
            : inPlay.Power > inPlay.PrintedPower ? RaisedColor : LoweredColor);
        // Only useful from the hand
        Counter.Show(inPlay is null && card is OnePieceCharacterCard { Counter: > 0 and var counter } ? counter : null);
        Don.Show(card is OnePieceDonCard && Texture is null ? "" : null);
        Dons.Visible = inPlay is { Dons: > 0 };
        if(inPlay is not null) Dons.Show(inPlay.Dons);
    }
}
