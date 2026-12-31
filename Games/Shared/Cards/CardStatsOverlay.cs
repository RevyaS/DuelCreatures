using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// A card's stats on the slot it lies in, instead of on the card: the ones that keep changing in a footer, others at the
/// corners, where they may stick out of the slot. They read upright on the screen however the card, or the whole play area, is
/// turned. Put it over the slot, as big as it (CardBox.tscn has one, %Stats); the slot shows and clears it. Which stat goes
/// where is the game's (GamePresentation.FieldStats); the look is edited here. In its scene, %Turned is what turns, and each
/// <see cref="StatPlace"/> has a panel of its name with a box in it; the panels' backgrounds are the scene's, drawn behind
/// texts only. The footer is in an area that cuts it off at the slot's edges, also while it pulses; a scene may turn that off.
/// </summary>
[Tool]
public partial class CardStatsOverlay : Control
{
    /// <summary>The footer's text height, as a ratio of the slot's height.</summary>
    [Export(PropertyHint.Range, "0.02, 0.5, 0.005")] public float FontSize { get; set { field = value; Render(); } } = 0.13f;
    /// <summary>The footer's icons, as a ratio of the slot's height.</summary>
    [Export(PropertyHint.Range, "0.02, 0.5, 0.005")] public float IconSize { get; set { field = value; Render(); } } = 0.15f;
    /// <summary>The corners' text height, as a ratio of the slot's height.</summary>
    [Export(PropertyHint.Range, "0.02, 0.5, 0.005")] public float CornerFontSize { get; set { field = value; Render(); } } = 0.13f;
    /// <summary>The corners' icons, as a ratio of the slot's height.</summary>
    [Export(PropertyHint.Range, "0.02, 0.5, 0.005")] public float CornerIconSize { get; set { field = value; Render(); } } = 0.25f;
    /// <summary>A badge scene's size, as a ratio of its size on a card.</summary>
    [Export(PropertyHint.Range, "0.1, 3, 0.05")] public float BadgeScale { get; set { field = value; Render(); } } = 1;
    /// <summary>The room between stats, as a ratio of the slot's height.</summary>
    [Export(PropertyHint.Range, "0, 0.2, 0.005")] public float Spacing { get; set { field = value; Render(); } } = 0.02f;
    [Export] public Color TextColor { get; set { field = value; Render(); } } = Colors.White;
    /// <summary>A stat above the printed one.</summary>
    [Export] public Color RaisedColor { get; set { field = value; Render(); } } = new(0.35f, 0.7f, 1f);
    /// <summary>A stat below the printed one.</summary>
    [Export] public Color LoweredColor { get; set { field = value; Render(); } } = new(1f, 0.6f, 0.15f);
    [Export] public Color OutlineColor { get; set { field = value; Render(); } } = Colors.Black;
    /// <summary>The outline around the text, as a ratio of its height.</summary>
    [Export(PropertyHint.Range, "0, 0.6, 0.01")] public float OutlineSize { get; set { field = value; Render(); } } = 0.25f;

    [ExportGroup("Editor preview")]
    /// <summary>Editor only: a raised and a lowered stat in the footer, and one at each corner.</summary>
    [Export] public bool ShowSample { get; set { field = value; Render(); } } = true;
    /// <summary>Editor only: how much the corners' samples stick out (each game says its own).</summary>
    [Export(PropertyHint.Range, "0, 1, 0.05")] public float SampleOverflow { get; set { field = value; Render(); } }

    static readonly StatPlace[] places = Enum.GetValues<StatPlace>();

    IReadOnlyList<StatReading> stats = [];
    // What the nodes of each place were made for, and what each badge shows, so they're kept (and animate) while that stays
    readonly Dictionary<StatPlace, List<string>> kinds = [];
    readonly Dictionary<Node, int> badges = [];

    /// <summary>What it shows now; none once cleared.</summary>
    public IReadOnlyList<StatReading> Shown => stats;

    // Looked up when used: in the editor, rebuilding the C# project resets fields while the nodes stay ready
    private Control Turned => GetNode<Control>($"%{nameof(Turned)}");
    private Control PanelOf(StatPlace place) => GetNode<Control>($"%{place}");
    private BoxContainer BoxOf(StatPlace place) => PanelOf(place).GetChild<BoxContainer>(0);

    public override void _Ready()
    {
        // The board may turn it (the far side), also later (an input view facing the viewer)
        SetNotifyTransform(true);
        Resized += Render;
        foreach(var place in places) PanelOf(place).MinimumSizeChanged += () => Put(place);
        Render();
    }

    public override void _Notification(int what)
    {
        if(what == NotificationTransformChanged && IsNodeReady()) Turn();
    }

