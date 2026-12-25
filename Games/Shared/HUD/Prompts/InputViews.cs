using System;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// The input views in every game's PromptLayer, by unique name: %FieldSelect (on the enlarged field), %CardSelect
/// (cards from anywhere else), %SwipeUp (one skill or option), %CardPrompt (Yes or No about cards), and %CardArrange (putting cards in order), optional.
/// Beside them, %CardBubble (what a card on the board can do, pointing at it), optional too.
/// </summary>
public sealed record InputViews(FieldSelectView FieldSelect, CardSelectView CardSelect, SwipeUpPicker SwipeUp, CardPromptView CardPrompt, CardArrangeView? CardArrange, CardBubble? CardBubble)
{
    /// <summary>The screens under <paramref name="owner"/>, a tapped card's details going to <paramref name="showDetails"/>.</summary>
    public static InputViews Find(Node owner, Action<CardDetail> showDetails)
    {
        var screens = new InputViews(
            owner.GetNode<FieldSelectView>($"%{nameof(FieldSelect)}"),
            owner.GetNode<CardSelectView>($"%{nameof(CardSelect)}"),
            owner.GetNode<SwipeUpPicker>($"%{nameof(SwipeUp)}"),
            owner.GetNode<CardPromptView>($"%{nameof(CardPrompt)}"),
            owner.GetNodeOrNull<CardArrangeView>($"%{nameof(CardArrange)}"),
            owner.GetNodeOrNull<CardBubble>($"%{nameof(CardBubble)}"));
        screens.FieldSelect.CardPressed += card => showDetails(new CardDetail(card));
        screens.CardSelect.CardPressed += card => showDetails(new CardDetail(card));
        screens.CardPrompt.CardPressed += card => showDetails(new CardDetail(card));
        if(screens.CardArrange is { } arrange) arrange.CardPressed += card => showDetails(new CardDetail(card));
        return screens;
    }

    /// <summary>Gives the field selection screen the board it enlarges (once the game is shown).</summary>
    public void Attach(InputBoard input, ArcDriver driver, Control boardRoot)
    {
        FieldSelect.Attach(input, driver, boardRoot);
    }

    /// <summary>Makes every ResolvingSkillDetails under <paramref name="owner"/> (the pinned one, the screens' banners) show <paramref name="skills"/>.</summary>
    public static void FollowSkills(Node owner, ResolvingSkills skills)
    {
        foreach(var resolving in owner.Descendants<ResolvingSkillDetails>()) resolving.Follow(skills);
    }
}
