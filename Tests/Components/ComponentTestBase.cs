using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

/// <summary>
/// What the component tests share: an empty <see cref="Stage"/> for each test to put its component on, the mouse, and
/// checks. The tests run in a Godot started by gdUnit4 (docs/New-Game-Board-Guide.md says how); keep the mouse off its
/// window, since they press and drag.
/// </summary>
public abstract class ComponentTestBase
{
    /// <summary>A standing card's scale in the tests, so 135 x 189.</summary>
    protected const float CardScale = 0.225f;
    protected static readonly Vector2 CardSize = SizeConstants.CardDefaultSize * CardScale;

    /// <summary>Where the test's component goes.</summary>
    protected Control Stage { get; private set; } = null!;

    [BeforeTest]
    public void SetStage()
    {
        Stage = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(Stage);
    }

    [AfterTest]
    public void ClearStage() => Stage.Free();

    #region Setting up
    /// <summary>Puts <paramref name="path"/>'s scene on the stage, <paramref name="width"/> wide (or as wide as it needs), once <paramref name="setUp"/> has set it up.</summary>
    protected async Task<T> Put<T>(string path, float width, Action<T> setUp) where T : Control
    {
        var component = GD.Load<PackedScene>(path).Instantiate<T>();
        setUp(component);
        Stage.AddChild(component);
        component.Position = new(40, 40);
        component.Size = new(width, 0);
        await LaidOut();
        return component;
    }

    /// <summary>Waits until containers have placed what's in them.</summary>
    protected async Task LaidOut()
    {
        for(int i = 0; i < 3; i++) await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    protected async Task Seconds(float seconds) => await Stage.ToSignal(Stage.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    /// <summary>Different cards without skills.</summary>
    protected static List<CardBase> NewCards(int count) => Enumerable.Range(1, count)
        .Select(i => (CardBase)new YuGiOhNormalMonsterCard(4, $"Component Test {i}", "TEST", YuGiOhAttribute.DARK, [], 1000, 1000, [ MonsterType.EFFECT ]))
        .ToList();

    /// <summary>Turns <paramref name="card"/> face down the way the core allows: by placing it so.</summary>
    protected static void FaceDown(CardBase card) => TestBoard.TurnFaceDown(card);
    #endregion

    #region On the screen
    /// <summary>The corners of a control on the screen, turned or not, in order.</summary>
    protected static Vector2[] Outline(Control control)
    {
        var transform = control.GetGlobalTransform();
        return [ transform * Vector2.Zero, transform * new Vector2(control.Size.X, 0), transform * control.Size, transform * new Vector2(0, control.Size.Y) ];
    }

    /// <summary>Checks that at least <paramref name="gap"/> pixels are between the two, however they're turned.</summary>
    protected static void Apart(Control one, Control other, float gap)
    {
        var around = Geometry2D.OffsetPolygon(Outline(one), gap)[0];
        Check(Geometry2D.IntersectPolygons(around, Outline(other)).Count == 0, $"{one.GetPath()} is less than {gap} from {other.GetPath()}");
    }
    #endregion

    #region Mouse
    /// <summary>Presses and lets go at <paramref name="at"/>, held for <paramref name="heldFor"/> seconds.</summary>
    protected async Task Tap(Vector2 at, float heldFor = 0)
    {
        Button(at, pressed: true);
        if(heldFor > 0) await Seconds(heldFor);
        Button(at, pressed: false);
        await LaidOut();
    }

    // Two moves: the first starts the drag, the second is a move of it
    protected Task Drag(Vector2 from, Vector2 to) => DragAlong(from, from.Lerp(to, 0.5f), to);

    /// <summary>Presses at the first point, moves to each of the others, and lets go at the last.</summary>
    protected async Task DragAlong(params Vector2[] points)
    {
        await DragOver(points);
        await LetGo(points[^1]);
    }

    /// <summary>Presses at the first point and moves to each of the others, without letting go (<see cref="DragOn"/>, <see cref="LetGo"/>).</summary>
    protected Task DragOver(params Vector2[] points)
    {
        Button(points[0], pressed: true);
        return DragOn(points);
    }

    /// <summary>Goes on with a drag that's at the first point, over each of the others.</summary>
    protected async Task DragOn(params Vector2[] points)
    {
        for(int i = 1; i < points.Length; i++)
        {
            Send(new InputEventMouseMotion { Position = points[i], GlobalPosition = points[i], Relative = points[i] - points[i - 1], ButtonMask = MouseButtonMask.Left });
        }
        await LaidOut();
    }

    protected async Task LetGo(Vector2 at)
    {
        Button(at, pressed: false);
        await LaidOut();
    }

    private void Button(Vector2 at, bool pressed) => Send(new InputEventMouseButton
    {
        ButtonIndex = MouseButton.Left, Pressed = pressed, Position = at, GlobalPosition = at,
        ButtonMask = pressed ? MouseButtonMask.Left : 0,
    });

    private void Send(InputEvent input) => Stage.GetViewport().PushInput(input, inLocalCoords: true);
    #endregion

    #region Checking
    /// <summary>The room <paramref name="node"/>'s card takes in its line.</summary>
    protected static Rect2 PlaceOf(Card node) => ((Control)node.GetParent()).GetGlobalRect();

    public static void Check(bool holds, string what)
    {
        // Only when it fails: there may be nothing to say while it holds, and gdUnit4 refuses an empty message
        if(!holds) AssertBool(holds).OverrideFailureMessage(what).IsTrue();
    }

    public static void Same<T>(T expected, T actual, string what)
        => Check(EqualityComparer<T>.Default.Equals(expected, actual), $"{what}: expected {expected}, got {actual}");

    public static void Near(float expected, float actual, string what, float within = 1.5f)
        => Check(Mathf.Abs(expected - actual) <= within, $"{what}: expected about {expected}, got {actual}");

    /// <summary>The same cards in the same order, by reference: cards are records, so equal ones may be different cards.</summary>
    public static void SameCards(IEnumerable<CardBase> expected, IEnumerable<CardBase> actual, string what)
    {
        var (wanted, found) = (expected.ToList(), actual.ToList());
        Check(wanted.Count == found.Count && wanted.Zip(found).All(pair => pair.First.IsSame(pair.Second)),
            $"{what}: expected [{Names(wanted)}], got [{Names(found)}]");
    }

    public static void Fails<TException>(Action act, string what) where TException : Exception
    {
        try
        {
            act();
        }
        catch(TException)
        {
            return;
        }
        Check(false, $"{what}: expected a {typeof(TException).Name}");
    }

    private static string Names(IEnumerable<CardBase> cards) => string.Join(", ", cards.Select(card => card.Name.ToString()));
    #endregion
}
