using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Holds a hand (the ZoneView in it) that folds into a fan in the corner that shows the tops of its cards, so they can be counted and the board under the hand can be seen and pressed: a press on the
/// board outside its cards folds it, a tap on the fan opens it again. Folded, its cards only show. With
/// <see cref="AlwaysFolded"/> it never opens, e.g. the opponent's.
/// </summary>
public partial class FoldingHand : PanelContainer
{
    /// <summary>It stays folded, and presses go through it.</summary>
    [Export] public bool AlwaysFolded { get; set { field = value; if(IsNodeReady()) Start(); } }
    /// <summary>The hand of the player across the table: the fan is in the opposite corner, the other way around.</summary>
    [Export] public bool FarSide { get; set { field = value; Rearrange(); } }

    [ExportGroup("Fan")]
    /// <summary>A folded card's size, against its size in the open hand.</summary>
    [Export(PropertyHint.Range, "0.2, 1, 0.01")] public float FoldedScale { get; set { field = value; Rearrange(); } } = 1;
    /// <summary>What the cards turn around, right of and above the hand's bottom left corner, in folded cards; below it (negative), only their tops show.</summary>
    [Export] public Vector2 FanOrigin { get; set { field = value; Rearrange(); } } = new(1, -0.35f);
    /// <summary>How far the middle of a card is from that, in folded card heights.</summary>
    [Export(PropertyHint.Range, "0, 3, 0.01")] public float FanRadius { get; set { field = value; Rearrange(); } } = 0.85f;
    /// <summary>The first and the last card's lean to the right, in degrees; fewer cards stay in the middle.</summary>
    [Export] public Vector2 FanAngles { get; set { field = value; Rearrange(); } } = new(-25, 60);
    /// <summary>The most degrees between two cards.</summary>
    [Export(PropertyHint.Range, "1, 45, 0.5")] public float FanStep { get; set { field = value; Rearrange(); } } = 10;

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
        var origin = new Vector2(FanOrigin.X * card.X, room.Y - FanOrigin.Y * card.Y);
        var step = slots.Count == 1 ? 0 : Mathf.Min(FanStep, (FanAngles.Y - FanAngles.X) / (slots.Count - 1));
        var first = (FanAngles.X + FanAngles.Y - step * (slots.Count - 1)) / 2;
        for(int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            var angle = Mathf.DegToRad(first + step * i);
            var middle = origin + Vector2.Up.Rotated(angle) * FanRadius * card.Y;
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
