using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// How YuGiOh's activations and Xyz Summons look, with <see cref="YuGiOhPresentation"/>'s poses and timings. It only plays
/// them on the zones and cards it's given; <see cref="YuGiOhActivations"/> says when, from the game's events, and the
/// animation sandbox plays them without a game.
/// </summary>
public sealed class YuGiOhEffects(YuGiOhPresentation look, Presenter presenter)
{
    // Xyz materials still shown where they were, until their monster gathers them
    readonly Dictionary<CardBase, Card> shownMaterials = new(ReferenceEqualityComparer.Instance);

    // Where to animate for `context`'s side; null when it doesn't animate
    private CardFlightLayer? FlightsFor(PresentationContext context) => Presenter.Animates(context.Side) ? presenter.Flights : null;

    /// <summary>A card activated where it is: it rises with the activation sound and goes back down.</summary>
    public async Task Rise(CardBase card, IZoneView view, PresentationContext context)
    {
        if(FlightsFor(context) is not { } flights) return;

        var node = view.FindCardNode(card);
        var rest = node?.GetGlobalTransform() ?? view.GetCardTransform(card);
        using var standIn = new StandIn(flights, card, rest, true, view.Sleeve, node);

        context.PlaySfx(YuGiOhSfx.Activation);
        await flights.PlayPoses(standIn.Copy, () => rest, look.Rise);
    }

    /// <summary>
    /// A card activated from the hand: out of it to <paramref name="center"/> (global), turning face up; it rises and stays up
    /// until the card moves on or is let go (<see cref="CardSightings.Unpark"/>).
    /// </summary>
    public async Task RevealFromHand(CardBase card, IZoneView hand, Vector2 center, PresentationContext context)
    {
        if(FlightsFor(context) is not { } flights) return;

        var node = hand.FindCardNode(card);
        var from = node?.GetGlobalTransform() ?? hand.GetCardTransform(card);
        var startsFaceUp = node?.IsFront ?? false;
        var scale = look.RevealScale;
        var shownAt = new Transform2D(0, new Vector2(scale, scale), 0, center - SizeConstants.CardDefaultSize * scale / 2);
        // It stays up after this, until the card moves on: taken down here only when showing it fails
        var standIn = new StandIn(flights, card, from, startsFaceUp, hand.Sleeve, node);
        try
        {
            await flights.Travel(standIn.Copy, from, () => shownAt, look.RevealFromHand, Revealing(standIn.Copy, !startsFaceUp));
            context.PlaySfx(YuGiOhSfx.Activation);
            await flights.PlayPoses(standIn.Copy, () => shownAt, look.RiseFromHand);
            presenter.Sightings.Park(card, CardFlightLayer.Posed(shownAt, look.RiseFromHand.End), standIn.Dispose);
        }
        catch
        {
            standIn.Dispose();
            throw;
        }
    }

    /// <summary>A spell from the hand (<see cref="YuGiOhMoves.PlayFromHand"/>): over its zone face up, rises there, goes down onto it.</summary>
    public async Task PlayFromHand(CardFlight flight)
    {
        var flips = !flight.StartsFaceUp;
        if(flips) flight.Copy.IsFront = false;
        await flight.Layer.Travel(flight.Copy, flight.From, flight.To, flight.Timing, Revealing(flight.Copy, flips));
        flight.Context.PlaySfx(YuGiOhSfx.Activation);
        await flight.Layer.PlayPoses(flight.Copy, flight.To, look.Rise);
    }

    // Turning over on the way when `flips` (narrowing to its edge, then showing its face)
    private static Func<float, CardPose>? Revealing(Card copy, bool flips) => !flips ? null : weight =>
    {
        if(weight >= 0.5f && GodotObject.IsInstanceValid(copy)) copy.IsFront = true;
        return CardPose.Rest with { Width = Mathf.Abs(Mathf.Cos(Mathf.Pi * weight)) };
    };

