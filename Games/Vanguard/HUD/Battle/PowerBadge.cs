using System.Threading.Tasks;
using Godot;

/// <summary>
/// A unit's power in the battle being fought, in the POW hexagon (%Frame) of its player's colour, with the number (%Value)
/// under the word. It only shows what it's given, on the unit's box (<see cref="PlaceOn"/>): in the middle of its right side,
/// sticking out a little. Its scene has the look.
/// </summary>
[Tool]
public partial class PowerBadge : Control
{
    [Export] public Texture2D? PlayerFrame { get; set { field = value; Render(); } }
    [Export] public Texture2D? OpponentFrame { get; set { field = value; Render(); } }
    [Export] public Color NumberColor { get; set { field = value; Render(); } } = Colors.White;
    /// <summary>The number's colour once the unit is beaten.</summary>
    [Export] public Color BeatenColor { get; set { field = value; Render(); } } = new(1f, 0.15f, 0.12f);

    /// <summary>Its width, as a ratio of the box's; its height follows from the frame.</summary>
    [ExportGroup("Size")]
    [Export(PropertyHint.Range, "0.1,1,0.01")] public float BoxWidth { get; set; } = 0.5f;
    /// <summary>How much of its width sticks out of the box, on the right.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float Overhang { get; set; } = 0.25f;
    /// <summary>The number's font size, as a ratio of the badge's width.</summary>
    [Export(PropertyHint.Range, "0.05,1,0.01")] public float NumberSize { get; set { field = value; Render(); } } = 0.33f;
    /// <summary>The number's outline, as a ratio of its font size.</summary>
    [Export(PropertyHint.Range, "0,0.6,0.01")] public float OutlineSize { get; set { field = value; Render(); } } = 0.27f;

    /// <summary>Seconds it takes to pop in; it starts at <see cref="PopScale"/> of its size.</summary>
    [ExportGroup("Animation")]
    [Export(PropertyHint.Range, "0,1,0.01")] public float PopTime { get; set; } = 0.18f;
    [Export(PropertyHint.Range, "0,3,0.05")] public float PopScale { get; set; } = 1.6f;
    /// <summary>Seconds the 0 of a beaten unit stays before the game goes on.</summary>
    [Export(PropertyHint.Range, "0,2,0.05")] public float BeatenHold { get; set; } = 0.35f;

    /// <summary>The opponent's unit (red), not the player's (blue).</summary>
    [ExportGroup("")]
    [Export] public bool Opponent { get; set { field = value; Render(); } }

    // Looked up when used: in the editor, rebuilding the C# project resets fields while the nodes stay ready
    private TextureRect Frame => GetNode<TextureRect>($"%{nameof(Frame)}");
    private CountingLabel Value => GetNode<CountingLabel>($"%{nameof(Value)}");

    /// <summary>The unit was beaten: it stays at 0, whatever its power does until the battle ends.</summary>
    public bool Beaten { get; private set; }
    public int Power => Value.Value;

    public override void _Ready()
    {
        Resized += Render;
        Render();
    }

    /// <summary>Sizes and places it on <paramref name="box"/>, the unit's box in its parent's coordinates.</summary>
    public void PlaceOn(Rect2 box)
    {
        var frame = Frame.Texture.GetSize();
        var width = box.Size.X * BoxWidth;
        Size = new(width, width * frame.Y / frame.X);
        Position = new(box.End.X - width * (1 - Overhang), box.GetCenter().Y - Size.Y / 2);
    }

    /// <summary>Shows <paramref name="power"/> of a unit entering a battle; when <paramref name="animate"/>, it pops in and counts up from 0.</summary>
    public async Task Enter(int power, bool animate)
    {
        Beaten = false;
        Value.Value = animate ? 0 : power;
        Render();
        Show();
        if(!animate) return;
        Value.CountTo(power);
        PopIn();
        await Seconds(Mathf.Max(PopTime, Value.CountTime));
    }

    private void PopIn()
    {
        if(PopTime <= 0) return;
        PivotOffset = Size / 2;
        Scale = Vector2.One * PopScale;
        Modulate = Modulate with { A = 0 };
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(this, "scale", Vector2.One, PopTime).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "modulate:a", 1f, PopTime);
    }

    /// <summary>Counts to a power that changed during the battle (a guard, a trigger).</summary>
    public void ChangeTo(int power)
    {
        if(!Beaten) Value.CountTo(power);
    }

    /// <summary>The attack hit: the power counts down to 0, in <see cref="BeatenColor"/>.</summary>
    public async Task Beat(bool animate)
    {
        Beaten = true;
        Render();
        if(!animate)
        {
            Value.Value = 0;
            return;
        }
        Value.CountTo(0);
        await Seconds(Value.CountTime + BeatenHold);
    }

    private async Task Seconds(float seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private void Render()
    {
        if(!IsNodeReady()) return;
        Frame.Texture = Opponent ? OpponentFrame : PlayerFrame;
        var fontSize = Mathf.Max(1, Mathf.RoundToInt(NumberSize * Size.X));
        Value.AddThemeFontSizeOverride("font_size", fontSize);
        Value.AddThemeConstantOverride("outline_size", Mathf.RoundToInt(OutlineSize * fontSize));
        Value.AddThemeColorOverride("font_color", Beaten ? BeatenColor : NumberColor);
    }
}