    /// <summary>
    /// Shows <paramref name="stats"/>; with a <paramref name="presentation"/> that animates, numbers that changed count there
    /// while their panel pulses, and badges play their own change.
    /// </summary>
    public async Task Show(IReadOnlyList<StatReading> stats, PresentationContext? presentation)
    {
        var before = this.stats;
        if(before.SequenceEqual(stats)) return;

        var animate = before.Count > 0 && presentation is not null && Presenter.Animates(presentation.Side);
        // Each number with what it was, found by its order among the numbers: other stats (cheers) may come and go
        var old = before.OfType<StatReading.Number>().ToList();
        var changed = stats.OfType<StatReading.Number>().Zip(old).Where(pair => pair.First.Value != pair.Second.Value).ToList();
        if(animate && old.Count == stats.OfType<StatReading.Number>().Count() && changed.Count > 0 && presentation!.Presenter.Flights is { } flights)
        {
            await Task.WhenAll(changed.Select(pair => pair.First.Place).Distinct().Select(place => Pulse(place, flights)).Append(
                flights.Animate(PresentationConfig.StatChange, weight =>
                {
                    if(IsInstanceValid(this)) Set(Between(old, stats, weight), animate);
                })));
        }
        if(IsInstanceValid(this)) Set(stats, animate);
    }

    private Task Pulse(StatPlace place, CardFlightLayer flights)
    {
        var panel = PanelOf(place);
        panel.PivotOffset = panel.Size / 2;
        return flights.PlayKeyframes(panel, PresentationConfig.StatChangePulse);
    }

    /// <summary>Shows nothing, e.g. once the card left.</summary>
    public void Clear() => Set([], animate: false);

    private void Set(IReadOnlyList<StatReading> stats, bool animate)
    {
        this.stats = stats;
        Render(animate);
    }

    private static List<StatReading> Between(List<StatReading.Number> old, IReadOnlyList<StatReading> stats, float weight)
    {
        var next = 0;
        return stats.Select(stat => stat is StatReading.Number now
            ? now with { Value = Mathf.RoundToInt(Mathf.Lerp(old[next++].Value, now.Value, weight)) }
            : stat).ToList();
    }

    private void Render() => Render(animate: false);

    private void Render(bool animate)
    {
        if(!IsNodeReady()) return;
        Turn();
        var shown = Engine.IsEditorHint() ? (ShowSample ? Sample() : []) : stats;
        foreach(var place in places) Render(place, shown.Where(stat => stat.Place == place).ToList(), animate);
    }

    private List<StatReading> Sample() =>
    [
        new StatReading.Number(15000, 10000),
        new StatReading.Number(1, 2),
        ..places.Where(place => place != StatPlace.Footer).Select(place => new StatReading.Text("3") { Place = place, Overflow = Vector2.One * SampleOverflow }),
    ];

    private void Render(StatPlace place, List<StatReading> shown, bool animate)
    {
        var panel = PanelOf(place);
        panel.Visible = shown.Count > 0;
        // Pictures and badges stand by themselves
        panel.SelfModulate = shown.All(stat => stat is StatReading.Icon or StatReading.Badge) ? Colors.Transparent : Colors.White;

        var box = BoxOf(place);
        box.AddThemeConstantOverride("separation", Mathf.RoundToInt(Spacing * Size.Y));
        var needed = shown.Select(KindOf).ToList();
        if(!kinds.TryGetValue(place, out var made) || !made.SequenceEqual(needed))
        {
            foreach(var part in box.GetChildren())
            {
                badges.Remove(part);
                box.RemoveChild(part);
                part.QueueFree();
            }
            foreach(var stat in shown) box.AddChild(NewPart(stat));
            kinds[place] = needed;
        }
        foreach(var (part, stat) in box.GetChildren().Zip(shown)) Fill((Control)part, stat, animate);
        Put(place);
    }

    private static string KindOf(StatReading stat) => stat switch
    {
        StatReading.Badge badge => badge.Scene,
        StatReading.Number { Icon: not null } => "NumberWithIcon",
        _ => stat.GetType().Name,
    };

    private static Control NewPart(StatReading stat)
    {
        switch(stat)
        {
            case StatReading.Icon: return NewPicture();
            case StatReading.Count or StatReading.Number { Icon: not null }:
                var count = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
                count.AddChild(NewPicture());
                count.AddChild(NewLabel());
                return count;
            case StatReading.Badge badge:
                // In a holder: a container would undo its scale
                var holder = new Control { MouseFilter = MouseFilterEnum.Ignore };
                var scene = ResourceLoader.Load<PackedScene>(badge.Scene).Instantiate<Control>();
                if(scene is not IStatBadge) throw new InvalidOperationException($"{badge.Scene}'s root must be an {nameof(IStatBadge)}");
                holder.AddChild(scene);
                return holder;
            default:
                var label = NewLabel();
                label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                return label;
        }
    }

