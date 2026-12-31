using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Rules;
using ArC.CardGames.Stats;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;

/// <summary>
/// What the real Vanguard board shows of each battle in a game between bots: a power on the attacker and on each unit
/// attacked, 0 on a unit that was hit, nothing once it's over; and the guard screen, asked in one of them.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardBattleTests : ComponentTestBase
{
    const int MostPhases = 400;

    [TestCase(Timeout = 60000)]
    public async Task ShowsThePowersOfABattle()
    {
        Engine.TimeScale = 20;
        try
        {
            await PlayAGame();
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

    private async Task PlayAGame()
    {
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();
        var provider = GD.Load<PackedScene>("res://Games/Vanguard/Board/VanguardInputProvider.tscn").Instantiate<VanguardInputProvider>();
        Stage.AddChild(provider);
        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());
        var powers = provider.Board.GetNode<BattlePowers>("%BattlePowers");
        var guardView = provider.GetNode<VanguardGuardView>("%GuardView");
        List<string> wrong = [];
        int attacks = 0, hits = 0, misses = 0, guards = 0;

        session.EventBus.Subscribe<AttackRequest>(async _ =>
        {
            attacks++;
            var battle = session.Actions.CurrentOf<VanguardBattle>()!;
            await provider.Presenter.WhenIdle();
            foreach(var circle in battle.TargetSpaces.Prepend(battle.AttackerSpace))
            {
                if(powers.BadgeOf(circle)?.Power != circle.GetOverallPower()) wrong.Add($"{circle.Card!.Name} attacks or is attacked with {circle.GetOverallPower()}, shown {powers.BadgeOf(circle)?.Power}");
                else CheckPlace(powers.BadgeOf(circle)!, provider.Board.Descendants<CardSlot>().Single(slot => ReferenceEquals(slot.Space, circle)));
            }
            if(guards == 0 && session.PlayAreaOf(battle.Opponent) is VanguardPlayArea defender && ReferenceEquals(defender, session.PlayAreaOf(session.Game.Player1))
                && defender.Hand.Cards.OfType<VanguardCard>().Any(card => card.Guard > 0))
            {
                guards++;
                await Guard(battle, defender);
            }
        });
        // In the middle of the box's right side as seen on screen, half as wide as it, sticking out a little
        void CheckPlace(PowerBadge badge, Control box)
        {
            var (shown, room) = (badge.GetGlobalRect(), box.GetGlobalTransform() * new Rect2(Vector2.Zero, box.Size));
            if(!Mathf.IsEqualApprox(shown.Size.X, room.Size.X / 2, 1) || !Mathf.IsEqualApprox(shown.GetCenter().Y, room.GetCenter().Y, 1)
                || shown.End.X <= room.End.X || shown.GetCenter().X >= room.End.X) wrong.Add($"a power is at {shown}, its box at {room}");
        }

        session.EventBus.Subscribe<AttackHitEvent>(async hit =>
        {
            hits++;
            await provider.Presenter.WhenIdle();
            if(powers.BadgeOf(hit.Target) is not { Beaten: true, Power: 0 }) wrong.Add($"{hit.Target.Card?.Name} was hit, shown {powers.BadgeOf(hit.Target)?.Power}");
        });
        session.EventBus.Subscribe<AttackMissedEvent>(async miss =>
        {
            misses++;
            await provider.Presenter.WhenIdle();
            if(powers.BadgeOf(miss.Target) is { Beaten: true }) wrong.Add($"{miss.Target.Card?.Name} wasn't hit, but is shown beaten");
        });
        session.EventBus.Subscribe<Battle>(async over =>
        {
            await provider.Presenter.WhenIdle();
            if(powers.BadgeOf(((VanguardBattle)over).AttackerSpace) is not null) wrong.Add("the powers stay after the battle");
        });

        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++) await session.ExecutePhase();
        Check(wrong.Count == 0, $"{wrong.Count} wrong in {attacks} attacks: {string.Join("; ", wrong.Take(8))}");
        Check(hits > 0 && misses > 0 && guards > 0, $"{hits} hits, {misses} misses and {guards} guards in {attacks} attacks: too few to tell");

        // Picks the card with the biggest shield, looks, and passes
        async Task Guard(VanguardBattle battle, VanguardPlayArea defender)
        {
            var target = battle.TargetSpace!;
            var before = target.GetOverallPower();
            var place = provider.Board.GetGlobalTransform();
            var hand = defender.Hand.Cards.OfType<VanguardCard>().OrderByDescending(card => card.Guard).ToList();
            var answer = guardView.Stage("Guard", battle.AttackerSpace, target, hand, [], [], [], provider.CardTags, circle => provider.CardTags.For(circle, defender, opponents: false));
            await LaidOut();
            var attacker = guardView.GetNode<CardSlot>("%Attacker");
            if(ZoneDesync.Describe(attacker, ZoneSnapshot.Of(battle.AttackerSpace)) is { } differs) wrong.Add($"the guard screen's attacker: {differs}");
            var footer = attacker.GetNode<CardStatsOverlay>("%Stats").Shown.OfType<StatReading.Number>().ToList();
            if(footer.Count != 1 || footer[0].Value != StatService.ValueOf(battle.AttackerSpace.InPlay!, VanguardStats.Power)) wrong.Add($"the guard screen's attacker has {string.Join(", ", footer)} in its footer");
            CheckPlace(guardView.GetNode<PowerBadge>("%AttackerPower"), attacker);
            var field = guardView.GetNode<Control>("%FieldFocus").GetGlobalRect();
            if(!field.HasPoint(powers.BadgeOf(target)!.GetGlobalRect().GetCenter())) wrong.Add("the unit attacked isn't in the guard screen's field");

            await Tap(guardView.GetNode<SelectionGrid>("%Grid").Items[0].GetGlobalRect().GetCenter());
            if(powers.BadgeOf(target)!.Power != before + hand[0].Guard) wrong.Add($"{before} guarded with {hand[0].Guard} shows {powers.BadgeOf(target)!.Power}");
            guardView.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Cancel").EmitSignal(BaseButton.SignalName.Pressed);
            var (guardians, gGuardians, interceptors) = await answer;
            if(guardians.Count + gGuardians.Count + interceptors.Count > 0) wrong.Add("No Guard guards");
            if(powers.BadgeOf(target)!.Power != before) wrong.Add("No Guard leaves the shield on the power");
            if(!provider.Board.GetGlobalTransform().IsEqualApprox(place)) wrong.Add("the board isn't put back");
        }
    }
}
