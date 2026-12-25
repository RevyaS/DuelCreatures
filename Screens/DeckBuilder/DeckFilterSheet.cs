using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>One value to filter by in a <see cref="DeckFilterSheet"/>, e.g. Cyberse.</summary>
public sealed record FilterOption(DeckFilter Filter, string Text, bool On);

/// <summary>
/// A sheet over the lower part of the screen with the values cards can be filtered by, in groups; the deck stays in sight
/// above it. A long group shows its first values until asked for the rest, and typing leaves only the values with that text, in
/// every group. Only shows and tells what was pressed: a press above the sheet closes it.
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
    /// <summary>How many values a group shows at first; the picked ones always show.</summary>
    [Export] public int MostShown { get; set; } = 12;
    /// <summary>The button that shows the rest of a group: {0} more.</summary>
    [Export] public string MoreText { get; set; } = "+ {0} more";
    [Export] public Color MoreColor { get; set; } = new(1f, 0.8f, 0.2f);
    /// <summary>With fewer values than this in all, there's no search: they are in sight anyway.</summary>
    [Export] public int SearchFrom { get; set; } = 16;
    [Export] public string NothingFoundText { get; set; } = "Nothing found";
    /// <summary>The button that closes it: {0} cards match.</summary>
    [Export] public string ShowText { get; set; } = "Show {0} cards";

    Control Outside = null!;
    DragScrollContainer Scroll = null!;
    VBoxContainer Groups = null!;
    LineEdit SearchBar = null!;
    Button ClearButton = null!, ShowButton = null!;

    List<FilterOption> options = [];
    // The groups that show all their values
    readonly HashSet<DeckFilter> opened = [];

    /// <summary>The phone's keyboard is up for the search.</summary>
    public bool IsTyping => SearchBar.HasFocus();

    /// <summary>A value was switched on or off.</summary>
    public event Action<DeckFilter, string, bool>? Toggled;
    public event Action? Cleared;

    public override void _Ready()
    {
        Outside = GetNode<Control>($"%{nameof(Outside)}");
        Scroll = GetNode<DragScrollContainer>($"%{nameof(Scroll)}");
        Groups = GetNode<VBoxContainer>($"%{nameof(Groups)}");
        SearchBar = GetNode<LineEdit>($"%{nameof(SearchBar)}");
        ClearButton = GetNode<Button>($"%{nameof(ClearButton)}");
        ShowButton = GetNode<Button>($"%{nameof(ShowButton)}");
        ShowButton.Pressed += Hide;
        ClearButton.Pressed += () => Cleared?.Invoke();
        SearchBar.TextChanged += _ =>
        {
            Render();
            Scroll.ScrollVertical = 0;
        };
        SearchBar.TextSubmitted += _ => SearchBar.ReleaseFocus();
        // The keyboard covers the lower half: the sheet takes the deck's place meanwhile
        SearchBar.FocusEntered += Outside.Hide;
        SearchBar.FocusExited += Outside.Show;
        Outside.GuiInput += e =>
        {
            if(e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) Hide();
        };
    }

    public void Show(IEnumerable<FilterOption> options, int matching)
    {
        this.options = options.ToList();
        opened.Clear();
        SearchBar.Clear();
        SearchBar.Visible = this.options.Count >= SearchFrom;
        Render();
        ShowMatching(matching);
        Show();
    }

    private void Render()
    {
        Groups.FreeChildren();
        var search = Letters(SearchBar.Text);
        foreach(var group in options.Where(option => Letters(option.Text).Contains(search, StringComparison.OrdinalIgnoreCase)).GroupBy(option => option.Filter))
        {
            Groups.AddChild(CreateLabel(group.Key.Name));

            var values = new HFlowContainer();
            values.AddThemeConstantOverride("h_separation", Separation);
            values.AddThemeConstantOverride("v_separation", Separation);
            var all = opened.Contains(group.Key) || search.Length > 0;
            var shown = group.Where((option, index) => all || index < MostShown || option.On).ToList();
            foreach(var option in shown) values.AddChild(Create(option));
            if(shown.Count < group.Count()) values.AddChild(CreateMore(group.Key, group.Count() - shown.Count));
            Groups.AddChild(values);
        }
        if(Groups.GetChildCount() == 0) Groups.AddChild(CreateLabel(NothingFoundText));
    }

    // "cyber dragon" finds Cyberdragon, and "devis" DEV_IS
    private static string Letters(string text) => string.Concat(text.Where(char.IsLetterOrDigit));

    private Label CreateLabel(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", TitleFontSize);
        return label;
    }

    private Button CreateMore(DeckFilter filter, int count)
    {
        var button = CreateButton(string.Format(MoreText, count));
        button.AddThemeColorOverride("font_color", MoreColor);
        button.Pressed += () =>
        {
            if(Scroll.LastGestureWasDrag) return;
            opened.Add(filter);
            // Once the button is done with its press: rendering frees it
            Callable.From(Render).CallDeferred();
        };
        return button;
    }

    // Takes no focus: that would close the keyboard and move the button away from under the finger
    private Button CreateButton(string text)
    {
        var button = new Button { Text = $" {text} ", CustomMinimumSize = OptionSize, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", FontSize);
        return button;
    }

    public void ShowMatching(int matching) => ShowButton.Text = string.Format(ShowText, matching);

    private Button Create(FilterOption option)
    {
        var button = CreateButton(option.Text);
        button.ToggleMode = true;
        var picked = new StyleBoxFlat { BgColor = PickedColor };
        picked.SetCornerRadiusAll(PickedCornerRadius);
        foreach(var state in new[] { "pressed", "hover_pressed" }) button.AddThemeStyleboxOverride(state, picked);
        foreach(var state in new[] { "font_pressed_color", "font_hover_pressed_color" }) button.AddThemeColorOverride(state, PickedTextColor);
        button.SetPressedNoSignal(option.On);
        button.Toggled += on =>
        {
            // Let go after scrolling the sheet
            if(Scroll.LastGestureWasDrag) button.SetPressedNoSignal(!on);
            else
            {
                options = options.Select(other => other.Filter == option.Filter && other.Text == option.Text ? other with { On = on } : other).ToList();
                Toggled?.Invoke(option.Filter, option.Text, on);
            }
        };
        return button;
    }
}
