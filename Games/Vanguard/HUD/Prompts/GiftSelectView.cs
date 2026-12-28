using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Picking which Imaginary Gift to get, on the panel a YuGiOh battle position is picked on (%Choice): each kind's picture and name
/// (an <see cref="OptionScene"/>). A tap answers; it can't be declined.
/// </summary>
public partial class GiftSelectView : Control
{
    [Export] public PackedScene OptionScene { get; set; } = null!;
    [Export] public GiftLooks Looks { get; set; } = null!;

    /// <summary>The one of <paramref name="kinds"/> picked.</summary>
    public async Task<GiftKind> ChooseKind(string prompt, IReadOnlyList<GiftKind> kinds)
    {
        if(kinds.Count == 0) throw new ArgumentException($"{GetPath()}: no gift to pick for \"{prompt}\"", nameof(kinds));
        var options = kinds.Select(kind =>
        {
            var option = OptionScene.Instantiate<GiftOption>();
            option.Look = Looks.For(kind);
            return option;
        }).ToList();
        var picked = await GetNode<CardChoicePanel>("%Choice").ChooseOption(prompt, options, cancellable: false);
        return kinds[picked!.Value];
    }
}
