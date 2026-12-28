using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;

/// <summary>A view matched to a zone by name that isn't a zone view (IZoneView), so nothing would show the zone.</summary>
public sealed record NotAZoneView(string Path, string Name, Type ViewType) : BindingProblem(Path, Name)
{
    public override string Describe() => $"the {ViewType.Name} matches a zone but isn't a zone view; use a zone scene (CardSlot, CardBox, ZoneView, StackZone)";
}

/// <summary>A zone bound to two views.</summary>
public sealed record ZoneBoundTwice(string Path, string Name, Type ZoneType) : BindingProblem(Path, Name)
{
    public override string Describe() => $"the {ZoneType.Name} is already shown by another view";
}

/// <summary>
/// Matches a board scene's zone views to the game's zones by node name (plus the few bound in code), and records them in
/// <paramref name="shown"/>; each one is given to <paramref name="connect"/> as it's bound. Used through ArcDriver, whose
/// summary has the naming rules. What doesn't fit is collected, so <see cref="ThrowIfAny"/> can list every problem at once.
/// </summary>
public sealed class BoardBinder(ShownZones shown, Action<IZoneView, BoardSide> connect)
{
    readonly HashSet<Node> boundInCode = [];
    readonly BindingReport report = new();
    bool boardBound;

    /// <summary>Fails, listing every binding problem so far, when there are any.</summary>
    public void ThrowIfAny() => report.ThrowIfAny();

    /// <summary>
    /// Binds a view the naming convention can't reach (e.g. a hand placed outside its play area's scene). Call before
    /// <see cref="BindBoard"/>, which then leaves the zone and the view out.
    /// </summary>
    public void Bind<TView, TZone>(TView view, TZone zone, BoardSide side)
        where TView : Node, IZoneView, IBindable<TZone>
        where TZone : ICardSpace
    {
        if(boardBound) throw new InvalidOperationException($"Bind {view.Name} before {nameof(BindBoard)}, so the board leaves it out");
        boundInCode.Add(view);
        Register(view, zone, side, view.GetParent()?.Name ?? "", view.Name);
    }

    /// <summary>
    /// Binds one view to several zones that hold a card one at a time (e.g. each play area's resolution zone, shown by
    /// one slot on the HUD: only one player plays an ability card at a time). The view follows the zone a card arrives
    /// in. Call before <see cref="BindBoard"/>, which then leaves the zones and the view out.
    /// </summary>
    public void BindShared<TView>(TView view, IReadOnlyList<ISingleSpace> zones)
        where TView : Node, IShowsSeveralZones, IBindable<ISingleSpace>
    {
        if(boardBound) throw new InvalidOperationException($"Bind {view.Name} before {nameof(BindBoard)}, so the board leaves it out");
        if(zones.Count == 0) throw new ArgumentException($"{view.Name} needs a zone to show", nameof(zones));
        boundInCode.Add(view);
        var path = view.GetParent()?.Name ?? "";
        if(!Bindings.TryBind(view, zones[0], path, view.Name, report)) return;
        Register(view, zones[0], BoardSide.Both, path, view.Name, alreadyBound: true, shared: zones);
        foreach(var zone in zones.Skip(1))
        {
            if(shown.Shows(zone)) report.Add(new ZoneBoundTwice(path, view.Name, zone.GetType()));
            else shown.Add(zone, new(view, BoardSide.Both, zones));
        }
    }

    /// <summary>
    /// Binds the board scene <paramref name="boardScene"/> to <paramref name="board"/> by name (see the class summary).
    /// <paramref name="hidden"/> lists each play area's zones nothing shows (e.g. cards waiting to become XYZ
    /// materials); every other zone needs a view.
    /// </summary>
    public void BindBoard<TPlayArea>(Node boardScene, TwoPlayerBoard<TPlayArea> board, Func<TPlayArea, IEnumerable<ICardSpace>>? hidden = null)
        where TPlayArea : PlayAreaBase
    {
        if(boardBound) throw new InvalidOperationException($"{nameof(BindBoard)} was already called");
        boardBound = true;

        var boardPath = boardScene.Name.ToString();
        var boardNodes = UniqueNodes.Of(boardScene);
        var boundZones = new HashSet<ICardSpace>(shown.Zones, ReferenceEqualityComparer.Instance);

        // Zones both play areas share: unique nodes of the board scene itself
        var sharedZones = PropertiesOf<ICardSpace>(board).Where(zone => !boundZones.Contains(zone.Value)).ToDictionary();
        var boardViews = ZoneCandidates(boardScene);
        foreach(var (name, zone, view) in Bindings.BindByName(sharedZones, boardViews, boardPath, report))
        {
            Register(view, zone, BoardSide.Both, boardPath, name, alreadyBound: true);
            boundZones.Add(zone);
        }

        foreach(var (areaName, area) in PropertiesOf<TPlayArea>(board))
        {
            var side = area.IsSame(board.Player1Area) ? BoardSide.Player : BoardSide.Opponent;
            shown.PlaceArea(area, side);
            if(!boardNodes.TryGetValue(areaName, out var areaNode))
            {
                report.Add(new MissingView(boardPath, areaName, area.GetType()));
                continue;
            }
            if(areaNode is Control areaControl) shown.ShowArea(area, areaControl);
            // Whatever in the play area scene shows the play area itself (e.g. its life points), wherever it is
            foreach(var node in areaNode.Descendants().Prepend(areaNode).Where(node => node is not IZoneView && Shows(node, area)))
            {
                Bindings.TryBind(node, area, boardPath, $"{areaName}/{node.Name}", report);
            }

            var hiddenZones = new HashSet<ICardSpace>(hidden?.Invoke(area) ?? [], ReferenceEqualityComparer.Instance);
            var zones = area.ZonesByName
                .Where(zone => !boundZones.Contains(zone.Value) && !hiddenZones.Contains(zone.Value))
                .ToDictionary();
            var views = ZoneCandidates(areaNode);
            var areaPath = $"{boardPath}/{areaName}";
            // The core's optional zones need a view only when the game uses them: one left out fails on its first move
            foreach(var (name, zone) in zones.Where(zone => IsOptional(zone.Value) && !views.ContainsKey(zone.Key)).ToList())
            {
                zones.Remove(name);
                shown.LeaveOut(zone, $"{areaPath}/%{name}");
            }
            foreach(var (name, zone, view) in Bindings.BindByName(zones, views, areaPath, report))
            {
                Register(view, zone, side, areaPath, name, alreadyBound: true);
            }
        }
    }

