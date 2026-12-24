using Godot;

/// <summary>
/// One number with its picture (a power, a critical, a shield): %Icon and %Value. A would-be number
/// (<see cref="Preview"/>) shows instead of the number in <see cref="PreviewColor"/>. Laid out in StatDisplay.tscn; give
/// each instance its icon.
/// </summary>
[Tool]
public partial class StatDisplay : Control
{
    [Export] public Texture2D? Icon { get; set { field = value; Render(); } }
    /// <summary>How the number reads: {0} is the number (e.g. "{0}" or "x{0}").</summary>
    [Export] public string ValueFormat { get; set { field = value; Render(); } } = "{0}";
    [Export] public Color ValueColor { get; set { field = value; Render(); } } = Colors.White;
    /// <summary>The colour of a would-be number.</summary>
    [Export] public Color PreviewColor { get; set { field = value; Render(); } } = new(1f, 0.85f, 0.2f);

    /// <summary>Editor only: the number shown there.</summary>
    [ExportGroup("Editor preview")]
    [Export] public int SampleValue { get; set { field = value; Render(); } } = 10000;
    /// <summary>Editor only: shown as a would-be number, in <see cref="PreviewColor"/>.</summary>
    [Export] public bool SampleIsPreview { get; set { field = value; Render(); } }

    TextureRect? icon;
    Label? value;
    TextureRect IconRect => icon ??= GetNode<TextureRect>("%Icon");
    Label ValueLabel => value ??= GetNode<Label>("%Value");

    int shown;
    int? preview;

    public override void _Ready() => Render();

    public int Value
    {
        get => shown;
        set
        {
            shown = value;
            Render();
        }
    }

    /// <summary>A would-be number shown instead, in PreviewColor; null shows Value again.</summary>
    public int? Preview
    {
        get => preview;
        set
        {
            preview = value;
            Render();
        }
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        IconRect.Texture = Icon;
        IconRect.Visible = Icon is not null;
        var editor = Engine.IsEditorHint();
        ValueLabel.Text = string.Format(ValueFormat, editor ? SampleValue : preview ?? shown);
        ValueLabel.AddThemeColorOverride("font_color", (editor ? SampleIsPreview : preview is not null) ? PreviewColor : ValueColor);
    }
}
