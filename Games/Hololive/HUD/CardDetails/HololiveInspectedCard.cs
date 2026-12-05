using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Stats;
using Godot;

/// <summary>
/// The card whose details are shown, big, as on the board, with the cards attached to it (supports, the members it
/// bloomed from, cheers) stacked behind it, their edges showing. Swiping left or right turns the stack: the next card
/// comes to the front and the details show it (an attached card's skills only to read); turning back to the member
/// shows its details again. A member on the stage shows its state there (its HP, damage, cheers).
/// <para>
/// The part is the front card: it fills the part, and the part, with the details scene holding it, is sized as a card
/// at <see cref="CardScale"/> of the card component's own size, so the rest of the details (a footer, the count) are
/// placed with anchors on the card. The cards behind are offset by <see cref="BehindOffset"/> (a ratio of the card's
/// size) each, outside the card, at most <see cref="MaxBehind"/> of them. In the editor the card and the cards behind
/// are outlined (<see cref="EditorOutline"/>). %Count (a Label, optional) shows which card of how many is in front.
/// </para>
/// </summary>
[Tool]
public partial class HololiveInspectedCard : Control, ICardDetailPart
{
    float cardScale = 0.7f;
    Vector2 behindOffset = new(0.05f, -0.035f);
    int maxBehind = 3;

    /// <summary>The card's size, a ratio of the card component's own size: the part and the details scene take it.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale
    {
        get => cardScale;
        set { cardScale = value; Fit(); }
    }

    /// <summary>Each card behind is moved this much from the one in front, as a ratio of the card's size.</summary>
    [Export]
    public Vector2 BehindOffset
    {
        get => behindOffset;
        set { behindOffset = value; QueueRedraw(); Layout(); }
    }

    [Export]
    public int MaxBehind
    {
        get => maxBehind;
        set { maxBehind = value; QueueRedraw(); }
    }

    /// <summary>Editor only: the outline of the card and of the cards behind it.</summary>
    [Export] public Color EditorOutline { get; set; } = new(1f, 0.85f, 0.2f, 0.8f);
    /// <summary>The tint of the cards behind, so the front one stands out.</summary>
    [Export] public Color BehindTint { get; set; } = new(0.6f, 0.6f, 0.6f);
    /// <summary>The scale of the cheers on the card (its Attachments), against the card's own: smaller on a big card.</summary>
    [Export(PropertyHint.Range, "0.1, 2.0, 0.05")] public float CheersScale { get; set; } = 0.6f;
    /// <summary>How far a press has to move sideways to turn the stack, in pixels.</summary>
    [Export] public float SwipeDistance { get; set; } = 80;
    /// <summary>The count: {0} is the front card's place, {1} how many cards there are.</summary>
    [Export] public string CountFormat { get; set; } = "{0} / {1}";

    // The member's details as first asked, and the cards in turn order: it first, then what's attached to it
    CardDetail? root;
    List<CardBase> stack = [];
    int front;
    readonly List<Card> shown = [];
    Vector2? pressedAt;
    // Set while this part turns the stack itself, so the details it asks for keep the stack
    bool turning;

    Label? CountLabel => GetNodeOrNull<Label>("%Count");

    Vector2 CardSize => SizeConstants.CardDefaultSize * CardScale;

    /// <summary>The card and the most cards behind it, relative to the part.</summary>
    public Rect2 Bounds
    {
        get
        {
            var size = CardSize;
            var reach = BehindOffset * size * MaxBehind;
            var topLeft = new Vector2(Mathf.Min(0, reach.X), Mathf.Min(0, reach.Y));
            var bottomRight = new Vector2(Mathf.Max(size.X, size.X + reach.X), Mathf.Max(size.Y, size.Y + reach.Y));
            return new Rect2(topLeft, bottomRight - topLeft);
        }
    }

    public override void _Ready()
    {
        Fit();
        if(Engine.IsEditorHint()) return;
        MouseFilter = MouseFilterEnum.Stop;
        Resized += Layout;
    }

    // The part and the details scene holding it (its parent, unless a container sizes it) take the card's size, from
    // their top left corner
    private void Fit()
    {
        if(!IsInsideTree()) return;
        var size = CardSize;
        if(GetParent() is Control holder && holder.GetParent() is not Container)
        {
            holder.CustomMinimumSize = size;
            holder.Size = size;
        }
        CustomMinimumSize = size;
        QueueRedraw();
        Layout();
    }

    public override void _Draw()
    {
        if(!Engine.IsEditorHint()) return;
        var size = CardSize;
        var step = BehindOffset * size;
        for(int depth = MaxBehind; depth >= 1; depth--)
        {
            DrawRect(new Rect2(step * depth, size), EditorOutline with { A = EditorOutline.A * 0.4f }, filled: false, width: 2);
        }
        DrawRect(new Rect2(Vector2.Zero, size), EditorOutline, filled: false, width: 4);
    }

