using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>Everything Hololive's strategies and prompts work with: what every game has (GameInput) and Hololive's own screens.</summary>
public sealed class HololiveInput : GameInput<HololiveInputProvider, HololiveGameSession, HololivePlayArea, HololiveBoardView>
{
    /// <summary>A question about cards answered by its buttons (the provider's %CardPrompt), e.g. "Redraw your hand?".</summary>
    public CardPromptScreen CardPrompt { get; }

    /// <summary>The location tags on cards offered to pick.</summary>
    public HololiveCardTags CardTags { get; }

    /// <summary>The tag of the place holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card) => CardTags.For(card, PlayArea) ?? CardTags.For(card, OpponentPlayArea);

    /// <summary>Whether <paramref name="card"/> is a member on the stage, either player's.</summary>
    public bool OnStage(CardBase card) => Refs.Has(PlayArea.MembersOnStage, card) || Refs.Has(OpponentPlayArea.MembersOnStage, card);

    public HololiveInput(HololiveInputProvider player, HololiveCardTags cardTags) : base(player)
    {
        CardTags = cardTags;
        CardPrompt = player.GetNode<CardPromptScreen>($"%{nameof(CardPrompt)}");
        CardPrompt.CardPressed += card => ShowDetails(new CardDetail(card));
    }
}
