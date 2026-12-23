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
    protected CardContainer Container { get; private set; } = null!;

    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = SizeConstants.DefaultCardScale;

    [Export]
    public bool FlippedAppearance { get; set { field = value; Render(); } } = false;

    public override void _Ready()
    {
        Container = GetNode<CardContainer>($"%{nameof(Container)}");
        Render();
    }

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