    public void Show(CardDetail detail)
    {
        if(Engine.IsEditorHint()) return;
        if(!turning)
        {
            root = detail;
            stack = [ detail.Card, .. Attached(detail) ];
            front = 0;
        }
        Render();
    }

    // What's attached to the member where it is: supports, the members it bloomed from (latest first), cheers
    private static IEnumerable<CardBase> Attached(CardDetail detail)
    {
        if(InPlay(detail) is not { } member) return [];
        return member.Attached(HololiveAttachments.Supports).Cards.Cast<CardBase>()
            .Concat(member.Attached(HololiveAttachments.Stack).Cards.Reverse())
            .Concat(member.Attached(HololiveAttachments.Cheers).Cards);
    }

    // A member on the stage, with its state there; null for any other card (an oshi has no HP, damage or attachments)
    private static CardInPlay? InPlay(CardDetail detail)
        => detail.Card is HololiveMemberCard && detail.From is IFieldSpace field
            ? field.CardsInPlay.FirstOrDefault(inPlay => ReferenceEquals(inPlay.Card, detail.Card))
            : null;

    private void Render()
    {
        foreach(var node in shown) node.QueueFree();
        shown.Clear();
        // Back to front, so the front card is drawn last
        var behind = Math.Min(MaxBehind, stack.Count - 1);
        for(int depth = behind; depth >= 0; depth--)
        {
            var card = stack[(front + depth) % stack.Count];
            var node = CardScenes.Create(card);
            node.IgnoreMouse();
            AddChild(node);
            // Listed at once, so it's sized and freed with the others whatever comes next
            shown.Add(node);
            if(node.GetNodeOrNull<Control>("Attachments") is { } cheers)
            {
                // From their bottom left corner, where the card puts them
                cheers.PivotOffset = new Vector2(0, cheers.Size.Y);
                cheers.Scale = Vector2.One * CheersScale;
            }
            if(depth > 0) node.Modulate = BehindTint;
            else if(front == 0 && root is not null && InPlay(root) is { } member && node is HololiveCardComponent face) face.ShowInPlay(StateOf(member));
        }
        if(CountLabel is { } count)
        {
            count.Visible = stack.Count > 1;
            count.Text = string.Format(CountFormat, front + 1, stack.Count);
            MoveChild(count, -1);
        }
        Layout();
    }

    private static MemberState StateOf(CardInPlay member) => new(
        member.Attached(HololiveAttachments.Cheers).Cards,
        StatService.ValueOf(member, HololiveStats.Hp),
        StatService.ValueOf(member, HololiveStats.Damage));

    // The front card fills the part; the ones behind are offset from it, outside the part
    private void Layout()
    {
        var step = BehindOffset * CardSize;
        var behind = shown.Count - 1;
        var frontAt = Vector2.Zero;
        for(int i = 0; i < shown.Count; i++)
        {
            var depth = behind - i;
            var node = shown[i];
            // Scaled from its top left corner (the card scene turns about its centre)
            node.PivotOffset = Vector2.Zero;
            node.Scale = Vector2.One * CardScale;
            node.Rotation = 0;
            node.Position = frontAt + step * depth;
        }
    }

    private CardDetailsView? DetailsView()
    {
        for(var node = GetParent(); node is not null; node = node.GetParent())
        {
            if(node is CardDetailsView view) return view;
        }
        return null;
    }

    public override void _GuiInput(InputEvent e)
    {
        var (pressed, position) = e switch
        {
            InputEventMouseButton { ButtonIndex: MouseButton.Left } button => (button.Pressed, button.Position),
            InputEventScreenTouch touch => (touch.Pressed, touch.Position),
            _ => ((bool?)null, Vector2.Zero),
        };
        if(pressed is null) return;
        if(pressed == true)
        {
            pressedAt = position;
            return;
        }
        if(pressedAt is not { } start) return;
        pressedAt = null;
        var moved = position.X - start.X;
        if(Math.Abs(moved) < SwipeDistance || stack.Count < 2) return;
        Turn(moved < 0 ? 1 : -1);
        AcceptEvent();
    }

    // The next card (or the previous one) to the front; the details show it
    private void Turn(int by)
    {
        if(root is null) return;
        front = ((front + by) % stack.Count + stack.Count) % stack.Count;
        var detail = front == 0 ? root : new CardDetail(stack[front]);
        turning = true;
        try
        {
            if(DetailsView() is { } view) view.Show(detail);
            else Render();
        }
        finally
        {
            turning = false;
        }
    }
}
