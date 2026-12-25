using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>Everything Hololive's strategies and prompts work with: what every game has (GameInput) and Hololive's own screens.</summary>
public sealed class HololiveInput : GameInput<HololiveInputProvider, HololiveGameSession, HololivePlayArea, HololiveBoardView>
{
    /// <summary>A question about cards answered by its buttons (the provider's %CardPrompt), e.g. whether to redraw the hand.</summary>
    public CardPromptView CardPrompt { get; }

    public HololiveCardTags CardTags { get; }

    /// <summary>The tag of the place holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card) => CardTags.For(card, PlayArea) ?? CardTags.For(card, OpponentPlayArea);

    public bool OnStage(CardBase card) => PlayArea.MembersOnStage.ContainsSame(card) || OpponentPlayArea.MembersOnStage.ContainsSame(card);

    public HololiveInput(HololiveInputProvider player, HololiveCardTags cardTags) : base(player)
    {
        CardTags = cardTags;
        CardPrompt = player.GetNode<CardPromptView>($"%{nameof(CardPrompt)}");
    }
}
