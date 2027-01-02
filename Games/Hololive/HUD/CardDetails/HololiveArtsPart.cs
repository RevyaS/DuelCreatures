using System.Collections.Generic;
using ArC.CardGames;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// A member's arts, one row each: cheer cost, name, damage, and under them what else it does, if anything. The other skills stay with the SkillTextPart (set its
/// IncludeAttacks off). With an IActivationGate provided (in a game), a row is a button, enabled while the art can be
/// performed; pressing it declares the attack. With IArtDamages provided too, a member on the stage shows its damage with
/// effects, coloured when it isn't the printed one. Hidden while one skill is in focus.
/// </summary>
[Tool]
public partial class HololiveArtsPart : VBoxContainer, ICardDetailPart
{
    [Export] public int FontSize { get; set { field = value; RenderSample(); } } = 32;
    /// <summary>The size of an art's effect, under its name.</summary>
    [Export] public int TextFontSize { get; set { field = value; RenderSample(); } } = 26;
    [Export] public Color DamageColor { get; set { field = value; RenderSample(); } } = Colors.White;
    /// <summary>A damage that effects put above the printed one.</summary>
    [Export] public Color RaisedColor { get; set { field = value; RenderSample(); } } = new(0.35f, 0.7f, 1f);
    /// <summary>A damage that effects put below the printed one.</summary>
    [Export] public Color LoweredColor { get; set { field = value; RenderSample(); } } = new(1f, 0.6f, 0.15f);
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

    /// <summary>Space around what a row says, inside its button.</summary>
    [Export] public int RowPadding { get; set { field = value; RenderSample(); } }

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
    readonly List<(Label Label, HololiveArt Art)> damages = [];
    CardDetail? shown;
    readonly DetailActivations activations = new();

    public void Show(CardDetail detail)
    {
        this.FreeChildren();
        buttons.Clear();
        damages.Clear();
        shown = detail;
        var arts = detail.IsFocused ? [] : (detail.Card as HololiveMemberCard)?.Arts ?? [];
        activations.Follow(this, detail, Refresh);
        foreach(var art in arts) AddChild(Row(art, art.Text is { Parts.Count: > 0 } text ? text.ToString() : null));
        Visible = arts.Length > 0;
        Refresh();
    }

    // A row sized by its labels; in a game, a button under them takes the press
    private Control Row(HololiveArt art, string? effectText)
    {
        var row = new PanelContainer();
        row.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        if(activations.Available)
        {
            var button = new Button();
            button.Pressed += () => activations.Activate(art);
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
        var damage = new Label { HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore };
        damage.AddThemeFontSizeOverride("font_size", FontSize);
        WriteDamage(damage, art, art.Damage);
        damages.Add((damage, art));
        labels.AddChild(name);
        labels.AddChild(damage);
        var padding = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach(var side in new[] { "left", "top", "right", "bottom" }) padding.AddThemeConstantOverride($"margin_{side}", RowPadding);
        row.AddChild(padding);
        if(string.IsNullOrEmpty(effectText))
        {
            padding.AddChild(labels);
            return row;
        }
        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        var effect = new Label { Text = effectText, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        effect.AddThemeFontSizeOverride("font_size", TextFontSize);
        lines.AddChild(labels);
        lines.AddChild(effect);
        padding.AddChild(lines);
        return row;
    }

    /// <summary>A cost as icons, one per cheer: white, green, red, blue, then colourless.</summary>
    private Control Cost(CheerCost cost)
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

    private void WriteDamage(Label label, HololiveArt art, int damage)
    {
        label.Text = damage.ToString();
        label.AddThemeColorOverride("font_color", damage > art.Damage ? RaisedColor : damage < art.Damage ? LoweredColor : DamageColor);
    }

    // Enabled exactly while the gate allows it. The damage is read again too: effects may have changed it since
    private void Refresh()
    {
        if(this.DependOn<IArtDamages?>(null) is { } now && shown?.InPlay is { } member)
        {
            foreach(var (label, art) in damages) WriteDamage(label, art, now.DamageOf(member, art));
        }
        foreach(var (button, art) in buttons) button.Disabled = !activations.CanActivate(art);
    }
}
