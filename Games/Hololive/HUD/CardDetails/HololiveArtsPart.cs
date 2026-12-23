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
    [Export] public int FontSize { get; set; } = 32;
    /// <summary>The size of an art's effect, under its name.</summary>
    [Export] public int TextFontSize { get; set; } = 26;
    [Export] public Color DamageColor { get; set; } = Colors.White;
    /// <summary>The cheer icons of a cost, by colour; one unset shows as a dot of the colour below.</summary>
    [Export] public Texture2D? WhiteCheer { get; set; }
    [Export] public Texture2D? GreenCheer { get; set; }
    [Export] public Texture2D? RedCheer { get; set; }
    [Export] public Texture2D? BlueCheer { get; set; }
    [Export] public Texture2D? ColorlessCheer { get; set; }
    [Export] public Color WhiteColor { get; set; } = new(0.95f, 0.95f, 0.95f);
    [Export] public Color GreenColor { get; set; } = new(0.3f, 0.75f, 0.35f);
    [Export] public Color RedColor { get; set; } = new(0.9f, 0.25f, 0.25f);
    [Export] public Color BlueColor { get; set; } = new(0.25f, 0.5f, 0.95f);
    [Export] public Color ColorlessColor { get; set; } = new(0.6f, 0.6f, 0.6f);
    /// <summary>Each cheer icon's side, in pixels.</summary>
    [Export] public int CostIconSize { get; set; } = 36;
    /// <summary>Space between the cost and the name.</summary>
    [Export] public int CostGap { get; set; } = 12;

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
        foreach(var art in arts) AddChild(Row(art));
        Visible = arts.Length > 0;
        Refresh();
    }

    // A row sized by its labels; in a game, a button under them takes the press
    private Control Row(HololiveArt art)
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
        if(art.Text is not { } text || text.Parts.Count == 0)
        {
            row.AddChild(labels);
            return row;
        }
        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        var effect = new Label { Text = text.ToString(), AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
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