    /// <summary>A negated activation or effect: <paramref name="node"/> (where the card is shown, if anywhere) greys out with the negation sound, then back.</summary>
    public async Task Negate(Card? node, PresentationContext context)
    {
        context.PlaySfx(YuGiOhSfx.Negated);
        if(node is null || FlightsFor(context) is not { } flights) return;

        await flights.Animate(look.NegatedGreyOut, weight => Tint(node, Colors.White.Lerp(look.NegatedColor, weight)));
        await flights.Wait(look.NegatedHold);
        await flights.Animate(look.NegatedFade, weight => Tint(node, look.NegatedColor.Lerp(Colors.White, weight)));
    }

    private static void Tint(Card node, Color color)
    {
        // Its whole face, keeping whether it's shown (a node hidden for an animation stays hidden)
        if(GodotObject.IsInstanceValid(node)) node.Modulate = color with { A = node.Modulate.A };
    }

    /// <summary>An Xyz material about to leave <paramref name="zone"/>: still shown there until its monster gathers it (<see cref="XyzSummon"/>).</summary>
    public void KeepShowing(CardBase material, IZoneView zone, PresentationContext context)
    {
        if(FlightsFor(context) is not { } flights) return;
        var node = zone.FindCardNode(material);
        var at = node?.GetGlobalTransform() ?? presenter.Sightings.LastTransform(material) ?? zone.GetCardTransform(material);
        shownMaterials[material] = flights.CreateCopy(material, at, node?.IsFront ?? true, zone.Sleeve);
    }

    /// <summary>
    /// An Xyz monster (<see cref="YuGiOhMoves.XyzSummon"/>) up above its zone; <paramref name="materials"/> rise to it and go
    /// under it (one may already be on its zone, so they meet it up there, where each one's move shows), then it lands with them.
    /// </summary>
    public async Task XyzSummon(CardFlight flight, IReadOnlyList<CardBase> materials)
    {
        var waiting = new CardPose(Lift: new(0, -look.XyzHoverHeight), Scale: look.XyzHoverScale);
        Transform2D Above() => CardFlightLayer.Posed(flight.To(), waiting);

        await flight.Layer.Travel(flight.Copy, flight.From, Above, flight.Timing);
        // Under the monster: drawn after it would be on top
        foreach(var material in materials)
        {
            if(shownMaterials.TryGetValue(material, out var shown)) shown.GetParent().MoveChild(shown, flight.Copy.GetIndex());
        }
        var gathered = materials.Where(shownMaterials.ContainsKey).Select(material => shownMaterials[material]).ToList();
        foreach(var material in materials) shownMaterials.Remove(material);
        try
        {
            if(gathered.Count > 0) flight.Context.PlaySfx(YuGiOhSfx.Materials);
            await Task.WhenAll(gathered.Select(copy => flight.Layer.Travel(copy, copy.GetGlobalTransform(), Above, look.XyzGather)));

            // Down together: the materials follow the monster to its zone, then go
            await Task.WhenAll(gathered.Select(copy => flight.Layer.Travel(copy, Above(), flight.To, look.XyzLand))
                .Append(flight.Layer.Travel(flight.Copy, Above(), flight.To, look.XyzLand)));
        }
        finally
        {
            foreach(var copy in gathered) copy.QueueFree();
        }
    }

    /// <summary>Takes away <paramref name="material"/>, if it's still shown (<see cref="KeepShowing"/>).</summary>
    public void DropMaterial(CardBase material)
    {
        if(shownMaterials.Remove(material, out var copy) && GodotObject.IsInstanceValid(copy)) copy.QueueFree();
    }

    /// <summary>Takes away every material still shown (<see cref="KeepShowing"/>), returning them.</summary>
    public IReadOnlyList<CardBase> DropMaterials()
    {
        var left = shownMaterials.Keys.ToList();
        foreach(var copy in shownMaterials.Values.Where(GodotObject.IsInstanceValid)) copy.QueueFree();
        shownMaterials.Clear();
        return left;
    }
}
