using System;
using Godot;

/// <summary>Every Imaginary Gift's look, in one resource to edit in the inspector (GiftLooks.tres): put the gifts' art there.</summary>
[GlobalClass]
[Tool]
public partial class GiftLooks : Resource
{
    [Export] public GiftLook? ForceI { get; set; }
    [Export] public GiftLook? ForceII { get; set; }
    [Export] public GiftLook? AccelI { get; set; }
    [Export] public GiftLook? AccelII { get; set; }
    [Export] public GiftLook? ProtectI { get; set; }
    [Export] public GiftLook? ProtectII { get; set; }

    public GiftLook For(GiftKind kind) => kind switch
    {
        GiftKind.ForceI => ForceI,
        GiftKind.ForceII => ForceII,
        GiftKind.AccelI => AccelI,
        GiftKind.AccelII => AccelII,
        GiftKind.ProtectI => ProtectI,
        GiftKind.ProtectII => ProtectII,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown Imaginary Gift"),
    } ?? throw new InvalidOperationException($"{ResourcePath} has no look for {kind}");
}
