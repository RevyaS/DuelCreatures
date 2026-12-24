using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;

/// <summary>A game's icons for what its skill texts write in letters (e.g. Vanguard's [ACT] and CB1).</summary>
public interface ITextIcons
{
    /// <summary><paramref name="text"/> in order, what has an icon as that icon.</summary>
    IReadOnlyList<TextPiece> Split(string text);
}

/// <summary>A piece of a skill text: words as they are, or an icon standing for them.</summary>
public abstract record TextPiece
{
    public sealed record Words(string Text) : TextPiece;
    public sealed record Icon(Texture2D Texture) : TextPiece;
}

/// <summary>Finds what a text writes for its icons.</summary>
public static class TextPieces
{
    /// <summary><paramref name="text"/> in order, each match of <paramref name="written"/> as the icons <paramref name="iconsOf"/> gives for it.</summary>
    public static IReadOnlyList<TextPiece> Split(string text, Regex written, Func<Match, IEnumerable<Texture2D>> iconsOf)
    {
        List<TextPiece> pieces = [];
        var end = 0;
        foreach(Match match in written.Matches(text))
        {
            if(match.Index > end) pieces.Add(new TextPiece.Words(text[end..match.Index]));
            end = match.Index + match.Length;
            foreach(var icon in iconsOf(match)) pieces.Add(new TextPiece.Icon(icon));
        }
        if(end < text.Length) pieces.Add(new TextPiece.Words(text[end..]));
        return pieces;
    }
}

/// <summary>No icons: the text stays as written.</summary>
public sealed class NoTextIcons : ITextIcons
{
    public static NoTextIcons Instance { get; } = new();

    public IReadOnlyList<TextPiece> Split(string text) => [ new TextPiece.Words(text) ];
}
