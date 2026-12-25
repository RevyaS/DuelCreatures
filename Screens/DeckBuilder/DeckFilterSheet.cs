using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>One value to filter by in a <see cref="DeckFilterSheet"/>, e.g. Cyberse.</summary>
public sealed record FilterOption(DeckFilter Filter, string Text, bool On);

/// <summary>
/// A sheet over the lower part of the screen with the values cards can be filtered by, in groups; the deck stays in sight
/// above it. Only shows and tells what was pressed: a press above the sheet closes it.
/// </summary>
public partial class DeckFilterSheet : Control
{
    [Export] public int FontSize { get; set; } = 34;
    [Export] public int TitleFontSize { get; set; } = 30;
    [Export] public Vector2 OptionSize { get; set; } = new(120, 90);
    [Export] public int Separation { get; set; } = 12;
    [Export] public Color PickedColor { get; set; } = new(1f, 0.8f, 0.2f);
    [Export] public int PickedCornerRadius { get; set; } = 6;
    [Export] public Color PickedTextColor { get; set; } = new(0.1f, 0.1f, 0.1f);
    /// <summary>The button that closes it: {0} cards match.</summary>
    [Export] public string ShowText { get; set; } = "Show {0} cards";

    Control Outside = null!;
    DragScrollContainer Scroll = null!;
    VBoxContainer Groups = null!;
    Button ClearButton = null!, ShowButton = null!;

    /// <summary>A value was switched on or off.</summary>
    public event Action<DeckFilter, string, bool>? Toggled;
    public event Action? Cleared;

    public override void _Ready()
    {
        Outside = GetNode<Control>($"%{nameof(Outside)}");
        Scroll = GetNode<DragScrollContainer>($"%{nameof(Scroll)}");
        Groups = GetNode<VBoxContainer>($"%{nameof(Groups)}");
        ClearButton = GetNode<Button>($"%{nameof(ClearButton)}");
        ShowButton = GetNode<Button>($"%{nameof(ShowButton)}");
        ShowButton.Pressed += Hide;
        ClearButton.Pressed += () => Cleared?.Invoke();
        Outside.GuiInput += e =>
        {
            if(e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) Hide();
        };
    }

    public void Show(IEnumerable<FilterOption> options, int matching)
    {
        Groups.FreeChildren();
        foreach(var group in options.GroupBy(option => option.Filter))
        {
            var title = new Label { Text = group.Key.Name };
            title.AddThemeFontSizeOverride("font_size", TitleFontSize);
            Groups.AddChild(title);

            var values = new HFlowContainer();
            values.AddThemeConstantOverride("h_separation", Separation);
            values.AddThemeConstantOverride("v_separation", Separation);
            foreach(var option in group) values.AddChild(Create(option));
            Groups.AddChild(values);
        }
        ShowMatching(matching);
        Show();
    }

    public void ShowMatching(int matching) => ShowButton.Text = string.Format(ShowText, matching);

    private Button Create(FilterOption option)
    {
        var button = new Button { Text = $" {option.Text} ", ToggleMode = true, CustomMinimumSize = OptionSize };
        button.AddThemeFontSizeOverride("font_size", FontSize);
        var picked = new StyleBoxFlat { BgColor = PickedColor };
        picked.SetCornerRadiusAll(PickedCornerRadius);
        foreach(var state in new[] { "pressed", "hover_pressed" }) button.AddThemeStyleboxOverride(state, picked);
        foreach(var state in new[] { "font_pressed_color", "font_hover_pressed_color" }) button.AddThemeColorOverride(state, PickedTextColor);
        button.SetPressedNoSignal(option.On);
        button.Toggled += on =>
        {
            // Let go after scrolling the sheet
            if(Scroll.LastGestureWasDrag) button.SetPressedNoSignal(!on);
            else Toggled?.Invoke(option.Filter, option.Text, on);
        };
        return button;
    }
}
