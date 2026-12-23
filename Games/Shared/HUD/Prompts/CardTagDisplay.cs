using System;
using Godot;

/// <summary>
/// Shows a <see cref="CardTag"/> (where a card offered to pick is, or what it's for) over the card. The root covers the
/// card at its full size (300x420, scaled with it); %Panel is the indicator, placed by its anchors.
/// </summary>
[Tool]
public partial class CardTagDisplay : Control
{
    TextureRect? icon;
    Label? text;
    PanelContainer? textPanel;
    TextureRect IconRect => icon ??= GetNode<TextureRect>("%Icon");
    Label TextLabel => text ??= GetNode<Label>("%Text");
    PanelContainer TextPanel => textPanel ??= GetNode<PanelContainer>($"%{nameof(TextPanel)}"); 

    CardTag? tag;

    public override void _Ready()
    {
        // Its own scene shows a sample in the editor
        if(!Engine.IsEditorHint() || tag is not null) Tag = tag;
    }

    /// <summary>The tag shown, or null: hidden.</summary>
    public CardTag? Tag
    {
        get => tag;
        set
        {
            if(value is { HasIcon: false, HasText: false })
            {
                throw new InvalidOperationException($"The card tag {value.ResourcePath} has neither an icon nor a text to show");
            }
            tag = value;
            Visible = value is not null;
            if(!IsNodeReady()) return;
            IconRect.Texture = value?.Icon;
            IconRect.Visible = value?.HasIcon == true;
            TextLabel.Text = value?.Text ?? string.Empty;
            TextPanel.Visible = value?.HasText == true;
        }
    }
}
