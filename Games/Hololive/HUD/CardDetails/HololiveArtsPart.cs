using System.Collections.Generic;
using ArC.CardGames;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// A member's arts, one row each: cheer cost, name, damage, and under them what else it does, if anything. The other skills stay with the SkillTextPart (set its
/// IncludeAttacks off). With an IActivationGate provided (in a game), a row is a button, enabled while the art can be
/// performed; pressing it declares the attack. Hidden while one skill is in focus.
/// </summary>
[Tool]
public partial class HololiveArtsPart : VBoxContainer, ICardDetailPart
{
    [Export] public int FontSize { get; set { field = value; RenderSample(); } } = 32;
    /// <summary>The size of an art's effect, under its name.</summary>
    [Export] public int TextFontSize { get; set { field = value; RenderSample(); } } = 26;
    [Export] public Color DamageColor { get; set { field = value; RenderSample(); } } = Colors.White;
    /// <summary>The cheer icons of a cost, by colour; one unset shows as a dot of the colour below.</summary>
    [Export] public Texture2D? WhiteCheer { get; set { field = value; RenderSample(); } }
    [Export] public Texture2D? GreenCheer { get; set { field = value; RenderSample(); } }
    [Export] public Texture2D? RedCheer { get; set { field = value; RenderSample(); } }
    [Export] public Texture2D? BlueCheer { get; set { field = value; RenderSample(); } }
    [Export] public Texture2D? ColorlessCheer { get; set { field = value; RenderSample(); } }
    [Export] public Color WhiteColor { get; set { field = value; RenderSample(); } } = new(0.95f, 0.95f, 0.95f);
    [Export] public Color GreenColor { get; set { field = value; RenderSample(); } } = new(0.3f, 0.75f, 0.35f);
    [Export] public Color RedColor { get; set { field = value; RenderSample(); } } = new(0.9f, 0.25f, 0.25f);
    [Export] public Color BlueColor { get; set { field = value; RenderSample(); } } = new(0.25f, 0.5f, 0.95f);
    [Export] public Color ColorlessColor { get; set { field = value; RenderSample(); } } = new(0.6f, 0.6f, 0.6f);
    /// <summary>Each cheer icon's side, in pixels.</summary>
    [Export] public int CostIconSize { get; set { field = value; RenderSample(); } } = 36;
    /// <summary>Space between the cost and the name.</summary>
    [Export] public int CostGap { get; set { field = value; RenderSample(); } } = 12;

    /// <summary>Editor only: the sample art's name and effect (its cost has a cheer of every colour).</summary>
    [ExportGroup("Editor preview")]
    [Export] public string SampleName { get; set { field = value; RenderSample(); } } = "Sample Art";
    [Export(PropertyHint.MultilineText)] public string SampleText { get; set { field = value; RenderSample(); } } = "This art gets +20 damage for each cheer on this member.";

    public override void _Ready() => RenderSample();

    private void RenderSample()
    {
        if(!EditorSample.Shows(this)) return;
        EditorSample.Clear(this);
        AddChild(Row(new HololiveArt(SampleName, 50, new CheerCost { White = 1, Green = 1, Red = 1, Blue = 1, Colorless = 1 }), SampleText));
    }

    readonly List<(Button Button, HololiveArt Art)> buttons = [];
    CardDetail? detail;
    IActivationGate? gate;

    public void Show(CardDetail detail)
    {
        this.detail = detail;
        this.FreeChildren();
        buttons.Clear();
        var arts = detail.IsFocused ? [] : (detail.Card as HololiveMemberCard)?.Arts ?? [];
        UseGate(arts.Length > 0 ? ActivationGates.ProvidedTo(this) : null);
        foreach(var art in arts) AddChild(Row(art, art.Text is { Parts.Count: > 0 } text ? text.ToString() : null));
        Visible = arts.Length > 0;
        Refresh();
    }

    // A row sized by its labels; in a game, a button under them takes the press
    private Control Row(HololiveArt art, string? effectText)
    {
        var row = new PanelContainer();
        row.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        if(gate is not null)
        {
            var button = new Button();
            button.Pressed += () => OnPressed(art);
            row.AddChild(button);
            buttons.Add((button, art));
        }
        var labels = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        labels.AddThemeConstantOverride("separation", CostGap);
        labels.AddChild(Cost(art.Cost));
        var name = new Label
        {
            Text = art.Name,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        name.AddThemeFontSizeOverride("font_size", FontSize);
        var damage = new Label { Text = art.Damage.ToString(), HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore };
        damage.AddThemeFontSizeOverride("font_size", FontSize);
        damage.AddThemeColorOverride("font_color", DamageColor);
        labels.AddChild(name);
        labels.AddChild(damage);
        if(string.IsNullOrEmpty(effectText))
        {
            row.AddChild(labels);
            return row;
        }
        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        var effect = new Label { Text = effectText, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        effect.AddThemeFontSizeOverride("font_size", TextFontSize);
        lines.AddChild(labels);
        lines.AddChild(effect);
        row.AddChild(lines);
        return row;
    }

    /// <summary>A cost as icons, one per cheer: white, green, red, blue, then colourless (also the baton pass's).</summary>
    public Control Cost(CheerCost cost)
    {
        var icons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        IEnumerable<(int Count, Texture2D? Icon, Color Color)> parts =
        [
            (cost.White, WhiteCheer, WhiteColor), (cost.Green, GreenCheer, GreenColor), (cost.Red, RedCheer, RedColor),
            (cost.Blue, BlueCheer, BlueColor), (cost.Colorless, ColorlessCheer, ColorlessColor),
        ];
        foreach(var (count, icon, color) in parts)
        {
            for(int i = 0; i < count; i++) icons.AddChild(CheerIcon(icon, color));
        }
        return icons;
    }

    private Control CheerIcon(Texture2D? icon, Color color)
    {
        var size = new Vector2(CostIconSize, CostIconSize);
        if(icon is not null)
        {
            return new TextureRect
            {
                Texture = icon, CustomMinimumSize = size, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore,
            };
        }
        var dot = new Panel { CustomMinimumSize = size, MouseFilter = MouseFilterEnum.Ignore };
        dot.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = color, CornerRadiusTopLeft = CostIconSize, CornerRadiusTopRight = CostIconSize,
            CornerRadiusBottomLeft = CostIconSize, CornerRadiusBottomRight = CostIconSize,
        });
        return dot;
    }

    private void OnPressed(HololiveArt art)
    {
        if(detail is null || gate is null || !gate.CanActivate(detail.Card, detail.From, art)) return;
        gate.Activate(detail.Card, detail.From, art);
    }

    // Enabled exactly while the gate allows it
    private void Refresh()
    {
        foreach(var (button, art) in buttons)
        {
            button.Disabled = detail is null || gate is null || !gate.CanActivate(detail.Card, detail.From, art);
        }
    }

    private void UseGate(IActivationGate? next)
    {
        if(gate.IsSame(next)) return;
        if(gate is not null) gate.Changed -= Refresh;
        gate = next;
        if(gate is not null) gate.Changed += Refresh;
    }

    public override void _ExitTree()
    {
        if(gate is not null) gate.Changed -= Refresh;
        gate = null;
    }
}
