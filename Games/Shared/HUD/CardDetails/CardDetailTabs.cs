using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>One of several cards shown in the same details, e.g. a G unit and its heart.</summary>
public sealed record DetailTab(string Name, CardDetail Detail);

/// <summary>
/// The tabs of a card details scene (%Tabs), when what's in play is more than one card: which ones is up to the game
/// (CardDetailsView.TabsOf). The Buttons placed under it in the scene are the tabs, in order; unused ones hide, and all of
/// it with a single card. More tabs than buttons fails: add a button.
/// </summary>
[GlobalClass]
public partial class CardDetailTabs : BoxContainer
{
    IReadOnlyList<DetailTab> tabs = [];

    IReadOnlyList<Button> Buttons => GetChildren().OfType<Button>().ToList();

    /// <summary>A tab was pressed.</summary>
    public event Action<CardDetail>? Picked;

    public override void _Ready()
    {
        var group = new ButtonGroup();
        foreach(var (button, index) in Buttons.Select((button, index) => (button, index)))
        {
            button.ToggleMode = true;
            button.ButtonGroup = group;
            button.Pressed += () => Picked?.Invoke(tabs[index].Detail);
        }
    }

    /// <summary>Shows <paramref name="tabs"/>, the first one open.</summary>
    public void Show(IReadOnlyList<DetailTab> tabs)
    {
        var buttons = Buttons;
        if(tabs.Count > buttons.Count) throw new InvalidOperationException($"{GetPath()} has {buttons.Count} button(s) for {tabs.Count} tabs ({string.Join(", ", tabs.Select(tab => tab.Name))}): add a Button under it in the details scene");
        this.tabs = tabs;
        for(int i = 0; i < buttons.Count; i++)
        {
            buttons[i].Visible = i < tabs.Count;
            if(i < tabs.Count) buttons[i].Text = tabs[i].Name;
            buttons[i].SetPressedNoSignal(i == 0);
        }
        Visible = tabs.Count > 1;
    }
}
