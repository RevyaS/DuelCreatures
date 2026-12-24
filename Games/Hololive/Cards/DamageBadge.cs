using Godot;

/// <summary>
/// The damage on a member, as a badge on its card, hidden at none. When it goes up, a counter with the added damage (%Drop)
/// falls onto the badge, which pops and counts up. Going down, or a first showing, just sets it.
/// </summary>
[GlobalClass]
[Tool]
public partial class DamageBadge : Control, ICardFacePart, IStatBadge
{
    /// <summary>How far above the badge the counter starts falling, in the card's pixels.</summary>
    [Export] public float DropHeight { get; set; } = 440;
    /// <summary>Seconds the counter takes to fall onto the badge.</summary>
    [Export] public float DropTime { get; set; } = 0.35f;
    /// <summary>Seconds the badge takes to count up to the new damage, once the counter lands.</summary>
    [Export] public float CountTime { get; set; } = 0.4f;
    /// <summary>The badge's scale as the counter lands, settling back to 1.</summary>
    [Export] public float PopScale { get; set; } = 1.35f;
    /// <summary>Seconds the pop takes to settle.</summary>
    [Export] public float PopTime { get; set; } = 0.25f;
    /// <summary>The badge's text: {0} is the damage.</summary>
    [Export] public string ValueFormat { get; set { field = value; RenderSample(); } } = "{0}";
    /// <summary>The falling counter's text: {0} is the damage added.</summary>
    [Export] public string DropFormat { get; set; } = "+{0}";

    /// <summary>Editor only: the damage shown there, and added again by "Drop damage".</summary>
    [ExportGroup("Editor preview")]
    [Export] public int SampleDamage { get; set { field = value; RenderSample(); } } = 50;
    [ExportToolButton("Drop damage")] private Callable DropSample => Callable.From(() => Play(SampleDamage, SampleDamage * 2));

    Control? badge, drop;
    Label? value, dropValue;
    // Looked up when used: in the editor, rebuilding the C# project resets these fields while the node stays ready
    Control Badge => badge ??= GetNode<Control>("%Badge");
    Control Drop => drop ??= GetNode<Control>("%Drop");
    Label Value => value ??= GetNode<Label>("%Value");
    Label DropValue => dropValue ??= GetNode<Label>("%DropValue");

    int damage;
    bool faceUp = true;
    Tween? playing;

    public override void _Ready()
    {
        RenderSample();
        if(Engine.IsEditorHint()) return;
        Drop.Hide();
        Refresh();
    }

    /// <summary>Shows <paramref name="newDamage"/>; with <paramref name="animate"/>, a rise drops a counter and counts up.</summary>
    public void Show(int newDamage, bool animate)
    {
        var old = damage;
        damage = newDamage;
        if(Engine.IsEditorHint() || !IsNodeReady()) return;
        playing?.Kill();
        Drop.Hide();
        Badge.Scale = Vector2.One;
        if(!animate || !faceUp || newDamage <= old)
        {
            Value.Text = string.Format(ValueFormat, newDamage);
            Refresh();
            return;
        }
        Play(old, newDamage);
    }

    private void RenderSample()
    {
        if(EditorSample.Shows(this)) Value.Text = string.Format(ValueFormat, SampleDamage);
    }

    private void Play(int from, int to)
    {
        playing?.Kill();
        Show();
        // The badge keeps the old damage (or isn't there yet) until the counter lands
        Badge.Visible = from > 0;
        Value.Text = string.Format(ValueFormat, from);
        Badge.PivotOffset = Badge.Size / 2;

        DropValue.Text = string.Format(DropFormat, to - from);
        Drop.Position = Badge.Position - new Vector2(0, DropHeight);
        Drop.Modulate = Colors.Transparent;
        Drop.Show();

        playing = CreateTween();
        playing.TweenProperty(Drop, "position", Badge.Position, DropTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        playing.Parallel().TweenProperty(Drop, "modulate", Colors.White, DropTime * 0.5f);
        playing.TweenCallback(Callable.From(() =>
        {
            Drop.Hide();
            Badge.Show();
            Badge.Scale = Vector2.One * PopScale;
        }));
        playing.TweenProperty(Badge, "scale", Vector2.One, PopTime).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        playing.Parallel().TweenMethod(Callable.From<int>(shown => Value.Text = string.Format(ValueFormat, shown)), from, to, CountTime);
        playing.TweenCallback(Callable.From(() =>
        {
            Refresh();
            RenderSample();
        }));
    }

    public void FaceUp(bool faceUp)
    {
        this.faceUp = faceUp;
        Refresh();
    }

    // In the editor the card scene keeps the badge showing, to place and style it
    private void Refresh()
    {
        if(Engine.IsEditorHint() || !IsNodeReady()) return;
        Visible = faceUp && damage > 0;
        Badge.Visible = true;
    }
}
