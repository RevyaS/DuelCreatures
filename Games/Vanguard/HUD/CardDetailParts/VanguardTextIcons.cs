using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;

/// <summary>
/// Vanguard's icons in skill texts: [ACT], [AUTO] and [CONT]; Counter Blast and Soul Blast (CB1, SB2); Counter Charge and
/// Soul Charge, each with its amount in a badge after it.
/// </summary>
[GlobalClass]
public partial class VanguardTextIcons : Resource, ITextIcons
{
    [Export] public Texture2D Act { get; set; } = null!;
    [Export] public Texture2D Auto { get; set; } = null!;
    [Export] public Texture2D Cont { get; set; } = null!;
    [Export] public Texture2D CounterBlast { get; set; } = null!;
    [Export] public Texture2D CounterCharge { get; set; } = null!;
    [Export] public Texture2D SoulBlast { get; set; } = null!;
    [Export] public Texture2D SoulCharge { get; set; } = null!;
    /// <summary>What the amount of a Counter Blast or Counter Charge shows in.</summary>
    [Export] public NumberBadge CounterAmount { get; set; } = null!;
    /// <summary>What the amount of a Soul Blast or Soul Charge shows in.</summary>
    [Export] public NumberBadge SoulAmount { get; set; } = null!;

    // Brackets around nothing else go with the icon ([CB1]); around more they stay ([CB1 & Retire this unit])
    [GeneratedRegex(@"\[(?<icon>ACT|AUTO|CONT)\]|\[(?<icon>CB|SB)(?<amount>\d+)\]|\b(?<icon>CB|SB)(?<amount>\d+)\b|\[(?<icon>(counter|soul) ?(blast|charge)) (?<amount>\d+)\]|\b(?<icon>(counter|soul) ?(blast|charge))\b( (?<amount>\d+)\b)?",
        RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex Written();

    public IReadOnlyList<TextPiece> Split(string text)
    {
        List<TextPiece> pieces = [];
        var end = 0;
        foreach(Match match in Written().Matches(text))
        {
            if(match.Index > end) pieces.Add(new TextPiece.Words(text[end..match.Index]));
            end = match.Index + match.Length;
            var (icon, badge) = IconOf(match.Groups["icon"].Value.Replace(" ", "").ToUpperInvariant());
            pieces.Add(new TextPiece.Icon(icon ?? throw new InvalidOperationException($"{ResourcePath} has no icon for {match.Value}")));
            if(!match.Groups["amount"].Success) continue;
            if(badge is null) throw new InvalidOperationException($"{ResourcePath} has no badge for the amount of {match.Value}");
            pieces.Add(new TextPiece.Icon(badge.Showing(int.Parse(match.Groups["amount"].Value))));
        }
        if(end < text.Length) pieces.Add(new TextPiece.Words(text[end..]));
        return pieces;
    }

    private (Texture2D? Icon, NumberBadge? Badge) IconOf(string written) => written switch
    {
        "ACT" => (Act, null),
        "AUTO" => (Auto, null),
        "CONT" => (Cont, null),
        "CB" or "COUNTERBLAST" => (CounterBlast, CounterAmount),
        "COUNTERCHARGE" => (CounterCharge, CounterAmount),
        "SB" or "SOULBLAST" => (SoulBlast, SoulAmount),
        "SOULCHARGE" => (SoulCharge, SoulAmount),
        _ => throw new InvalidOperationException($"No icon is known for {written}"),
    };
}
