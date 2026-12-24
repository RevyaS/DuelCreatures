using System;
using System.Linq;
using Godot;

/// <summary>
/// A screen a question opens over the board, in the PromptLayer: swiping down on its %SwipeArea (or %ViewBoard,
/// optional) shows the board, and collapsing never answers. Opening one while another is up is a bug and fails. Its
/// subclass opens it with <see cref="UpdatePrompt"/> and closes it with <see cref="Close"/>.
/// <para>
/// Its skill banner (the ResolvingSkillDetails in its layout, if any) shows the game's <see cref="CardDetails"/> scene.
/// <see cref="CardScale"/> sizes the cards of the SelectionGrid named %Grid, %Row or %CardRow.
/// </para>
/// </summary>
[Tool]
public abstract partial class InputView : Control, ICollapsiblePrompt
{
    Node? bannerDetails;

    /// <summary>The game's card details scene (e.g. VanguardCardDetails.tscn), shown in the skill banner.</summary>
    [Export] public PackedScene? CardDetails { get; set { field = value; if(Engine.IsEditorHint()) PreviewBanner(); } }

    /// <summary>Editor only: shows the skill banner with <see cref="CardDetails"/> in it, to check the scene; never saved.</summary>
    [Export] public bool ShowSkillBanner { get; set { field = value; if(Engine.IsEditorHint()) PreviewBanner(); } }

    float cardScale;

    /// <summary>
    /// The size of the cards in the screen's list (its %Grid/%Row/%CardRow), as a ratio of the card component's own
    /// size. Until set, it reads the list's own CardScale (as set in the layout), so the inspector shows the size in use.
    /// </summary>
    [Export(PropertyHint.Range, "0.0, 2.0, 0.01, or_greater")] public float CardScale
    {
        get => cardScale > 0 || !IsInsideTree() ? cardScale : CardGrid?.CardScale ?? 0;
        set { cardScale = value; ApplyCardScales(); }
    }

    /// <summary>The screen's list of cards, which <see cref="CardScale"/> sizes; null if its layout has none.</summary>
    protected SelectionGrid? CardGrid
        => GetNodeOrNull<SelectionGrid>("%Grid") ?? GetNodeOrNull<SelectionGrid>("%Row") ?? GetNodeOrNull<SelectionGrid>("%CardRow");

    /// <summary>Gives the screen's card lists their scales; a screen with another list sets its own scale too.</summary>
    protected virtual void ApplyCardScales()
    {
        // Inside the tree, not ready: _Ready applies them, before the node counts as ready
        if(!IsInsideTree() || cardScale <= 0) return;
        if(CardGrid is { } grid) grid.CardScale = cardScale;
    }

    ResolvingSkillDetails? Banner => this.Descendants<ResolvingSkillDetails>().FirstOrDefault();

    // The details scene in the banner; in the editor an internal child, so the preview is never saved into the scene
    private void PlaceBannerDetails()
    {
        bannerDetails?.QueueFree();
        bannerDetails = null;
        if(CardDetails is null || Banner is not { } banner) return;
        var details = CardDetails.Instantiate<Control>();
        details.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        banner.AddChild(details, @internal: Engine.IsEditorHint() ? InternalMode.Front : InternalMode.Disabled);
        bannerDetails = details;
    }

    private void PreviewBanner()
    {
        if(!IsNodeReady()) return;
        PlaceBannerDetails();
        if(Banner is { } banner) banner.Visible = ShowSkillBanner && bannerDetails is not null;
    }
    static InputView? current;
    static string currentQuestion = "";

    /// <summary>The screen up now, or null.</summary>
    public static InputView? Current => current;
    public static event Action? CurrentChanged;

    PromptLayer? layer;
    Control? swipeArea;

    /// <summary>Where a swipe down collapses the layer: the screen's %SwipeArea (a part that takes presses, e.g. its top panel).</summary>
    public Control SwipeArea => swipeArea ??= GetNode<Control>("%SwipeArea");
    public bool IsShowing => Visible;

    /// <summary>Whether the PromptLayer is collapsed now (the board is being looked at).</summary>
    public bool IsCollapsed => layer?.IsCollapsed == true;

    /// <summary>The PromptLayer holding the screen, if any.</summary>
    public PromptLayer? Layer => layer;

    public override void _Ready()
    {
        ApplyCardScales();
        if(Engine.IsEditorHint())
        {
            PreviewBanner();
            return;
        }
        PlaceBannerDetails();
        if(Banner is { } banner && !banner.HasDetails)
        {
            throw new InvalidOperationException($"{GetPath()}: set {nameof(CardDetails)} to the game's card details scene, for its skill banner");
        }
        Hide();
        if(GetNodeOrNull<BaseButton>("%ViewBoard") is { } viewBoard) viewBoard.Pressed += () => layer?.Collapse();
        for(var node = GetParent(); node is not null; node = node.GetParent())
        {
            if(node is not PromptLayer found) continue;
            layer = found;
            layer.CollapsedChanged += OnCollapsedChanged;
            break;
        }
    }

    public override void _ExitTree()
    {
        if(Engine.IsEditorHint()) return;
        if(layer is not null) layer.CollapsedChanged -= OnCollapsedChanged;
        if(ReferenceEquals(current, this)) SetCurrentPrompt(null, "");
    }

    /// <summary>Shows the screen for <paramref name="question"/> (named in the error if another screen opens meanwhile).</summary>
    protected void UpdatePrompt(string question)
    {
        if(current is not null)
        {
            throw new InvalidOperationException($"{GetPath()} can't open for \"{question}\": {current.GetPath()} is still up, answering \"{currentQuestion}\"");
        }
        SetCurrentPrompt(this, question);
        Show();
        MoveToFront();
    }

    protected void Close()
    {
        if(!ReferenceEquals(current, this)) return;
        Hide();
        SetCurrentPrompt(null, "");
    }

    /// <summary>The layer collapsed (true: the board shows) or expanded again.</summary>
    public event Action<bool>? CollapsedChanged;

    private void OnCollapsedChanged(bool collapsed) => CollapsedChanged?.Invoke(collapsed);

    private static void SetCurrentPrompt(InputView? screen, string question)
    {
        current = screen;
        currentQuestion = question;
        CurrentChanged?.Invoke();
    }
}
