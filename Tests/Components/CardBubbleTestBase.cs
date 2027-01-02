using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using Godot;

/// <summary>What the tests of the games' bubbles share: a bubble opened for a card, offering what a gate does.</summary>
public abstract partial class CardBubbleTestBase : ComponentTestBase
{
    protected static readonly Rect2 Screen = new(0, 0, 1080, 2160);

    // Offers the commands it's given, and tells which was pressed
    protected sealed partial class Gate : Control, IProvide<IActivationGate>, IActivationGate
    {
        public IReadOnlyList<CardCommand> Offered { get; init; } = [];
        public CardCommand? Pressed { get; private set; }
        IActivationGate IProvide<IActivationGate>.Value() => this;
        public bool CanActivate(CardBase card, ICardSpace? from, ISkill skill) => true;
        public void Activate(CardBase card, ICardSpace? from, ISkill skill) {}
        public IReadOnlyList<CardCommand> CommandsFor(CardBase card, ICardSpace? from) => Offered;
        public void Invoke(CardBase card, ICardSpace? from, CardCommand command) => Pressed = command;
        public event Action? Changed { add {} remove {} }
    }

    protected async Task<(CardBubble Bubble, Control Panel)> Open(string scene, Gate gate, CardBase card, Rect2 at)
    {
        gate.Size = Screen.Size;
        Stage.AddChild(gate);
        var bubble = GD.Load<PackedScene>(scene).Instantiate<CardBubble>();
        gate.AddChild(bubble);
        bubble.Size = Screen.Size;
        var target = new Control { Position = at.Position, Size = at.Size, MouseFilter = Control.MouseFilterEnum.Ignore };
        gate.AddChild(target);
        bubble.Show(new CardDetail(card), target);
        for(int i = 0; i < 3; i++) await LaidOut();
        return (bubble, bubble.GetNode<Control>("%Panel"));
    }
}
