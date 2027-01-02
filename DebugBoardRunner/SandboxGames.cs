using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using ArC.CardGames.OnePiece.Bots;
using ArC.CardGames.Vanguard.Bots;
using ArC.CardGames.WeissSchwarz.Bots;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// The games of the animation sandbox. A new game adds itself here with its presentation; an effect made of several parts
/// is added to its game's <see cref="SandboxGame.Effects"/>, calling the code the board calls.
/// </summary>
public static class SandboxGames
{
    /// <summary>Effects every game has.</summary>
    public static IReadOnlyList<AnimationSample> SharedEffects { get; } =
    [
        Effect(nameof(PresentationConfig.Flip), async stage =>
        {
            var card = await stage.PutOne(StageZone.Zone);
            stage.Turn(StageZone.Zone, card, Facing.DOWN);
            stage.Turn(StageZone.Zone, card, Facing.UP);
        }),
        Effect(nameof(PresentationConfig.Shuffle), stage =>
        {
            stage.Shuffle();
            return Task.CompletedTask;
        }),
        Effect("CoinFlip", stage => stage.FlipCoin()),
        Effect("DiceRoll", stage => stage.RollDie()),
    ];

    public static IReadOnlyList<SandboxGame> All { get; } = [ YuGiOh(), Vanguard(), Hololive(), WeissSchwarz(), OnePiece() ];

    private static SandboxGame YuGiOh()
    {
        var look = new YuGiOhPresentation();
        return new("YuGiOh", look, () => YuGiOhDeckFactory.ExosisterTacticalTryDeck.MainDeck.GetCards())
        {
            Effects =
            [
                Effect("Activate on the field", async stage =>
                {
                    var card = await stage.PutOne(StageZone.Zone);
                    await new YuGiOhEffects(look, stage.Presenter).Rise(card, stage.View(StageZone.Zone), stage.Context);
                }),
                Effect("Activate from the hand, then discard", async stage =>
                {
                    var card = (await stage.Put(StageZone.Hand))[0];
                    await new YuGiOhEffects(look, stage.Presenter).RevealFromHand(card, stage.View(StageZone.Hand), stage.Center, stage.Context);
                    stage.Move(new("Discard"), [ card ], StageZone.Hand, StageZone.Pile);
                }),
                Effect(nameof(YuGiOhMoves.PlayFromHand), stage =>
                {
                    stage.Presenter.UsePath(YuGiOhMoves.PlayFromHand, new YuGiOhEffects(look, stage.Presenter).PlayFromHand);
                    return stage.PlayMove(YuGiOhMoves.PlayFromHand, StageZone.Hand, StageZone.Zone);
                }),
                Effect("Negated", async stage =>
                {
                    var card = await stage.PutOne(StageZone.Zone);
                    await new YuGiOhEffects(look, stage.Presenter).Negate(stage.View(StageZone.Zone).FindCardNode(card), stage.Context);
                }),
                Effect(nameof(YuGiOhMoves.XyzSummon), async stage =>
                {
                    var effects = new YuGiOhEffects(look, stage.Presenter);
                    var materials = stage.Take(2);
                    var monster = stage.Take(3)[2];
                    await stage.Put(StageZone.Zone, [ materials[0] ]);
                    await stage.Put(StageZone.Target, [ materials[1] ]);
                    stage.Presenter.UsePath(YuGiOhMoves.XyzSummon, flight => effects.XyzSummon(flight, materials));

                    KeepAndLeave(StageZone.Zone, materials[0]);
                    KeepAndLeave(StageZone.Target, materials[1]);
                    stage.Arrive(YuGiOhMoves.XyzSummon, [ monster ], StageZone.Deck, StageZone.Zone);

                    void KeepAndLeave(StageZone zone, CardBase material)
                    {
                        stage.Context.Present(() => effects.KeepShowing(material, stage.View(zone), stage.Context));
                        stage.Leave(zone, [ material ]);
                    }
                }),
                Effect("Attack", stage => Attack(stage, StageZone.Target)),
                Effect("Direct attack", stage => Attack(stage, StageZone.Hand)),
            ],
        };

        static async Task Attack(AnimationStage stage, StageZone target)
        {
            await stage.PutOne(StageZone.Zone);
            await stage.Put(target, stage.Take(4).Skip(1).Take(target == StageZone.Hand ? 3 : 1).ToList());
            await stage.WithLines<YuGiOhBattleLines>(lines => lines.PlayAttack(new(stage.View(StageZone.Zone), [ stage.View(target) ]) { Flights = stage.Flights }));
        }
    }

