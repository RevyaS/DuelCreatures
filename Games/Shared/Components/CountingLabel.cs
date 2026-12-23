using Godot;

/// <summary>A number that counts to its new value (life points, a score). It only shows what it's given.</summary>
[GlobalClass]
[Tool]
public partial class CountingLabel : Label
{
    /// <summary>The number shown; setting it shows it at once.</summary>
    [Export] public int Value
    {
        get;
        set
        {
            counting?.Kill();
            field = value;
            Render(value);
        }
    }
    /// <summary>How the number reads: {0} is the number (e.g. "LP {0}").</summary>
    [Export] public string Format { get; set { field = value; Render(Value); } } = "{0}";
    /// <summary>Seconds it takes to count to a new number; 0 shows it at once.</summary>
    [Export(PropertyHint.Range, "0,3,0.05,or_greater")] public float CountTime { get; set; } = 0.3f;
    [Export] public Tween.TransitionType CountTransition { get; set; } = Tween.TransitionType.Cubic;
    [Export] public Tween.EaseType CountEase { get; set; } = Tween.EaseType.Out;

    Tween? counting;
    // What's on the label now, between two values while counting
    int rendered;

    public override void _Ready() => Render(Value);

    /// <summary>Counts from what it shows now to <paramref name="value"/>.</summary>
    public void CountTo(int value)
    {
        if(value == Value) return;
        var from = rendered;
        Value = value;
        if(CountTime <= 0 || !IsInsideTree()) return;

        Render(from);
        counting = CreateTween();
        counting.TweenMethod(Callable.From<float>(weight => Render(Mathf.RoundToInt(Mathf.Lerp(from, value, weight)))), 0f, 1f, CountTime)
            .SetTrans(CountTransition)
            .SetEase(CountEase);
    }

    private void Render(int number)
    {
        rendered = number;
        Text = string.Format(Format, number);
    }
}
