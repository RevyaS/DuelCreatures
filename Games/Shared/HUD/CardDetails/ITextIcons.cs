using System.Collections.Generic;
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

/// <summary>No icons: the text stays as written.</summary>
public sealed class NoTextIcons : ITextIcons
{
    public static NoTextIcons Instance { get; } = new();

    public IReadOnlyList<TextPiece> Split(string text) => [ new TextPiece.Words(text) ];
}
