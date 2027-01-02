using System;
using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Skills;
using GdUnit4;
using Godot;

namespace ComponentTests.Hud;

/// <summary>What the parts of the card details may do: what the gate above them allows, until they leave the tree.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed partial class DetailActivationsTests : ComponentTestBase
{
    sealed class TestGate : IActivationGate
    {
        public bool Allows { get; set; } = true;
        public List<ISkill> Activated { get; } = [];
        public bool IsFollowed => Changed is not null;

        public bool CanActivate(CardBase card, ICardSpace? from, ISkill skill) => Allows;
        public void Activate(CardBase card, ICardSpace? from, ISkill skill) => Activated.Add(skill);
        public IReadOnlyList<CardCommand> CommandsFor(CardBase card, ICardSpace? from) => [];
        public void Invoke(CardBase card, ICardSpace? from, CardCommand command) {}
        public event Action? Changed;
        public void Change() => Changed?.Invoke();
    }

    sealed partial class GateHolder : Control, IProvide<IActivationGate>
    {
        public TestGate Gate { get; } = new();
        IActivationGate IProvide<IActivationGate>.Value() => Gate;
    }

    [TestCase]
    public void FollowsTheGateUntilItLeavesTheTree()
    {
        var holder = new GateHolder();
        var part = new Control();
        holder.AddChild(part);
        Stage.AddChild(holder);
        var gate = holder.Gate;
        var skill = new Activated("Test");
        var activations = new DetailActivations();
        var changes = 0;

        activations.Follow(part, new CardDetail(NewCards(1)[0]), () => changes++);
        gate.Change();
        Same(1, changes, "changes heard");
        activations.Activate(skill);
        gate.Allows = false;
        activations.Activate(skill);
        Same(1, gate.Activated.Count, "skills activated: only the one allowed");

        // Another card, not heard twice
        activations.Follow(part, new CardDetail(NewCards(1)[0]), () => changes++);
        gate.Change();
        Same(2, changes, "changes heard after another card");

        // One skill in focus only reads
        activations.Follow(part, new CardDetail(NewCards(1)[0]) { Focus = skill }, () => changes++);
        Check(!activations.Available && !gate.IsFollowed, "a skill in focus can be used");

        activations.Follow(part, new CardDetail(NewCards(1)[0]), () => changes++);
        holder.RemoveChild(part);
        Check(!activations.Available && !gate.IsFollowed, "it still follows the gate out of the tree");
        part.Free();
    }

    [TestCase]
    public void OnlyReadsWithoutAGate()
    {
        var part = new Control();
        Stage.AddChild(part);
        var activations = new DetailActivations();
        activations.Follow(part, new CardDetail(NewCards(1)[0]), () => {});
        Check(!activations.Available && !activations.CanActivate(new Activated("Test")) && activations.Commands.Count == 0, "something can be done without a gate");
    }
}
