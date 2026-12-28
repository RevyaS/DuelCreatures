using System;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// One answer of a <see cref="CardChoicePanel"/>: the card as it would be once answered (%Card, a TappableCard with room to
/// lie sideways, so an upright and a sideways card line up) over its %Label. It's as wide as the card's room, so the
/// panel's CardScale alone sets every option's size. A tap anywhere on it is <see cref="Pressed"/>.
/// </summary>
[Tool]
public partial class CardChoiceOption : Control, IChoiceOption
{
    /// <summary>The card's size, as a ratio of the card component's own size (CardChoicePanel sets it for its options).</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = 0.35f;

    /// <summary>The label's font size.</summary>
    [Export(PropertyHint.Range, "8, 100, 1, or_greater")]
    public int LabelSize { get; set { field = value; Render(); } } = 32;
    [Export] public Color LabelColor { get; set { field = value; Render(); } } = Colors.White;

    /// <summary>Editor only: the answer shown.</summary>
    [ExportGroup("Editor preview")]
    [Export] public string PreviewLabel { get; set { field = value; Render(); } } = "Defense Position";
    [Export] public bool PreviewFaceUp { get; set { field = value; Render(); } } = true;
    [Export] public bool PreviewSideways { get; set { field = value; Render(); } } = true;

    // The answer it shows, once given one
    string text = "";
    bool faceUp = true, sideways;

    public event Action? Pressed;

    public override void _Ready()
    {
        Render();
        // The whole option is pressed, its label too, so the card only shows (TakesPresses is off in the scene)
        if(!Engine.IsEditorHint()) GetNode<GestureDetector>("%Gestures").Tapped += () => Pressed?.Invoke();
    }

    /// <summary>Shows <paramref name="card"/> as <paramref name="look"/> says, its back in <paramref name="sleeve"/>.</summary>
    public void Show<T>(CardBase card, CardChoice<T> look, SleeveInfo? sleeve)
    {
        (text, faceUp, sideways) = (look.Label, look.FaceUp, look.Sideways);
        var view = GetNode<TappableCard>("%Card");
        view.Sleeve = sleeve;
        view.Show(card);
        Render();
    }

    /// <summary>In the editor: shows <paramref name="label"/> with the card lying sideways or not (CardChoicePanel's preview).</summary>
    public void Preview(string label, bool lying)
    {
        PreviewLabel = label;
        PreviewSideways = lying;
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        var editor = Engine.IsEditorHint();
        var view = GetNode<TappableCard>("%Card");
        view.CardScale = CardScale;
        view.FaceUp = editor ? PreviewFaceUp : faceUp;
        view.Sideways = editor ? PreviewSideways : sideways;
        // Every option as wide as its card's room, whatever its label says (the label wraps), so the choices line up
        CustomMinimumSize = new Vector2(view.CustomMinimumSize.X, 0);

        var label = GetNode<Label>("%Label");
        label.Text = editor ? PreviewLabel : text;
        label.AddThemeFontSizeOverride("font_size", LabelSize);
        label.AddThemeColorOverride("font_color", LabelColor);
    }
}
