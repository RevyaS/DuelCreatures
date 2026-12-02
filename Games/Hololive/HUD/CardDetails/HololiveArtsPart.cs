using System.Collections.Generic;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// A member's arts, one row each: the art's name on the left, its damage on the right. The other skills stay with the
/// SkillTextPart (set its IncludeAttacks off). In a game (an IActivationGate is provided) each row is a button, enabled
/// while the gate allows performing that art (the performance step); pressing it activates the art, which declares the
/// attack. Hidden for cards without arts and while one skill is in focus.
/// </summary>
[Tool]
public partial class HololiveArtsPart : VBoxContainer, ICardDetailPart
{
    [Export] public int FontSize { get; set; } = 32;
    [Export] public Color DamageColor { get; set; } = Colors.White;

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
        row.AddChild(labels);
        return row;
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
        if(ReferenceEquals(gate, next)) return;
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
