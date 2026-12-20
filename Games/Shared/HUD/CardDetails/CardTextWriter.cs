using System.Collections.Generic;
using ArC.CardGames.Skills;
using Godot;

/// <summary>
/// Writes a CardText into a RichTextLabel: words and card names as plain text (brackets like [AUTO] stay text), each keyword as a link
/// (meta) the label reports with meta_clicked. <see cref="KeywordOf"/> turns the reported meta back into the keyword.
/// </summary>
public static class CardTextWriter
{
    /// <summary>Appends <paramref name="text"/> to <paramref name="label"/>, keywords linked and coloured <paramref name="keywordColor"/>, each added to <paramref name="keywords"/> (its index is its meta).</summary>
    public static void Write(RichTextLabel label, CardText text, Color keywordColor, List<Keyword> keywords)
    {
        foreach(var part in text.Parts)
        {
            switch(part)
            {
                case TextWords words:
                    label.AddText(words.Text);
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

    /// <summary>The keyword a meta_clicked reported, from the list <see cref="Write"/> filled.</summary>
    public static Keyword? KeywordOf(Variant meta, IReadOnlyList<Keyword> keywords)
        => meta.VariantType == Variant.Type.Int && (int)meta is var index && index >= 0 && index < keywords.Count ? keywords[index] : null;
}
