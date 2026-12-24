using System.Threading.Tasks;
using Godot;

/// <summary>
/// A coin tossed up, landing on the side it's told (<see cref="Flip"/>): the result comes from ArC. %Coin spins and flies;
/// %Heads and %Tails are its faces. It doesn't know what the flip decides, so any coin flip can use it.
/// </summary>
[Tool]
public partial class CoinFlip : Control
{
    /// <summary>Seconds from the toss to the landing.</summary>
    [Export] public float FlipTime { get; set; } = 1.6f;
    /// <summary>Whole turns the coin makes in the air.</summary>
    [Export] public int Turns { get; set; } = 6;
    /// <summary>How high the coin flies, in pixels.</summary>
    [Export] public float TossHeight { get; set; } = 220f;
    /// <summary>How big the coin grows at the top of the toss.</summary>
    [Export] public float TossScale { get; set; } = 1.3f;
    /// <summary>How big the coin grows as it lands, before settling back.</summary>
    [Export] public float LandScale { get; set; } = 1.2f;
    /// <summary>Seconds of the landing bounce.</summary>
    [Export] public float LandTime { get; set; } = 0.25f;

    /// <summary>Editor only: the side showing there, and the one "Flip" lands on.</summary>
    [ExportGroup("Editor preview")]
    [Export] public CoinSide SampleSide { get; set { field = value; if(EditorSample.Shows(this)) ShowSide(value); } } = CoinSide.Heads;
    [ExportToolButton("Flip")] private Callable FlipSample => Callable.From(async () => await Flip(SampleSide));

    Control? coinNode, headsNode, tailsNode;
    Control coin => coinNode ??= GetNode<Control>("%Coin");
    Control heads => headsNode ??= GetNode<Control>("%Heads");
    Control tails => tailsNode ??= GetNode<Control>("%Tails");
    Vector2 restPosition;

    public override void _Ready()
    {
        if(EditorSample.Shows(this)) ShowSide(SampleSide);
    }

    /// <summary>The coin lying still on <paramref name="side"/>.</summary>
    public void ShowSide(CoinSide side)
    {
        heads.Visible = side == CoinSide.Heads;
        tails.Visible = side == CoinSide.Tails;
        coin.Scale = Vector2.One;
    }

    /// <summary>Tosses the coin; done once it has landed on <paramref name="side"/>.</summary>
    public async Task Flip(CoinSide side)
    {
        coin.PivotOffset = coin.Size / 2;
        restPosition = coin.Position;
        // An even number of half turns: it lands on the side it was tossed from
        var halfTurns = Mathf.Max(1, Turns) * 2;
        var toss = CreateTween();
        toss.TweenMethod(Callable.From<float>(t => Spin(t, side, halfTurns)), 0f, 1f, FlipTime);
        await ToSignal(toss, Tween.SignalName.Finished);

        coin.Position = restPosition;
        ShowSide(side);
        var land = CreateTween();
        land.TweenProperty(coin, "scale", Vector2.One * LandScale, LandTime / 2).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        land.TweenProperty(coin, "scale", Vector2.One, LandTime / 2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        await ToSignal(land, Tween.SignalName.Finished);
    }

    // t from 0 to 1: up and down along an arc, turning fast at first and slowing down as it falls
    private void Spin(float t, CoinSide side, int halfTurns)
    {
        var arc = 4 * t * (1 - t);
        coin.Position = restPosition + Vector2.Up * TossHeight * arc;
        var turn = Mathf.Cos(Mathf.Pi * halfTurns * (1 - (1 - t) * (1 - t)));
        var size = Mathf.Lerp(1f, TossScale, arc);
        coin.Scale = new Vector2(Mathf.Max(Mathf.Abs(turn), 0.05f) * size, size);
        var landingSide = turn >= 0;
        heads.Visible = landingSide == (side == CoinSide.Heads);
        tails.Visible = !heads.Visible;
    }
}
