using System;
using System.Linq;
using ArC.CardGames.Components;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

// A line of MaxCards slots. It always takes the room of MaxCards cards, but only filled
// slots show, so Alignment places the cards within that room (e.g. centered). Each card
// stands or lies sideways on its own (Turn), and keeps it as the line closes gaps.
// With RoomForRested, the room is that of MaxCards cards lying sideways, so resting cards never
// widen the line; standing cards still sit side by side, the room left over around them.
[Tool]
public partial class CardLineStatic : CardLine
{
    int lastIndex = 0;

    private int _maxCards = 0;
    [Export]
    public int MaxCards { 
        get => _maxCards; 
        set
        {
            _maxCards = value;
            EvaluateContainers();
            Render();
        } 
    }
    bool roomForRested;
    /// <summary>The line keeps the room of MaxCards sideways (rested) cards, so turning cards never widens it.</summary>
    [Export]
    public bool RoomForRested
    {
        get => roomForRested;
        set
        {
            roomForRested = value;
            Render();
        }
    }

    protected override void OnComponentsSet()
    {
        EvaluateContainers(true);
    }

    public void ClearCards()
    {
        ContainerNodeManager.ApplyToChildren<CardContainer>((child) =>
        {
            child.RemoveCardAndFree();
        });
        lastIndex = 0;
        UpdateSlots();
    }

    protected override void RenderCore()
    {
        base.RenderCore();
        UpdateSlots();
        ReserveRoom();
    }

    // Empty slots take no room, so the cards line up by Alignment instead of
    // always starting at the first slot. The editor keeps showing every slot.
    private void UpdateSlots()
    {
        if(Engine.IsEditorHint()) return;
        ContainerNodeManager.ApplyToChildren<CardContainer>(child => child.Visible = child.HasCard);
    }

    // The row is always as wide as MaxCards cards, so the zone's size doesn't change as it fills
    private void ReserveRoom()
    {
        var slot = Container.GetChildren<CardContainer>().FirstOrDefault();
        if(slot is null || MaxCards == 0)
        {
            Container.CustomMinimumSize = Vector2.Zero;
            return;
        }

        var size = slot.GetCombinedMinimumSize();
        var card = SizeConstants.CardDefaultSize * CardScale;
        // A sideways card is as wide as a card is tall; the row stays a standing card tall
        var each = RoomForRested ? Mathf.Max(card.X, card.Y) : size.X;
        var height = RoomForRested ? Mathf.Max(size.Y, card.Y) : size.Y;
        var width = MaxCards * each + (MaxCards - 1) * CalculateSeparation();
        Container.CustomMinimumSize = new Vector2(Mathf.Max(width, size.X), height);
    }

    private void EvaluateContainers(bool initiation = false)
    {
        if(!IsInsideTree())
        {
            return;
        }

        lastIndex = 0;
        ContainerNodeManager.ApplyToChildren<CardContainer>((child) =>
        {
            if(child.HasChild<Card>())
            {
                lastIndex++;
            }
        });

        var currentCards = Container.GetChildCount<CardContainer>();

        if(initiation && MaxCards == 0)
        {
            // No MaxCards set: adopt the containers authored in the scene
            _maxCards = currentCards;
            return;
        }

        // Adding/removing nodes in the edited scene bypasses the editor's
        // ownership and undo tracking, so only do it at runtime; the editor
        // shows the first MaxCards containers instead
        if(Engine.IsEditorHint())
        {
            var index = 0;
            foreach(var slot in Container.GetChildren<CardContainer>()) slot.Visible = index++ < MaxCards;
            return;
        }

        if(MaxCards > currentCards)
        {
            int missingContainers = MaxCards - currentCards;
            for (int i = 0; i < missingContainers; i++)
            {
                // Create missing container
                var newContainer = new CardContainer();
                Container.AddChild(newContainer);
            }
        }
        else if(MaxCards < currentCards)
        {
            int extraContainers = currentCards - MaxCards;
            for (int i = 0; i < extraContainers; i++)
            {
                // Remove extra container
                var lastContainer = Container.GetChild(Container.GetChildCount() - 1);
                Container.RemoveChild(lastContainer);
                lastContainer.QueueFree();
            }
        }
    }

