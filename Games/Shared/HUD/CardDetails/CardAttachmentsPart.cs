using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// The cards attached to the card shown, where it is in play (an Xyz Monster's materials, a member's supports). Which
/// ones a game's details list is up to the game; provided by the details root (CardDetailsView).
/// </summary>
public interface IAttachedToCard
{
    IEnumerable<CardBase> AttachedTo(CardInPlay card);
}

/// <summary>Lists cards over the board, each to tap for its details. Provided by an ancestor; without one, nothing can be listed.</summary>
public interface ICardLister
{
    void List(string title, IReadOnlyList<CardBase> cards);
    /// <summary>Lists <paramref name="zone"/>'s cards, those that are spent there darkened; nothing when it's empty.</summary>
    void List(string title, ICardSpace zone);
}

/// <summary>
/// A button of the card details listing the cards attached to the card (IAttachedToCard) on the ICardLister an ancestor
/// provides. Hidden when nothing is attached, when nothing can list them (e.g. the deck builder), and when one skill is
/// in focus. Its text is the scene's.
/// </summary>
[GlobalClass]
public partial class CardAttachmentsPart : Button, ICardDetailPart
{
    /// <summary>What the list is titled.</summary>
    [Export] public string ListTitle { get; set; } = "Attachments";

    IReadOnlyList<CardBase> attached = [];

    public override void _Ready() => Pressed += () => this.DependOn<ICardLister?>(null)?.List(ListTitle, attached);

    public void Show(CardDetail detail)
    {
        attached = !detail.IsFocused && detail.InPlay is { } inPlay && this.DependOn<IAttachedToCard?>(null) is { } game
            ? game.AttachedTo(inPlay).ToList()
            : [];
        Visible = attached.Count > 0 && this.DependOn<ICardLister?>(null) is not null;
    }
}
