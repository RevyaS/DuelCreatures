using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Holds a hand (the ZoneView in it) that folds into a wide, flat fan along the edge of the screen, from the player's left: its cards
/// side by side with only their tops showing, so they can be counted and the board behind the hand can be seen and pressed. A press on the
/// board outside its cards folds it, a tap on the fan opens it again. Folded, its cards only show. With
/// <see cref="AlwaysFolded"/> it never opens, e.g. the opponent's.
/// </summary>
public partial class FoldingHand : PanelContainer
{
    /// <summary>It stays folded, and presses go through it.</summary>
    [Export] public bool AlwaysFolded { get; set { field = value; if(IsNodeReady()) Start(); } }
    /// <summary>The hand of the player across the table: the fan starts at the opposite corner, the other way around.</summary>
    [Export] public bool FarSide { get; set { field = value; Rearrange(); } }

    [ExportGroup("Fan")]
    /// <summary>A folded card's size, against its size in the open hand.</summary>
    [Export(PropertyHint.Range, "0.2, 1, 0.01")] public float FoldedScale { get; set { field = value; Rearrange(); } } = 1;
    /// <summary>How much of the middle card shows above the hand's bottom edge, as a ratio of its height; what's over the rest hides it (e.g. a status bar).</summary>
    [Export(PropertyHint.Range, "0.1, 1, 0.01")] public float Peek { get; set { field = value; Rearrange(); } } = 0.7f;
    /// <summary>From one card to the next, in card widths: 1 is side by side, less overlaps.</summary>
    [Export(PropertyHint.Range, "0.1, 1.5, 0.01")] public float Spacing { get; set { field = value; Rearrange(); } } = 0.95f;
    /// <summary>The widest the fan gets, in card widths: more cards than fit come closer together.</summary>
    [Export(PropertyHint.Range, "1, 8, 0.05")] public float MaxWidth { get; set { field = value; Rearrange(); } } = 6;
    /// <summary>How much more each card leans than one a card width to its left, in degrees: more bends the fan more.</summary>
    [Export(PropertyHint.Range, "0, 20, 0.1")] public float Lean { get; set { field = value; Rearrange(); } } = 5;
    /// <summary>The room left of the fan, in card widths.</summary>
    [Export(PropertyHint.Range, "0, 4, 0.05")] public float Margin { get; set { field = value; Rearrange(); } } = 0.25f;

    /// <summary>Seconds to fold or open.</summary>
    [ExportGroup("")]
    [Export(PropertyHint.Range, "0, 1, 0.01, or_greater")] public float FoldTime { get; set; } = 0.2f;

    public bool Folded { get; private set; }

    ZoneView hand = null!;
    // Over the fan while it can be tapped open
    Control fanPresses = null!;
    // 0 open, 1 folded
    float fold;
    Tween? folding;

    public override void _Ready()
    {
        hand = this.Descendants<ZoneView>().FirstOrDefault() ?? throw new InvalidOperationException($"{GetPath()}: put the hand (a {nameof(ZoneView)}) in it");
        // The container lays out its own children: the fan's area is placed within one of them
        var over = new Control { Name = "OverFan", MouseFilter = MouseFilterEnum.Ignore };
        AddChild(over);
        fanPresses = new Control { Name = "FanPresses", Visible = false };
        over.AddChild(fanPresses);
        var taps = new GestureDetector { Name = "Taps", ScrollsParent = false };
        fanPresses.AddChild(taps);
        taps.Tapped += Open;
        hand.ArrangeSlots(Arrange);
        Start();
    }

    private void Start()
    {
        folding?.Kill();
        if(AlwaysFolded) Folded = true;
        fold = Folded ? 1 : 0;
        TakePresses();
        Rearrange();
    }

    public void Fold() => Turn(folded: true);

    public void Open()
    {
        if(!AlwaysFolded) Turn(folded: false);
    }

    private void Turn(bool folded)
    {
        if(folded == Folded) return;
        Folded = folded;
        TakePresses();
        folding?.Kill();
        folding = CreateTween();
        folding.TweenMethod(Callable.From<float>(value =>
        {
            fold = value;
            Rearrange();
        }), fold, folded ? 1f : 0f, FoldTime).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    // Folded, the hand and its cards let every press through, but for the fan
    private void TakePresses()
    {
        hand.MouseBehaviorRecursive = Folded ? MouseBehaviorRecursiveEnum.Disabled : MouseBehaviorRecursiveEnum.Inherited;
        fanPresses.Visible = Folded && !AlwaysFolded;
        // The strip behind the open hand
        SelfModulate = Folded ? Colors.Transparent : Colors.White;
    }

    // Any press that reaches the board, whatever is there: the press still does what it does
    public override void _Input(InputEvent e)
    {
        if(Folded || !IsVisibleInTree() || !ZoneInput.IsClick(e)) return;
        var at = e is InputEventScreenTouch touch ? touch.Position : ((InputEventMouse)e).GlobalPosition;
        if(hand.CardAt(at) is not null) return;
        // Not one on a screen or details over the board
        var pressed = UnderPointer.Find(BoardMouse.Pressable(GetTree().Root), at);
        if(pressed is null || Owner is null || Owner == pressed || Owner.IsAncestorOf(pressed)) Fold();
    }

    private void Rearrange()
    {
        if(IsNodeReady()) hand.Rearrange();
    }

    // From where the open hand has each card toward its place in the fan
    private void Arrange(IReadOnlyList<CardContainer> slots)
    {
        if(slots.Count == 0)
        {
            fanPresses.Size = Vector2.Zero;
            return;
        }
        var room = ((Control)slots[0].GetParent()).Size;
        var card = slots[0].Size * FoldedScale;
        var step = slots.Count == 1 ? 0 : card.X * Mathf.Min(Spacing, (MaxWidth - 1) / (slots.Count - 1));
        var center = new Vector2(card.X * (Margin + 0.5f) + step * (slots.Count - 1) / 2, room.Y + card.Y * (0.5f - Peek));
        for(int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            var along = step * (i - (slots.Count - 1) / 2f);
            var angle = Mathf.DegToRad(Lean) * along / card.X;
            // Along a circle on which the lean grows with the way along it; flat without a lean
            var middle = center + (Mathf.IsZeroApprox(angle) ? new(along, 0) : along / angle * new Vector2(Mathf.Sin(angle), 1 - Mathf.Cos(angle)));
            if(FarSide)
            {
                middle = room - middle;
                angle += Mathf.Pi;
            }
            slot.PivotOffset = slot.Size / 2;
            slot.Position = slot.Position.Lerp(middle - slot.Size / 2, fold);
            slot.Rotation = angle * fold;
            slot.Scale = Vector2.One * Mathf.Lerp(1, FoldedScale, fold);
        }
        CoverFan(slots);
    }

    private void CoverFan(IReadOnlyList<CardContainer> slots)
    {
        var toOver = ((Control)fanPresses.GetParent()).GetGlobalTransform().AffineInverse();
        Rect2? around = null;
        foreach(var slot in slots)
        {
            var place = toOver * slot.GetGlobalTransform() * new Rect2(Vector2.Zero, slot.Size);
            around = around?.Merge(place) ?? place;
        }
        fanPresses.Position = around!.Value.Position;
        fanPresses.Size = around.Value.Size;
    }
}