    /// <summary>
    /// Binds a zone the game adds as it goes (e.g. a circle an effect gives), once the board is bound; fails at once when it can't.
    /// </summary>
    public void BindAdded<TView, TZone>(TView view, TZone zone, BoardSide side)
        where TView : Node, IZoneView, IBindable<TZone>
        where TZone : ICardSpace
    {
        if(!boardBound) throw new InvalidOperationException($"{view.Name} shows a zone added to the game: call {nameof(BindBoard)} before");
        Register(view, zone, side, view.GetParent()?.Name ?? "", view.Name);
        ThrowIfAny();
    }

    /// <summary>
    /// The zones every play area has (<see cref="PlayAreaBase"/>) that a game may never use: the resolution zone (a game
    /// whose ability cards have zones of their own) and the core's check zone (a game without top card checks, or with a
    /// check zone of its own). A board without a view for one binds without it; a card moving into or out of it fails.
    /// </summary>
    private static bool IsOptional(ICardSpace zone) => zone is ResolutionZone or CheckZone;

    /// <summary>
    /// Binds every node under <paramref name="root"/> that shows a <typeparamref name="TModel"/> (IBindable of it or
    /// of a base type), e.g. a phase indicator showing any game's session.
    /// </summary>
    public void BindAll<TModel>(Node root, TModel model) where TModel : notnull
    {
        foreach(var node in root.Descendants().Where(node => Shows(node, model)))
        {
            Bindings.TryBind(node, model, root.Name, node.Name, report);
        }
    }

    private void Register(Node view, ICardSpace zone, BoardSide side, string path, string name, bool alreadyBound = false, IReadOnlyList<ICardSpace>? shared = null)
    {
        if(view is not IZoneView zoneView)
        {
            report.Add(new NotAZoneView(path, name, view.GetType()));
            return;
        }
        if(shown.Shows(zone))
        {
            report.Add(new ZoneBoundTwice(path, name, zone.GetType()));
            return;
        }
        if(!alreadyBound && !Bindings.TryBind(view, zone, path, name, report)) return;
        shown.Add(zone, new(zoneView, side, shared));
        // The opponent's hand is hidden, the player's own isn't; a deck is hidden from both
        if(side == BoardSide.Opponent ? zone is IPrivateZone : zone is IHiddenZone) zoneView.SetHidden(true);
        connect(zoneView, side);

        // Its extensions: the nodes under it that show its zone
        foreach(var extension in view.Descendants().Where(node => node is not IZoneView && Bindings.IsBindable(node)))
        {
            Bindings.TryBind(extension, zone, $"{path}/{name}", extension.Name, report);
        }
    }

    // The unique nodes of a scene that are meant to show a zone: zone views, and nodes binding a kind of zone (which
    // are then reported, not being zone views). Others, like a label showing life points, aren't matched to zones.
    private Dictionary<string, Node> ZoneCandidates(Node scene) => UniqueNodes.BindableOf(scene)
        .Where(view => !boundInCode.Contains(view.Value) && ShowsZones(view.Value))
        .ToDictionary();

    // Whether the node binds a model of the kind of model (IBindable of its type or a base type)
    private static bool Shows(Node node, object model) => Bindings.ModelTypesOf(node.GetType()).Any(type => type.IsInstanceOfType(model));

    private static bool ShowsZones(Node node)
        => node is IZoneView || Bindings.ModelTypesOf(node.GetType()).Any(type => typeof(ICardSpace).IsAssignableFrom(type));

    // The public properties of `model` holding a T, by property name
    private static Dictionary<string, T> PropertiesOf<T>(object model) where T : class => model.GetType()
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(property => property.CanRead && property.GetIndexParameters().Length == 0 && typeof(T).IsAssignableFrom(property.PropertyType))
        .Select(property => (property.Name, Value: property.GetValue(model) as T))
        .Where(found => found.Value is not null)
        .ToDictionary(found => found.Name, found => found.Value!);
}
