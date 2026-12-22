using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// A zone's view and the side of the screen it's on. <paramref name="Shared"/>: every zone the view shows, when it shows
/// several (BoardBinder.BindShared).
/// </summary>
public sealed record ShownZone(IZoneView View, BoardSide Side, IReadOnlyList<ICardSpace>? Shared = null)
{
    /// <summary>The zone the view should show now: of several, the one holding cards (an empty one when none does).</summary>
    public ICardSpace Expected => Shared?.FirstOrDefault(zone => ZoneSnapshot.Of(zone).Count > 0) ?? View.Space!;
}

/// <summary>
/// Which view shows each zone of the game, and which node and side of the screen each play area has. Filled by
/// BoardBinder, asked through ArcDriver.
/// </summary>
public sealed class ShownZones
{
    readonly Dictionary<ICardSpace, ShownZone> shown = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<PlayAreaBase, Control> areaViews = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<PlayAreaBase, BoardSide> areaSides = new(ReferenceEqualityComparer.Instance);
    // The optional zones the board doesn't show, with the node that would show them
    readonly Dictionary<ICardSpace, string> leftOut = new(ReferenceEqualityComparer.Instance);

    #region Filling (BoardBinder)
    public void Add(ICardSpace zone, ShownZone view) => shown.Add(zone, view);
    public void PlaceArea(PlayAreaBase area, BoardSide side) => areaSides[area] = side;
    public void ShowArea(PlayAreaBase area, Control view) => areaViews[area] = view;
    /// <summary><paramref name="zone"/> has no view, which is fine until the game uses it; <paramref name="node"/> would show it.</summary>
    public void LeaveOut(ICardSpace zone, string node) => leftOut[zone] = node;
    #endregion

    public IEnumerable<ICardSpace> Zones => shown.Keys;
    /// <summary>Every zone shown, by zone.</summary>
    public IReadOnlyDictionary<ICardSpace, ShownZone> ByZone => shown;
    public IEnumerable<IZoneView> Views => shown.Values.Select(entry => entry.View);
    public IReadOnlyDictionary<PlayAreaBase, Control> AreaViews => areaViews;

    public bool Shows(ICardSpace zone) => shown.ContainsKey(zone);

    /// <summary>The entry of <paramref name="zone"/>, or null when no view shows it.</summary>
    public ShownZone? Find(ICardSpace zone) => shown.GetValueOrDefault(zone);

    public IZoneView ViewOf(ICardSpace zone) => Find(zone)?.View
        ?? throw new InvalidOperationException($"No view shows this {zone.GetType().Name}");

    /// <summary>The node to add to show <paramref name="zone"/>, when it's an optional zone the board left out.</summary>
    public string? MissingNodeOf(ICardSpace zone) => leftOut.GetValueOrDefault(zone);

    /// <summary>The side of <paramref name="area"/>, or null when the board doesn't have it.</summary>
    public BoardSide? FindSideOf(PlayAreaBase area) => areaSides.TryGetValue(area, out var side) ? side : null;

    public BoardSide SideOf(PlayAreaBase area) => FindSideOf(area)
        ?? throw new InvalidOperationException($"No play area view shows this {area.GetType().Name}");

    public PlayAreaBase? AreaHolding(Node node) => areaViews.FirstOrDefault(view => view.Value.IsAncestorOf(node)).Key;
}
