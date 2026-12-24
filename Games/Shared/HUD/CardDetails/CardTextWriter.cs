using System.Collections.Generic;
using ArC.CardGames.Skills;
using Godot;

/// <summary>
/// Writes a CardText into a RichTextLabel: words as plain text with the game's icons (ITextIcons), card names as plain text, each keyword as a link
/// (meta) the label reports with meta_clicked. <see cref="KeywordOf"/> turns the reported meta back into the keyword.
/// </summary>
public static class CardTextWriter
{
    /// <summary>Appends <paramref name="text"/> to <paramref name="label"/>, keywords linked and coloured <paramref name="keywordColor"/>, each added to <paramref name="keywords"/> (its index is its meta); <paramref name="icons"/> are <paramref name="iconHeight"/> high.</summary>
    public static void Write(RichTextLabel label, CardText text, Color keywordColor, List<Keyword> keywords, ITextIcons icons, int iconHeight)
    {
        foreach(var part in text.Parts)
        {
            switch(part)
            {
                case TextWords words:
                    WriteWords(label, words.Text, icons, iconHeight);
                    break;
                case KeywordMention { Keyword: var keyword }:
                    label.PushMeta(keywords.Count);
                    label.PushColor(keywordColor);
                    label.PushUnderline();
                    label.AddText(keyword.Name);
                    label.Pop();
                    label.Pop();
                    label.Pop();
                    keywords.Add(keyword);
                    break;
                case CardNameMention { Name: var name }:
                    label.AddText(name.Value);
                    break;
                case CardNamePartMention { Part: var namePart }:
                    label.AddText(namePart.Value);
                    break;
                default:
                    throw new System.NotSupportedException($"{part.GetType().Name} can't be written yet: add it to {nameof(CardTextWriter)}");
            }
        }
    }

    /// <summary>Appends <paramref name="text"/>, what has one of <paramref name="icons"/> as that icon, <paramref name="iconHeight"/> high.</summary>
    public static void WriteWords(RichTextLabel label, string text, ITextIcons icons, int iconHeight)
    {
        foreach(var piece in icons.Split(text))
        {
            if(piece is TextPiece.Icon { Texture: var texture }) label.AddImage(texture, height: iconHeight, inlineAlign: InlineAlignment.Center);
            else if(piece is TextPiece.Words words) label.AddText(words.Text);
        }
    }

    /// <summary>The keyword a meta_clicked reported, from the list <see cref="Write"/> filled.</summary>
    public static Keyword? KeywordOf(Variant meta, IReadOnlyList<Keyword> keywords)
        => meta.VariantType == Variant.Type.Int && (int)meta is var index && index >= 0 && index < keywords.Count ? keywords[index] : null;
}
