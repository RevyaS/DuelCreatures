using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Rules;
using GdUnit4;
using Godot;

/// <summary>The bubble of what a card can do: it stays on the screen beside the card, as tall as what's in it, and a press outside closes it.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed partial class CardBubbleTests : ComponentTestBase
{
    static readonly Rect2 Screen = new(0, 0, 1080, 2160);

    // Offers the commands it's given, and tells which was pressed
    sealed partial class Gate : Control, IProvide<IActivationGate>, IActivationGate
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

    private async Task<(CardBubble Bubble, Control Panel)> Open(string scene, Gate gate, CardBase card, Rect2 at)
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

    private Task<(CardBubble Bubble, Control Panel)> OpenArts(Rect2 at) => Open("res://Games/Hololive/HUD/HololiveArtsBubble.tscn", new Gate(), WithTexts().First(), at);

    // Every member with an art that says something, the longest first
    private static List<HololiveMemberCard> WithTexts() => typeof(HololiveMemberCard).Assembly.GetTypes()
        .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static)).Where(field => field.FieldType == typeof(HololiveMemberCard))
        .Select(field => (HololiveMemberCard)field.GetValue(null)!)
        .Where(card => LongestText(card) > 0).OrderByDescending(LongestText).ToList();

    private static int LongestText(HololiveMemberCard card) => card.Arts.Select(art => art.Text?.ToString().Length ?? 0).DefaultIfEmpty().Max();

    [TestCase(Timeout = 60000)]
    public async Task ItIsAsTallAsItsTexts_AboveTheCard()
    {
        var card = new Rect2(460, 1300, 160, 220);
        var (bubble, panel) = await OpenArts(card);
        foreach(var member in WithTexts())
        {
            bubble.Show(new CardDetail(member), (Control)bubble.GetParent().GetChild(1));
            for(int i = 0; i < 3; i++) await LaidOut();
            var labels = panel.Descendants<Label>().ToList();
            var texts = labels.Max(label => label.GetGlobalRect().Position.Y + label.GetLineCount() * label.GetLineHeight()) - labels.Min(label => label.GetGlobalRect().Position.Y);
            Near(texts, panel.Size.Y, $"the panel's height for {member.Name}", within: 90);
            Check(panel.GetGlobalRect().End.Y < card.Position.Y, $"{panel.GetGlobalRect()} covers the card {card}");
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task ItStaysOnTheScreen()
    {
        foreach(var card in new[] { new Rect2(0, 40, 160, 220), new Rect2(920, 1900, 160, 220) })
        {
            var (bubble, panel) = await OpenArts(card);
            Check(Screen.Encloses(panel.GetGlobalRect()), $"for {card}, {panel.GetGlobalRect()} is partly off the screen");
            Check(!panel.GetGlobalRect().Intersects(card), $"{panel.GetGlobalRect()} covers the card {card}");
            bubble.GetParent().Free();
        }
    }

    [TestCase]
    public async Task ItOffersOnlyWhatTheGateDoes()
    {
        var gate = new Gate { Offered = [ new("Side"), new("Front") ] };
        var (_, panel) = await Open("res://Games/WeissSchwarz/HUD/WeissSchwarzAttackBubble.tscn", gate, NewCards(1)[0], new(460, 1300, 160, 220));
        var buttons = panel.Descendants<Button>().Where(button => button.IsVisibleInTree()).ToList();
        Same("Side, Front", string.Join(", ", buttons.Select(button => button.Text)), "the buttons");
        await Tap(buttons[1].GetGlobalRect().GetCenter());
        Same("Front", gate.Pressed?.Label, "the one pressed");
    }

    [TestCase]
    public async Task APressOutsideClosesIt_AndSaysWhere()
    {
        var gate = new Gate { Offered = [ new("Direct") ] };
        var (bubble, _) = await Open("res://Games/WeissSchwarz/HUD/WeissSchwarzAttackBubble.tscn", gate, NewCards(1)[0], new(460, 1300, 160, 220));
        Vector2? pressed = null;
        bubble.PressedOutside += (at, _) => pressed = at;
        await Tap(new(540, 1400));
        Check(!bubble.Visible, "it stays open");
        Same(new Vector2(540, 1400), pressed, "where it was pressed");
        Check(gate.Pressed is null, "a press outside did something");
    }
}