    private static SandboxGame Vanguard() => new("Vanguard", new VanguardPresentation(), () => RoyalPaladinTrialDeckBot.Deck.MainDeck.GetCards())
    {
        Routes = new Dictionary<CardMove, (StageZone From, StageZone To)>
        {
            [VanguardMoves.DeckToTriggerZone] = (StageZone.Deck, StageZone.Zone),
            [VanguardMoves.TriggerToDamage] = (StageZone.Zone, StageZone.Row),
            [VanguardMoves.ToDropZone] = (StageZone.Row, StageZone.Pile),
            [VanguardMoves.GuardToDropZone] = (StageZone.Row, StageZone.Pile),
            [VanguardMoves.ToGuardZone] = (StageZone.Hand, StageZone.Row),
            [VanguardMoves.ToUnitCircle] = (StageZone.Hand, StageZone.Zone),
            [VanguardMoves.ToSoul] = (StageZone.Row, StageZone.Pile),
            [VanguardMoves.Stride] = (StageZone.Deck, StageZone.Zone),
            [VanguardMoves.ToGZone] = (StageZone.Zone, StageZone.Deck),
            [VanguardMoves.Legion] = (StageZone.Deck, StageZone.Zone),
        },
        Effects =
        [
            Effect(nameof(PresentationConfig.StatChangePulse), async stage =>
            {
                var card = await stage.PutOne(StageZone.Zone);
                var unit = (ArC.CardGames.Vanguard.VanguardCard)card;
                var slot = (CardSlot)stage.View(StageZone.Zone);
                // As printed, raised, then lowered
                foreach(var (power, critical) in new[] { (0, 0), (5000, 1), (-3000, 0) })
                {
                    await slot.ShowStats(card,
                    [
                        new StatReading.Badge(VanguardPresentation.GradeBadge, unit.Grade) { Place = StatPlace.FooterTopLeft, Overflow = new(0.5f, 0.5f) },
                        new StatReading.Number(unit.Power + power, unit.Power),
                        ..critical > 0 ? [ new StatReading.Badge(VanguardPresentation.CriticalBadge, unit.Critical + critical) { Place = StatPlace.FooterBottomLeft, Overflow = new(0.5f, 0.5f) } ] : Array.Empty<StatReading>(),
                    ], stage.Context);
                    await stage.Hold();
                }
            }),
            Effect("Attack with a boost", async stage =>
            {
                await stage.PutOne(StageZone.Zone);
                await stage.Put(StageZone.Target, [ stage.Take(2)[1] ]);
                await stage.Put(StageZone.Row, [ stage.Take(3)[2] ]);
                await stage.WithLines<VanguardBattleLines>(async lines =>
                {
                    stage.Context.PlaySfx(VanguardSfx.Target);
                    lines.VolleyScene = Godot.GD.Load<Godot.PackedScene>("res://Games/Vanguard/HUD/Battle/AttackVolley.tscn");
                    lines.BoostScene = Godot.GD.Load<Godot.PackedScene>("res://Games/Vanguard/HUD/Battle/BoostArrow.tscn");
                    await lines.PlayAttack(new(stage.View(StageZone.Zone), [ stage.View(StageZone.Target) ]) { Supporters = [ stage.View(StageZone.Row) ], Flights = stage.Flights });
                    await stage.Hold();
                });
            }),
            Effect("Use a skill", async stage =>
            {
                var card = await stage.PutOne(StageZone.Zone);
                await stage.WithOverlay<SkillActivation>(Godot.GD.Load<Godot.PackedScene>("res://Games/Vanguard/HUD/SkillActivation.tscn"), async activation =>
                {
                    stage.Context.PlaySfx(VanguardSfx.SkillActivated);
                    await activation.Play(stage.View(StageZone.Zone).FindCardNode(card)!.GetGlobalTransform());
                });
            }),
            Effect("Perfect guard", stage => PerfectGuard(stage, opponents: false)),
            Effect("Perfect guard by the opponent", stage => PerfectGuard(stage, opponents: true)),
        ],
    };

