using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;

public partial class CardList : Control, ICollapsiblePrompt
{
    // A swipe down on the list's panel (not the screen behind it, whose press closes the list) collapses its PromptLayer
    public Control SwipeArea => CardListPanel;
    public bool IsShowing => IsVisibleInTree();

    CardListPanel CardListPanel = null!;
    
    public bool CanClose { get; set; } = true;

    public override void _Ready()
    {
        CardListPanel = GetNode<CardListPanel>($"%{nameof(CardListPanel)}");
        CardListPanel.CardPressed += OnCardPressed;

        VisibilityChanged += OnVisibilityChanged;
    }

    private void OnVisibilityChanged()
    {
        if(!Visible)
        {
            OnClosed?.Invoke();
        }
    }

    readonly List<Control> letThrough = [];

    /// <summary>
    /// Clicks on <paramref name="control"/> reach it while the list is open (e.g. the card details, to read and use
    /// them), and don't count as a click outside the list (which closes it).
    /// </summary>
    public void LetThrough(Control control)
    {
        if(!letThrough.Contains(control)) letThrough.Add(control);
    }

    // The list covers the screen to catch clicks outside it, except over the controls it lets through
    public override bool _HasPoint(Vector2 point)
    {
        var global = GetGlobalTransform() * point;
        if(letThrough.Any(control => IsInstanceValid(control) && UnderPointer.Contains(control, global))) return false;
        return new Rect2(Vector2.Zero, Size).HasPoint(point);
    }

    public override void _GuiInput(InputEvent e)
    {
        // Mouse click or touch
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            if(CanClose)
            {
                Hide();
            }
        }
    }

    private void OnCardPressed(Card card)
    {
        CardPressed?.Invoke(card);
    }

    /// <summary>Lists the cards, those that are <paramref name="spent"/> darkened.</summary>
    public void Show(string title, IEnumerable<CardBase> cardsToShow, Func<CardBase, bool>? spent = null)
    {
        CardListPanel.Setup(title, cardsToShow, spent);
        Show();
    }

    /// <summary>The card nodes shown, in the order they were given to <see cref="Show"/>.</summary>
    public IReadOnlyList<Card> ShownCards => CardListPanel.ShownCards;

    /// <summary>The card node shown at <paramref name="point"/> (global), if any.</summary>
    public Card? CardAt(Vector2 point) => IsShowing && UnderPointer.Contains(CardListPanel, point) ? UnderPointer.Find(ShownCards, point) : null;

    public event Action<Card>? CardPressed;
    public event Action? OnClosed;
}