using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// Shows one card, sized by CardScale, in the container its scene holds (%Container). Changing the card is only for
/// subclasses, one per source: <see cref="CardSlot"/> shows what its ArC zone holds. A zone that always lies sideways
/// (e.g. the trigger zone) goes in a QuarterTurnContainer.
/// </summary>
[Tool]
public abstract partial class CardArea : PanelContainer, ICardLocation
{
    CardContainer? container;
    // Looked up when used: in the editor, rebuilding the C# project resets the field while the node stays ready
    protected CardContainer Container => container ??= GetNode<CardContainer>($"%{nameof(Container)}");

    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = SizeConstants.DefaultCardScale;

    [Export]
    public bool FlippedAppearance { get; set { field = value; Render(); } } = false;

    public override void _Ready() => Render();

    private void Render()
    {
        if (IsNodeReady())
        {
            Container.FlippedAppearance = FlippedAppearance;
            Container.CardScale = CardScale;
        }
    }

    public Card? FindCardNode(CardBase card)
    {
        var shown = Container.CurrentCard;
        return shown is not null && shown.CurrentCard.IsSame(card) ? shown : null;
    }

    public Transform2D GetCardTransform(CardBase? card)
    {
        return Container.GetCardGlobalTransform();
    }

    protected void ClearCard()
    {
        Container.RemoveCardAndFree();
    }

    protected void AddCard(Card card)
    {
        Container.AddCard(card);
    }
}
