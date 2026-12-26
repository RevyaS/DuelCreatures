using ArC.CardGames.Components;
using Godot;

/// <summary>A card out of a pack shown big with its details, and what it is: its rarity, and the notes of the pull.</summary>
public partial class PulledCardView : BigCardView
{
    public void Show(CardBase card, string caption, Color color)
    {
        var label = GetNode<Label>("%Caption");
        label.Text = caption;
        label.SelfModulate = color;
        Show(card);
    }
}