    private static async Task PerfectGuard(AnimationStage stage, bool opponents)
    {
        await stage.PutOne(StageZone.Zone);
        await stage.WithOverlay<PerfectGuards>(Godot.GD.Load<Godot.PackedScene>("res://Games/Vanguard/HUD/Battle/PerfectGuards.tscn"), async guards =>
        {
            await guards.Protect((Godot.Control)stage.View(StageZone.Zone), opponents, animate: true, stage.Context);
            await stage.Hold();
        });
    }

    private static SandboxGame Hololive()
    {
        var look = new HololivePresentation();
        return new("Hololive", look, () => TokinoSoraDeckBot.Deck.MainDeck.GetCards().OfType<HololiveMemberCard>().ToList<CardBase>())
        {
            Effects =
            [
                Effect("Attach a cheer", stage => AttachCheer(stage, rested: false)),
                Effect("Attach a cheer to a rested member", stage => AttachCheer(stage, rested: true)),
                Effect("Damage", async stage =>
                {
                    var card = await stage.PutOne(StageZone.Zone);
                    var node = (HololiveCardComponent)stage.View(StageZone.Zone).FindCardNode(card)!;
                    var hp = ((HololiveMemberCard)card).HP;
                    // From none, then on top of some: the badge appears, then counts up
                    foreach(var damage in new[] { 0, 20, 50 })
                    {
                        node.ShowInPlay(new MemberState([], hp, damage, ArtsPlus: 0));
                        await stage.Hold();
                    }
                }),
                Effect("Performance", async stage =>
                {
                    await stage.PutOne(StageZone.Zone);
                    await stage.Put(StageZone.Target, [ stage.Take(2)[1] ]);
                    await stage.WithLines<BattleLines>(lines => lines.PlayAttack(new(stage.View(StageZone.Zone), [ stage.View(StageZone.Target) ])));
                }),
            ],
        };

        async Task AttachCheer(AnimationStage stage, bool rested)
        {
            var member = await stage.PutOne(StageZone.Zone);
            if(rested) await stage.LaySideways(StageZone.Zone, member);
            var cheer = TokinoSoraDeckBot.Deck.Cheers.GetCards()[0];
            var deck = stage.View(StageZone.Deck).GetCardTransform(null);
            await new HololiveEffects(look, stage.Presenter).AttachCheer(cheer, deck, member, stage.View(StageZone.Zone), stage.Context);
            await stage.Hold();
        }
    }

    private static SandboxGame WeissSchwarz() => new("Weiss Schwarz", new WeissSchwarzPresentation(), () => NikkeTrialDeckBot.Deck.MainDeck.GetCards())
    {
        Routes = new Dictionary<CardMove, (StageZone From, StageZone To)>
        {
            [WeissSchwarzMoves.DeckToCheckZone] = (StageZone.Deck, StageZone.Zone),
            [WeissSchwarzMoves.DeckToDamage] = (StageZone.Deck, StageZone.Row),
            [WeissSchwarzMoves.DamageToClock] = (StageZone.Row, StageZone.Hand),
            [WeissSchwarzMoves.DamageCanceled] = (StageZone.Row, StageZone.Pile),
            [WeissSchwarzMoves.Refresh] = (StageZone.Pile, StageZone.Deck),
            [WeissSchwarzMoves.ClockToLevel] = (StageZone.Row, StageZone.Zone),
            [WeissSchwarzMoves.ToWaitingRoom] = (StageZone.Row, StageZone.Pile),
        },
    };

    private static SandboxGame OnePiece() => new("One Piece", new OnePiecePresentation(), () => BonneyStarterDeckBot.Deck.MainDeck.GetCards())
    {
        Routes = new Dictionary<CardMove, (StageZone From, StageZone To)>
        {
            [OnePieceMoves.DonToArea] = (StageZone.Deck, StageZone.Row),
            [OnePieceMoves.DeckToLife] = (StageZone.Deck, StageZone.Row),
            [OnePieceMoves.LifeToHand] = (StageZone.Row, StageZone.Hand),
            [OnePieceMoves.ToTrash] = (StageZone.Row, StageZone.Pile),
        },
    };

    private static AnimationSample Effect(string name, System.Func<AnimationStage, Task> play) => new(SandboxGame.EffectsGroup, name, play);
}