    public void RemoveCard(CardBase card, bool freeCard = true)
    {
        CardContainer cardComponent = Container.FirstChild<CardContainer>(child =>
        {
            var cardContainer = child;
            if(ReferenceEquals(cardContainer.CurrentCard?.CurrentCard, card))
            {
                return true;
            }
            return false;
        });
        RemoveCard(cardComponent.CurrentCard!, freeCard);
    }
    public void RemoveCard(Card card, bool freeCard = true)
    {
        var containers = Container.GetChildren<CardContainer>().ToList();
        int removeIndex = containers.FindIndex(container =>
            container.HasCard && ReferenceEquals(container.CurrentCard, card));

        if (removeIndex == -1)
            return;

        if(freeCard)
        {
            containers[removeIndex].RemoveCardAndFree();
        } else
        {
            containers[removeIndex].RemoveCard();
        }

        // Shift the following cards left to close the gap, each keeping how it's turned
        for (int i = removeIndex; i < containers.Count - 1; i++)
        {
            var nextContainer = containers[i + 1];
            if(!nextContainer.HasCard) break;

            var nextCard = nextContainer.CurrentCard!;
            var orientation = nextContainer.CardOrientation;
            nextContainer.RemoveCard();
            containers[i].AddCard(nextCard);
            containers[i].ChangeOrientation(orientation);
        }
        containers[^1].ChangeOrientation(Orientation.VERTICAL);
        // An extra slot past MaxCards, taken by a card that arrived on a full line, goes once it's free
        if(containers.Count > MaxCards && !containers[^1].HasCard)
        {
            Container.RemoveChild(containers[^1]);
            containers[^1].QueueFree();
        }

        lastIndex--;
        UpdateSlots();
    }

    public bool IsFull => lastIndex >= MaxCards;

    /// <summary>How <paramref name="card"/> is turned: standing or sideways (e.g. a rested member).</summary>
    public Orientation OrientationOf(Card card) => SlotOf(card).CardOrientation;

    /// <summary>Stands <paramref name="card"/> up or lays it sideways; its slot widens to fit it.</summary>
    public void Turn(Card card, Orientation orientation) => SlotOf(card).ChangeOrientation(orientation);

    private CardContainer SlotOf(Card card)
        => Container.GetChildren<CardContainer>().FirstOrDefault(slot => ReferenceEquals(slot.CurrentCard, card))
            ?? throw new InvalidOperationException($"{GetPath()} doesn't hold {card.Name}");

    // Where the next card lands once it's shown: the filled cards plus it, placed by Alignment
    // (the empty slot itself is hidden, so it has no place of its own yet)
    protected override Transform2D GetNextSlotTransform()
    {
        var slots = Container.GetChildren<CardContainer>().ToList();
        if(lastIndex >= slots.Count) return base.GetNextSlotTransform();

        var slot = slots[lastIndex];
        var size = slot.GetCombinedMinimumSize();
        var separation = CalculateSeparation();
        var count = lastIndex + 1;
        var free = Container.Size.X - (count * size.X + (count - 1) * separation);
        var start = Alignment switch
        {
            BoxContainer.AlignmentMode.Center => free / 2,
            BoxContainer.AlignmentMode.End => free,
            _ => 0
        };
        var x = start + lastIndex * (size.X + separation);
        return slot.GetCardGlobalTransformAt(new Rect2(x, 0, size.X, Container.Size.Y));
    }

    /// <summary>
    /// Adds <paramref name="card"/> after the others. A full line takes it in an extra slot for a moment: a card can
    /// arrive before the one it replaces leaves (e.g. a bloom shows the new member, then the old one goes under it);
    /// the extra slot goes once a card leaves.
    /// </summary>
    public void AddCard(Card card)
    {
        if(lastIndex >= Container.GetChildCount<CardContainer>()) Container.AddChild(new CardContainer());

        var container = Container.GetChild<CardContainer>(lastIndex++);
        container.AddCard(card);
        UpdateSlots();

        // New cards arrive face up; afterwards the game owns the face (e.g. counter blast)
        card.IsFront = true;
    }

    /// <summary>
    /// Adds <paramref name="card"/> at <paramref name="index"/> (at most after the others), the cards from there on moving
    /// one slot right, each keeping how it's turned: e.g. a bloomed member taking the place of the one it bloomed from.
    /// </summary>
    public void AddCard(Card card, int index)
    {
        index = Math.Clamp(index, 0, lastIndex);
        AddCard(card);
        var containers = Container.GetChildren<CardContainer>().ToList();
        if(index == lastIndex - 1) return;
        // Take it out of the last slot, move the cards from index on one slot right, put it at index
        var last = containers[lastIndex - 1];
        last.RemoveCard();
        for(int i = lastIndex - 1; i > index; i--)
        {
            var moving = containers[i - 1].CurrentCard!;
            var orientation = containers[i - 1].CardOrientation;
            containers[i - 1].RemoveCard();
            containers[i].AddCard(moving);
            containers[i].ChangeOrientation(orientation);
        }
        containers[index].AddCard(card);
        containers[index].ChangeOrientation(Orientation.VERTICAL);
        UpdateSlots();
    }
}
