using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

/// <summary>
/// Vanguard's icons in skill texts: the tags every game shares (<see cref="Tags"/>), its own Counter Blast and Soul Blast
/// (CB1, SB2), Counter Charge and Soul Charge, each with its amount in a badge after it, and the circles (VC, RC, GC).
/// </summary>
[GlobalClass]
public partial class VanguardTextIcons : Resource, ITextIcons
{
    /// <summary>The tags every game shares (SkillTags.tres).</summary>
    [Export] public SkillTags Tags { get; set; } = null!;
    [Export] public Texture2D CounterBlast { get; set; } = null!;
    [Export] public Texture2D CounterCharge { get; set; } = null!;
    [Export] public Texture2D SoulBlast { get; set; } = null!;
    [Export] public Texture2D SoulCharge { get; set; } = null!;
    /// <summary>The vanguard circle (VC).</summary>
    [Export] public Texture2D VanguardCircle { get; set; } = null!;
    /// <summary>A rear-guard circle (RC).</summary>
    [Export] public Texture2D RearGuardCircle { get; set; } = null!;
    /// <summary>The guardian circle (GC).</summary>
    [Export] public Texture2D GuardianCircle { get; set; } = null!;
    /// <summary>What the amount of a Counter Blast or Counter Charge shows in.</summary>
    [Export] public NumberBadge CounterAmount { get; set; } = null!;
    /// <summary>What the amount of a Soul Blast or Soul Charge shows in.</summary>
    [Export] public NumberBadge SoulAmount { get; set; } = null!;

    // Brackets around nothing else go with the icon ([CB1]); around more they stay ([CB1 & Retire this unit])
    [GeneratedRegex(@"\[(?<icon>CB|SB)(?<amount>\d+)\]|\b(?<icon>CB|SB)(?<amount>\d+)\b|\[(?<icon>(counter|soul) ?(blast|charge)) (?<amount>\d+)\]|\b(?<icon>(counter|soul) ?(blast|charge))\b( (?<amount>\d+)\b)?",
        RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex Written();

    // Several circles ([VC/RC]) are an icon each, side by side
    [GeneratedRegex(@"\[(?<circle>VC|RC|GC)(/(?<circle>VC|RC|GC))*\]|\((?<circle>VC|RC|GC)\)|\b(?<circle>VC|RC|GC)\b", RegexOptions.ExplicitCapture)]
    private static partial Regex WrittenCircles();

    public IReadOnlyList<TextPiece> Split(string text)
    {
        if(Tags is null) throw new InvalidOperationException($"{ResourcePath}: set {nameof(Tags)} (SkillTags.tres)");
        return [ .. TextPieces.Split(text, Written(), IconsOf)
            .SelectMany(piece => InWords(piece, words => TextPieces.Split(words, WrittenCircles(), CirclesOf)))
            .SelectMany(piece => InWords(piece, Tags.Split)) ];
    }

    private static IReadOnlyList<TextPiece> InWords(TextPiece piece, Func<string, IReadOnlyList<TextPiece>> split)
        => piece is TextPiece.Words words ? split(words.Text) : [ piece ];

    private IEnumerable<Texture2D> CirclesOf(Match match)
        => match.Groups["circle"].Captures.Select(circle => CircleOf(circle.Value) ?? throw new InvalidOperationException($"{ResourcePath} has no icon for {circle.Value}"));

    private Texture2D? CircleOf(string written) => written switch
    {
        "VC" => VanguardCircle,
        "RC" => RearGuardCircle,
        "GC" => GuardianCircle,
        _ => throw new InvalidOperationException($"No circle is known for {written}"),
    };

    private IEnumerable<Texture2D> IconsOf(Match match)
    {
        var (icon, badge) = IconOf(match.Groups["icon"].Value.Replace(" ", "").ToUpperInvariant());
        yield return icon ?? throw new InvalidOperationException($"{ResourcePath} has no icon for {match.Value}");
        if(!match.Groups["amount"].Success) yield break;
        if(badge is null) throw new InvalidOperationException($"{ResourcePath} has no badge for the amount of {match.Value}");
        yield return badge.Showing(int.Parse(match.Groups["amount"].Value));
    }

    private (Texture2D? Icon, NumberBadge? Badge) IconOf(string written) => written switch
    {
        "CB" or "COUNTERBLAST" => (CounterBlast, CounterAmount),
        "COUNTERCHARGE" => (CounterCharge, CounterAmount),
        "SB" or "SOULBLAST" => (SoulBlast, SoulAmount),
        "SOULCHARGE" => (SoulCharge, SoulAmount),
        _ => throw new InvalidOperationException($"No icon is known for {written}"),
    };
}
