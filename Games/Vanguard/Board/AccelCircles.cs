using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// The room for the rear-guard circles Accel gifts add in front of a play area's front row: its <c>Left</c> and <c>Right</c> hold the
/// circles, hidden until each is given one. They fill from the outside in, left and right in turn.
/// </summary>
public partial class AccelCircles : Control
{
    /// <summary>Seconds a new circle takes to appear.</summary>
    [Export(PropertyHint.Range, "0, 2, 0.05")] public float AppearTime { get; set; } = 0.35f;

    IReadOnlyList<CardSlot> Slots
    {
        get
        {
            var (left, right) = (GetNode("Left").GetChildren<CardSlot>(), GetNode("Right").GetChildren<CardSlot>().AsEnumerable().Reverse());
            return left.Zip(right).SelectMany(pair => new[] { pair.First, pair.Second }).ToList();
        }
    }

    /// <summary>The slot for the next circle; fails when every one shows a circle already.</summary>
    public CardSlot Next() => Slots.FirstOrDefault(slot => slot.Space is null)
        ?? throw new InvalidOperationException($"{GetPath()} has room for {Slots.Count} Accel circles and the game added another: it isn't shown, and can't be used");

    /// <summary>Shows <paramref name="slot"/>, bound to its circle.</summary>
    public async Task Appear(CardSlot slot, bool animate)
    {
        slot.Show();
        if(!animate || AppearTime <= 0) return;
        slot.Modulate = Colors.Transparent;
        var appearing = slot.CreateTween();
        appearing.TweenProperty(slot, "modulate", Colors.White, AppearTime);
        await ToSignal(appearing, Tween.SignalName.Finished);
    }
}
