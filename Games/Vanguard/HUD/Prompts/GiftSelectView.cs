using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Picking which Imaginary Gift to get: each kind's picture and what it does (an <see cref="OptionScene"/> in %Options). A tap picks one,
/// a tap on another moves the pick, OK answers; it can't be declined.
/// </summary>
[Tool]
public partial class GiftSelectView : InputView
{
    [Export] public PackedScene OptionScene { get; set; } = null!;
    [Export] public GiftLooks Looks { get; set; } = null!;

    /// <summary>The one of <paramref name="kinds"/> picked.</summary>
    public async Task<GiftKind> ChooseKind(string prompt, IReadOnlyList<GiftKind> kinds)
    {
        if(kinds.Count == 0) throw new ArgumentException($"{GetPath()}: no gift to pick for \"{prompt}\"", nameof(kinds));
        var (header, buttons, list) = (GetNode<PromptHeader>("%Header"), GetNode<PromptButtons>("%Buttons"), GetNode("%Options"));
        UpdatePrompt(prompt);
        Dictionary<GiftKind, GiftOption> options = [];
        GiftKind? picked = null;
        try
        {
            header.Hint = prompt;
            header.HideCount();
            buttons.ShowsOk = true;
            buttons.CanCancel = false;
            buttons.CanConfirm = false;
            foreach(var kind in kinds)
            {
                var option = OptionScene.Instantiate<GiftOption>();
                option.Look = Looks.For(kind);
                option.Pressed += () =>
                {
                    picked = kind;
                    foreach(var (other, shown) in options) shown.Picked = other == kind;
                    buttons.CanConfirm = true;
                };
                options[kind] = option;
                list.AddChild(option);
            }
            while(true)
            {
                if(await buttons.NextPress() == PromptButton.Ok && picked is { } answer) return answer;
            }
        }
        finally
        {
            foreach(var option in options.Values) option.QueueFree();
            Close();
        }
    }
}
