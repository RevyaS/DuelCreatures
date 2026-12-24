using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;

/// <summary>
/// The tags any game's skill texts share, as icons (SkillTags.tres): the kind of skill ([ACT], [AUTO], [CONT], [QUICK]) and how often
/// it can be used. [1/turn] and [1/Chain] are each copy's own; [1/turn by name] is shared by every copy of the card;
/// [1 Effect/turn by name] is one of the card's effects, for every copy. A game with icons of its own holds these beside them.
/// </summary>
[GlobalClass]
public partial class SkillTags : Resource, ITextIcons
{
    [Export] public Texture2D Act { get; set; } = null!;
    [Export] public Texture2D Auto { get; set; } = null!;
    [Export] public Texture2D Cont { get; set; } = null!;
    [Export] public Texture2D Quick { get; set; } = null!;
    [Export] public Texture2D OncePerTurn { get; set; } = null!;
    [Export] public Texture2D OncePerTurnByName { get; set; } = null!;
    [Export] public Texture2D OneEffectPerTurnByName { get; set; } = null!;
    [Export] public Texture2D OncePerChain { get; set; } = null!;

    [GeneratedRegex(@"\[(?<tag>ACT|AUTO|CONT|QUICK( effect)?|1/turn|1/chain|1/turn by (card )?name|1 effect/turn by name)\]", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex Written();

    public IReadOnlyList<TextPiece> Split(string text) => TextPieces.Split(text, Written(), match =>
        [ IconOf(match.Groups["tag"].Value.ToUpperInvariant()) ?? throw new InvalidOperationException($"{ResourcePath} has no icon for {match.Value}") ]);

    private Texture2D? IconOf(string tag) => tag switch
    {
        "ACT" => Act,
        "AUTO" => Auto,
        "CONT" => Cont,
        "QUICK" or "QUICK EFFECT" => Quick,
        "1/TURN" => OncePerTurn,
        "1/TURN BY NAME" or "1/TURN BY CARD NAME" => OncePerTurnByName,
        "1 EFFECT/TURN BY NAME" => OneEffectPerTurnByName,
        "1/CHAIN" => OncePerChain,
        _ => throw new InvalidOperationException($"No icon is known for [{tag}]"),
    };
}