    private static TextureRect NewPicture() => new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private static Label NewLabel() => new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private void Fill(Control part, StatReading stat, bool animate)
    {
        switch(stat)
        {
            case StatReading.Number { Icon: { } path } number:
                var star = part.GetChild<TextureRect>(0);
                Draw(star, stat, path);
                star.CustomMinimumSize = Vector2.One * TextHeight(stat);
                Write(part.GetChild<Label>(1), stat, $"{number.Prefix}{number.Value}");
                break;
            case StatReading.Number number: Write((Label)part, stat, $"{number.Prefix}{number.Value}"); break;
            case StatReading.Text text: Write((Label)part, stat, text.Value); break;
            case StatReading.Icon icon: Draw((TextureRect)part, stat, icon.Path); break;
            case StatReading.Count count:
                Draw(part.GetChild<TextureRect>(0), stat, count.Path);
                Write(part.GetChild<Label>(1), stat, count.Value.ToString());
                break;
            case StatReading.Badge badge:
                var scene = part.GetChild<Control>(0);
                scene.Scale = Vector2.One * BadgeScale * Size.Y / SizeConstants.CardDefaultSize.Y;
                part.CustomMinimumSize = scene.CustomMinimumSize * scene.Scale;
                if(badges.TryGetValue(part, out var value) && value == badge.Value) break;
                badges[part] = badge.Value;
                ((IStatBadge)scene).Show(badge.Value, animate);
                break;
            default: throw new NotSupportedException($"How is a {stat.GetType().Name} shown?");
        }
    }

    private void Draw(TextureRect picture, StatReading stat, string path)
    {
        picture.CustomMinimumSize = Vector2.One * (stat.Place == StatPlace.Footer ? IconSize : CornerIconSize) * Size.Y;
        picture.Texture = ResourceLoader.Load<Texture2D>(path);
    }

    private int TextHeight(StatReading stat) => Mathf.Max(1, Mathf.RoundToInt((stat.Place == StatPlace.Footer ? FontSize : CornerFontSize) * Size.Y));

    private void Write(Label label, StatReading stat, string text)
    {
        var fontSize = TextHeight(stat);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeConstantOverride("outline_size", Mathf.RoundToInt(OutlineSize * fontSize));
        label.AddThemeColorOverride("font_outline_color", OutlineColor);
        label.AddThemeColorOverride("font_color", ColorOf(stat));
        label.Text = text;
    }

    /// <summary>The colour <paramref name="stat"/> is written in: raised, lowered, or as printed.</summary>
    public Color ColorOf(StatReading stat) => stat is StatReading.Number number && number.Value != number.Printed
        ? number.Value > number.Printed ? RaisedColor : LoweredColor
        : TextColor;

    // Puts the panel at its corner, sticking out as its stats say; the footer is along the bottom
    private void Put(StatPlace place)
    {
        var panel = PanelOf(place);
        var size = panel.GetCombinedMinimumSize();
        if(place == StatPlace.Footer) size.X = Size.X;
        var shown = Engine.IsEditorHint() ? Sample() : stats;
        var outside = size * (shown.FirstOrDefault(stat => stat.Place == place)?.Overflow ?? Vector2.Zero);
        var (left, top) = (-outside.X, -outside.Y);
        var (right, bottom) = (Size.X - size.X + outside.X, Size.Y - size.Y + outside.Y);
        // The footer's own corners: it's along the bottom, as high as its text
        var footerTop = Size.Y - (PanelOf(StatPlace.Footer).Visible ? PanelOf(StatPlace.Footer).GetCombinedMinimumSize().Y : 0);
        panel.Size = size;
        panel.Position = place switch
        {
            StatPlace.FooterTopLeft => new(left, footerTop + top),
            StatPlace.FooterBottomLeft => new(left, bottom),
            StatPlace.Footer => new(0, Size.Y - size.Y),
            StatPlace.TopLeft => new(left, top),
            StatPlace.TopRight => new(right, top),
            StatPlace.CenterRight => new(right, (Size.Y - size.Y) / 2),
            StatPlace.BottomRight => new(right, bottom),
            _ => throw new NotSupportedException($"Where is {place}?"),
        };
        if(place == StatPlace.Footer) Put(StatPlace.FooterTopLeft);
    }

    // Upright on the screen: turned back by the quarters the board turned it
    private void Turn()
    {
        var turned = Turned;
        var quarters = Mathf.RoundToInt(GetGlobalTransform().Rotation / (Mathf.Pi / 2));
        turned.Size = Size;
        turned.PivotOffset = Size / 2;
        turned.Rotation = -quarters * Mathf.Pi / 2;
    }
}
