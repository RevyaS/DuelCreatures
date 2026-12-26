using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// Opens a pulled pack: the aura climbs the tiers up to the best rarity the pack shows, the pack is cut open, the cards are
/// dealt face down in an arc, late hits jolt into their real rarity, then each card is flipped where it lies; the hits with
/// an impact, the stronger the higher their rarity. Once all are up they arrange themselves by rarity, to be looked at one by
/// one. A tap hurries what's only shown (not a hit's impact).
/// Every step raises a <see cref="GachaCue"/>: <see cref="CuePlayed"/>, its stream in <see cref="GachaGame.SfxStreams"/>,
/// and the EffectsPlayer animation named by <see cref="GachaConfig.EffectName"/> when it exists.
/// </summary>
public partial class PackOpening : Control
{
    /// <summary>How many times the pack moves in each step of its shake.</summary>
    [ExportGroup("Pack")]
    [Export(PropertyHint.Range, "1, 30, 1")] public int ShakeMoves { get; set; } = 10;
    [Export] public string OpenHint { get; set; } = "Tap to open";
    /// <summary>How much faster things go after a tap that hurries them.</summary>
    [Export(PropertyHint.Range, "1, 20, 0.5")] public float HurrySpeed { get; set; } = 5;

    /// <summary>The glow behind the pack.</summary>
    [ExportGroup("Glow")]
    [Export] public Vector2 AuraSize { get; set; } = new(1100, 1100);
    /// <summary>How strong the glow would be at no tier; it climbs from there to 1 at the highest.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float AuraBaseIntensity { get; set; } = 0.3f;
    /// <summary>How much bigger the glow is at the highest tier.</summary>
    [Export] public float AuraGrowth { get; set; } = 0.25f;
    /// <summary>The glow behind each card, as a ratio of the card.</summary>
    [Export] public float CardAuraScale { get; set; } = 1.6f;

    /// <summary>How opaque a flash of the screen gets.</summary>
    [ExportGroup("Flash")]
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float FlashAlpha { get; set; } = 0.8f;
    /// <summary>The part of a flash's time it takes to light up; it fades in the rest.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float FlashRise { get; set; } = 0.3f;
    /// <summary>The flash as the pack is cut open; a card's is its rarity's colour.</summary>
    [Export] public Color BurstFlash { get; set; } = Colors.White;

    /// <summary>How far a late hit turns to each side as it jolts, in degrees.</summary>
    [ExportGroup("Late hit")]
    [Export] public float JoltAngle { get; set; } = 6.9f;
    /// <summary>How many times it turns.</summary>
    [Export(PropertyHint.Range, "1, 20, 1")] public int JoltTurns { get; set; } = 6;
    /// <summary>How big it grows as it lights up.</summary>
    [Export] public float JoltScale { get; set; } = 1.15f;

    /// <summary>How big a card pops as it turns up, when it's better than the lowest rarity but not a hit.</summary>
    [ExportGroup("Flip")]
    [Export] public float FlipPop { get; set; } = 1.12f;
    /// <summary>The note above a card the player had none of.</summary>
    [Export] public int NewFontSize { get; set; } = 32;
    [Export] public Color NewColor { get; set; } = new("#ffd84d");

    /// <summary>How dark the rest gets behind a hit of the highest rarity.</summary>
    [ExportGroup("Hit")]
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float HitDimAlpha { get; set; } = 0.75f;
    /// <summary>The charge and the hold of the weakest hit, as a part of the strongest's.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float WeakestHitTime { get; set; } = 0.45f;
    /// <summary>The card shrinks to this as it charges up.</summary>
    [Export] public float ChargeScale { get; set; } = 0.9f;
    /// <summary>How far the card trembles at the end of its charge, in pixels.</summary>
    [Export] public float ChargeTremble { get; set; } = 9;
    [Export(PropertyHint.Range, "1, 60, 1")] public int ChargeTrembles { get; set; } = 26;
    /// <summary>How big the glow behind the card gets by the end of the charge, against its own size.</summary>
    [Export] public float ChargeGlow { get; set; } = 1.35f;
    /// <summary>How strong the rays are at the end of the charge, before they burst out.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float ChargeRays { get; set; } = 0.35f;
    /// <summary>How big the card lands, for the weakest hit and the strongest.</summary>
    [Export] public float WeakestHitScale { get; set; } = 1.25f;
    [Export] public float HitScale { get; set; } = 1.7f;
    /// <summary>A card that big stays this far inside the screen's edges, in pixels.</summary>
    [Export] public float HitMargin { get; set; } = 24;
    /// <summary>How far the strongest hit shakes the screen, in pixels.</summary>
    [Export] public float HitShake { get; set; } = 34;
    /// <summary>How far the card next to the strongest hit is pushed away, in cards; the others less the farther they are.</summary>
    [Export] public float HitPush { get; set; } = 0.35f;

    /// <summary>The most cards in a row once they're arranged, in the scene's %CardsRoom.</summary>
    [ExportGroup("Results")]
    [Export(PropertyHint.Range, "1, 6, 1")] public int CardsPerRow { get; set; } = 3;
    /// <summary>Between two arranged cards, in cards.</summary>
    [Export] public float CardGap { get; set; } = 0.12f;
    /// <summary>The room between two rows, for the notes above and under the cards, in cards' heights.</summary>
    [Export] public float NotesRoom { get; set; } = 0.48f;
    [Export] public int CaptionFontSize { get; set; } = 26;
    /// <summary>How wide a caption may get, in cards.</summary>
    [Export] public float CaptionWidth { get; set; } = 1.1f;
    /// <summary>Between the rarity and the notes under a card.</summary>
    [Export] public string NotesGap { get; set; } = "\n";
    /// <summary>Between two notes.</summary>
    [Export] public string NoteSeparator { get; set; } = ", ";
    /// <summary>The note above a card the player had none of.</summary>
    [Export] public string NewText { get; set; } = "NEW";
    /// <summary>The note on a card that was upgraded.</summary>
    [Export] public string LateHitText { get; set; } = "Late hit!";
    /// <summary>The note on the prize of the box's last pack.</summary>
    [Export] public string BoxPrizeText { get; set; } = "Last One prize!";
    /// <summary>The note on copies over the limit: {0} is the tickets they became.</summary>
    [Export] public string DustedText { get; set; } = "+{0} tickets";
    /// <summary>What the pack cost: {0} is the tickets.</summary>
    [Export] public string SpentText { get; set; } = "Spent {0} tickets";
    /// <summary>Added when copies were dusted: {0} is the tickets.</summary>
    [Export] public string DustBackText { get; set; } = ", got {0} back from dust";

    Control Shaken = null!, Stage = null!, HitDim = null!, HitCard = null!;
    LightRays HitRays = null!;
    ShockRing HitRing = null!;
    CpuParticles2D HitSparks = null!;
    ColorRect Flash = null!;
    Label TapHint = null!, ResultsSummary = null!;
    Control CardsRoom = null!;
    PulledCardView CardView = null!;
    Button RevealAllButton = null!, ContinueButton = null!;
    Control Results = null!;
    AnimationPlayer EffectsPlayer = null!;

    readonly List<AudioStreamPlayer> voices = [];
    readonly Dictionary<string, AudioStream?> streams = [];
    readonly List<GachaCardSlot> slots = [];
    SleeveInfo sleeve = null!;
    PackResult? result;
    // The cards as they are arranged, once they are, and the one shown big
    IReadOnlyList<GachaCardSlot> arranged = [];
    GachaCardSlot? looked;
    TaskCompletionSource? tap;
    bool busy;
    // What's playing now can be hurried by a tap
    bool canHurry;
    float speed = 1;
    readonly List<Tween> playing = [];

    /// <summary>Where the cards shown come from, by id; the game's own cards when it isn't set.</summary>
    public Func<string, CardBase>? CardSource { get; set; }

    public event Action? Finished;
    /// <summary>The cards are dealt and can be turned up.</summary>
    public event Action? Dealt;
    /// <summary>Every step of the opening, for effects set up in code.</summary>
    public event Action<GachaCue, Rarity?>? CuePlayed;

    public override void _Ready()
    {
        Shaken = GetNode<Control>($"%{nameof(Shaken)}");
        Stage = GetNode<Control>($"%{nameof(Stage)}");
        HitDim = GetNode<Control>($"%{nameof(HitDim)}");
        HitCard = GetNode<Control>($"%{nameof(HitCard)}");
        HitRays = GetNode<LightRays>($"%{nameof(HitRays)}");
        HitRing = GetNode<ShockRing>($"%{nameof(HitRing)}");
        HitSparks = GetNode<CpuParticles2D>($"%{nameof(HitSparks)}");
        Flash = GetNode<ColorRect>($"%{nameof(Flash)}");
        TapHint = GetNode<Label>($"%{nameof(TapHint)}");
        ResultsSummary = GetNode<Label>($"%{nameof(ResultsSummary)}");
        RevealAllButton = GetNode<Button>($"%{nameof(RevealAllButton)}");
        ContinueButton = GetNode<Button>($"%{nameof(ContinueButton)}");
        Results = GetNode<Control>($"%{nameof(Results)}");
        CardsRoom = GetNode<Control>($"%{nameof(CardsRoom)}");
        CardView = GetNode<PulledCardView>($"%{nameof(CardView)}");
        CardView.Stepped += StepCard;
        EffectsPlayer = GetNode<AnimationPlayer>($"%{nameof(EffectsPlayer)}");

        // A tap anywhere on the opening moves it along
        GetNode<GestureDetector>("%Gestures").Tapped += OnTapped;

        RevealAllButton.Pressed += RevealAll;
        ContinueButton.Pressed += Close;

        // Several voices so overlapping sounds don't cut each other off (add more in the scene)
        voices.AddRange(GetNode("%Voices").GetChildren().OfType<AudioStreamPlayer>());
    }

    public async void Open(PackResult packResult, Texture2D? packTexture)
    {
        result = packResult;
        var data = DataManager.Get(this);
        sleeve = packResult.Set.Game.Sleeve(data.Sleeves);
        CardView.Use(packResult.Set.Game.Cards(data.Decks).Style);
        streams.Clear();
        Reset();
        Show();

        // No reveals until every card is dealt and every late hit has played
        busy = true;
        try
        {
            await Anticipate(packResult, packTexture);
            await DealArc(packResult.Cards);
            Hurryable(false);
            await PlayLateHits();
        }
        finally
        {
            // Also after an error (reported by Godot): the button always leads to the results, and out
            Hurryable(false);
            busy = false;
            RevealAllButton.Show();
        }
        Dealt?.Invoke();
    }

    private void Reset()
    {
        Stage.FreeChildren();
        HitCard.FreeChildren();
        slots.Clear();
        EndHit();
        arranged = [];
        looked = null;
        CardView.Hide();
        Results.Hide();
        RevealAllButton.Hide();
        TapHint.Hide();
        Flash.Color = Flash.Color with { A = 0 };
        busy = false;
    }

    #region Anticipation
    private async Task Anticipate(PackResult opened, Texture2D? packTexture)
    {
        var game = opened.Set.Game;
        var hinted = opened.HintedRarity;
        var center = Stage.Size / 2;
        var aura = new RarityAura { Size = AuraSize, Position = center - AuraSize / 2, PivotOffset = AuraSize / 2, Intensity = 0 };
        Stage.AddChild(aura);
        var pack = PackView.Create(packTexture, opened.Set.Name, game.PackColor);
        Stage.AddChild(pack);
        pack.Position = center - pack.Size / 2;

        Hurryable(true);
        foreach(var rarity in game.Rarities.Where(rarity => rarity.Tier <= hinted.Tier))
        {
            PlayCue(GachaCue.AnticipationStep, rarity);
            aura.SetRarity(rarity);

            float strength = (rarity.Tier + 1f) / (game.Highest.Tier + 1);
            var timing = GachaConfig.AnticipationStep;
            var tween = NewTween().SetParallel();
            Ease(tween.TweenMethod(Callable.From<float>(value => aura.Intensity = value), aura.Intensity, Mathf.Lerp(AuraBaseIntensity, 1, strength), timing.Duration), timing);
            Ease(tween.TweenProperty(aura, "scale", Vector2.One * (1 + AuraGrowth * strength), timing.Duration), timing);
            await Task.WhenAll(Await(tween), Shake(pack, GachaConfig.AnticipationShake * (rarity.Tier + 1), timing.Duration, ShakeMoves));
        }

        await WaitForTap(OpenHint);

        PlayCue(GachaCue.PackBurst, hinted);
        var cut = NewTween();
        pack.Cut(cut, GachaConfig.PackCut);
        await Await(cut);

        var burst = GachaConfig.PackBurst;
        var burstTween = NewTween().SetParallel();
        pack.FallApart(burstTween, burst);
        burstTween.TweenMethod(Callable.From<float>(value => aura.Intensity = value), aura.Intensity, 0f, burst.Duration);
        await Task.WhenAll(Await(burstTween), FlashScreen(BurstFlash, burst.Duration));

        pack.QueueFree();
        aura.QueueFree();
        Hurryable(true);
    }
    #endregion

    #region Arc
    private async Task DealArc(IReadOnlyList<PackCard> cards)
    {
        var game = result!.Set.Game;
        int count = cards.Count;
        // Fan width = one card plus a step per other card, shrunk to fit when needed
        float stepFactor = 1 - GachaConfig.ArcOverlap;
        float fanWidth = SizeConstants.CardDefaultSize.X * (1 + stepFactor * (count - 1));
        float scale = Mathf.Min(GachaConfig.ArcCardScale, GachaConfig.ArcMaxWidth / fanWidth);
        // The step is an arc length, so the cards keep their spacing however round the arc is
        float angleStep = SizeConstants.CardDefaultSize.X * scale * stepFactor / GachaConfig.ArcRadius;
        var dealFrom = Stage.Size / 2;
        var arcCenter = dealFrom + new Vector2(0, GachaConfig.ArcOffsetY + GachaConfig.ArcRadius);

        var timing = GachaConfig.ArcDeal;
        var tween = NewTween().SetParallel();
        for(int i = 0; i < count; i++)
        {
            var view = TappableCard.CreateBadged(CardOf(cards[i].CardId), scale);
            var slot = GachaCardSlot.Create(cards[i], view, sleeve, game, CardAuraScale);
            // A held press reveals too, not only a tap
            view.Pressed += () => OnSlotPressed(slot);
            view.LongPressed += () => OnSlotPressed(slot);

            float angle = (i - (count - 1) / 2f) * angleStep;
            var restCenter = arcCenter + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * GachaConfig.ArcRadius;
            slot.RestPosition = restCenter - slot.Size / 2;
            slot.RestRotation = angle;

            slot.Position = dealFrom - slot.Size / 2;
            slot.Scale = Vector2.Zero;
            Stage.AddChild(slot);
            slots.Add(slot);

            float delay = timing.Delay + timing.Stagger * i;
            tween.TweenCallback(Callable.From(() => PlayCue(GachaCue.CardDealt, null))).SetDelay(delay);
            Ease(tween.TweenProperty(slot, "position", slot.RestPosition, timing.Duration).SetDelay(delay), timing);
            Ease(tween.TweenProperty(slot, "rotation", angle, timing.Duration).SetDelay(delay), timing);
            Ease(tween.TweenProperty(slot, "scale", Vector2.One, timing.Duration).SetDelay(delay), timing);
        }
        await Await(tween);
    }

    private async Task PlayLateHits()
    {
        foreach(var slot in slots.Where(slot => slot.PackCard.LateHitFrom is not null))
        {
            var timing = GachaConfig.LateHit;
            await Wait(timing.Delay);

            var rarity = slot.PackCard.Rarity;
            PlayCue(GachaCue.LateHit, rarity);
            int place = slot.GetIndex();
            slot.MoveToFront();

            // The card jolts, then lights up in the rarity it really is
            var jolt = NewTween();
            // Half of the time for the turns, however many
            float turnTime = timing.Duration / 2 / JoltTurns;
            float angle = Mathf.DegToRad(JoltAngle);
            for(int i = 0; i < JoltTurns; i++)
            {
                jolt.TweenProperty(slot, "rotation", slot.RestRotation + (i % 2 == 0 ? angle : -angle), turnTime);
            }
            jolt.TweenProperty(slot, "rotation", slot.RestRotation, turnTime);
            jolt.TweenCallback(Callable.From(() => slot.ShowRarity(rarity)));
            jolt.TweenProperty(slot, "scale", Vector2.One * JoltScale, timing.Duration / 6).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            jolt.TweenProperty(slot, "scale", Vector2.One, timing.Duration / 6);
            await Task.WhenAll(Await(jolt), FlashScreen(rarity.Color, timing.Duration / 2));
            Stage.MoveChild(slot, place);
        }
    }
    #endregion

    #region Reveal
    private async void OnSlotPressed(GachaCardSlot slot)
    {
        if(busy || result is null) return;
        if(arranged.Count > 0) LookAt(slot);
        if(slot.Revealed) return;
        await RevealThenFinish(() => Reveal(slot));
    }

    /// <summary>Turns up the cards that are left: the plain ones in a wave, then the hits one by one, the best last.</summary>
    public async void RevealAll()
    {
        if(busy || result is null) return;
        RevealAllButton.Hide();
        await RevealThenFinish(async () =>
        {
            var left = slots.Where(slot => !slot.Revealed).ToLookup(IsHit);
            var timing = GachaConfig.Flip;
            await Task.WhenAll(left[false].Select((slot, i) => Flip(slot, timing with { Delay = timing.Delay + timing.Stagger * i })));
            foreach(var slot in left[true].OrderBy(slot => slot.PackCard.Rarity.Tier).ToList()) await Reveal(slot);
        });
    }

    private async Task RevealThenFinish(Func<Task> reveal)
    {
        busy = true;
        try
        {
            await reveal();
        }
        finally
        {
            // The cards an error left face down can still be pressed
            busy = false;
            Hurryable(false);
            if(slots.Any(slot => !slot.Revealed)) RevealAllButton.Show();
        }
        await ShowResultsWhenDone();
    }

    private bool IsHit(GachaCardSlot slot) => result!.Set.Game.ImpactOf(slot.PackCard.Rarity) > 0;

    private Task Reveal(GachaCardSlot slot) => IsHit(slot) ? Hit(slot) : Flip(slot, GachaConfig.Flip);

    private void TurnUp(GachaCardSlot slot)
    {
        slot.View.FaceUp = true;
        if(slot.PackCard.IsNew) slot.ShowNote(NewText, NewFontSize, NewColor);
    }

    private async Task Flip(GachaCardSlot slot, Transition timing)
    {
        slot.Revealed = true;
        var rarity = slot.PackCard.Rarity;
        bool pops = rarity.Tier > 0;
        var tween = NewTween();
        if(timing.Delay > 0) tween.TweenInterval(timing.Delay);
        tween.TweenProperty(slot, "scale:x", 0f, timing.Duration / 2).SetTrans(timing.Ease.ToTransitionType()).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() =>
        {
            TurnUp(slot);
            PlayCue(GachaCue.Flip, rarity);
        }));
        tween.TweenProperty(slot, "scale", Vector2.One * (pops ? FlipPop : 1), timing.Duration / 2).SetTrans(timing.Ease.ToTransitionType()).SetEase(Tween.EaseType.Out);
        if(pops) tween.TweenProperty(slot, "scale", Vector2.One, timing.Duration / 2).SetTrans(timing.Ease.ToTransitionType()).SetEase(Tween.EaseType.InOut);
        await Await(tween);
    }

    /// <summary>
    /// The card opens with an impact without leaving its place: the rest darkens as it trembles and charges up, it snaps
    /// over, and it lands big in a burst of its rarity's colours that shakes the screen and pushes its neighbours away.
    /// </summary>
    private async Task Hit(GachaCardSlot slot)
    {
        slot.Revealed = true;
        var rarity = slot.PackCard.Rarity;
        float strength = result!.Set.Game.ImpactOf(rarity);
        float time = Mathf.Lerp(WeakestHitTime, 1, strength);
        int place = slot.GetIndex();
        var neighbours = slots.Where(other => other != slot).ToList();

        // Over the dimming and the rays, right where it is
        slot.Reparent(HitCard);
        try
        {
            await ChargeHit(slot, rarity, strength, GachaConfig.HitCharge with { Duration = GachaConfig.HitCharge.Duration * time });
            await LandHit(slot, neighbours, rarity, strength);
            Hurryable(true);
            await Wait(GachaConfig.HitHold * time);
            await SettleHit(slot, neighbours);
        }
        finally
        {
            Hurryable(false);
            slot.Reparent(Stage);
            Stage.MoveChild(slot, place);
            EndHit();
        }
    }

    private async Task ChargeHit(GachaCardSlot slot, Rarity rarity, float strength, Transition timing)
    {
        PlayCue(GachaCue.HitCharge, rarity);
        var center = slot.RestPosition + slot.Size / 2;
        HitRays.Position = center - HitRays.Size / 2;
        HitRays.RayColors = rarity.Colors;
        HitRing.Position = center - HitRing.Size / 2;
        HitRing.RingColor = rarity.Color;
        HitSparks.Position = center;
        slot.Aura.PivotOffset = slot.Aura.Size / 2;

        var charge = NewTween().SetParallel();
        Ease(charge.TweenProperty(HitDim, "modulate:a", HitDimAlpha * strength, timing.Duration), timing);
        Ease(charge.TweenProperty(slot, "scale", Vector2.One * ChargeScale, timing.Duration), timing);
        Ease(charge.TweenProperty(slot.Aura, "scale", Vector2.One * ChargeGlow, timing.Duration), timing);
        Ease(charge.TweenMethod(Callable.From<float>(value => HitRays.Intensity = value), 0f, ChargeRays * strength, timing.Duration), timing);
        await Task.WhenAll(Await(charge), Shake(slot, ChargeTremble * strength, timing.Duration, ChargeTrembles, grows: true));
    }

    private async Task LandHit(GachaCardSlot slot, IReadOnlyList<GachaCardSlot> neighbours, Rarity rarity, float strength)
    {
        var turn = NewTween();
        Ease(turn.TweenProperty(slot, "scale:x", 0f, GachaConfig.HitTurn.Duration), GachaConfig.HitTurn);
        await Await(turn);

        TurnUp(slot);
        PlayCue(GachaCue.HitImpact, rarity);
        HitSparks.ColorInitialRamp = new Gradient { Colors = rarity.Colors, Offsets = [.. rarity.Colors.Select((_, i) => (float)i / rarity.Colors.Length)] };
        HitSparks.SpeedScale = 1;
        HitSparks.Restart();

        float scale = Mathf.Lerp(WeakestHitScale, HitScale, strength);
        var (landing, burst) = (GachaConfig.HitImpact, GachaConfig.HitBurst);
        var impact = NewTween().SetParallel();
        Ease(impact.TweenProperty(slot, "scale", Vector2.One * scale, landing.Duration), landing);
        Ease(impact.TweenProperty(slot, "position", InsideStage(slot, scale), landing.Duration), burst);
        Ease(impact.TweenMethod(Callable.From<float>(value => HitRays.Intensity = value), HitRays.Intensity, strength, burst.Duration), burst);
        Ease(impact.TweenMethod(Callable.From<float>(value => HitRing.Progress = value), 0f, 1f, burst.Duration), burst);
        foreach(var other in neighbours)
        {
            var away = other.RestPosition - slot.RestPosition;
            float cardsAway = Mathf.Abs(slots.IndexOf(other) - slots.IndexOf(slot));
            Ease(impact.TweenProperty(other, "position", other.RestPosition + away.Normalized() * slot.Size.X * HitPush * strength / cardsAway, landing.Duration), landing);
        }
        await Task.WhenAll(Await(impact), Shake(Shaken, HitShake * strength, burst.Duration, ShakeMoves, fades: true), FlashScreen(rarity.Color, burst.Duration));
    }

    private async Task SettleHit(GachaCardSlot slot, IReadOnlyList<GachaCardSlot> neighbours)
    {
        var timing = GachaConfig.HitSettle;
        var settle = NewTween().SetParallel();
        Ease(settle.TweenProperty(HitDim, "modulate:a", 0f, timing.Duration), timing);
        Ease(settle.TweenMethod(Callable.From<float>(value => HitRays.Intensity = value), HitRays.Intensity, 0f, timing.Duration), timing);
        Ease(settle.TweenProperty(slot.Aura, "scale", Vector2.One, timing.Duration), timing);
        Ease(settle.TweenProperty(slot, "scale", Vector2.One, timing.Duration), timing);
        foreach(var each in neighbours.Append(slot)) Ease(settle.TweenProperty(each, "position", each.RestPosition, timing.Duration), timing);
        await Await(settle);
    }

    /// <summary>Where the slot rests, moved no more than it takes for its card to stay on the screen at <paramref name="scale"/>.</summary>
    private Vector2 InsideStage(GachaCardSlot slot, float scale)
    {
        var (sin, cos) = (Mathf.Abs(Mathf.Sin(slot.RestRotation)), Mathf.Abs(Mathf.Cos(slot.RestRotation)));
        var half = new Vector2(slot.Size.X * cos + slot.Size.Y * sin, slot.Size.X * sin + slot.Size.Y * cos) / 2 * scale + Vector2.One * HitMargin;
        var center = slot.RestPosition + slot.Size / 2;
        return center.Clamp(half, (Stage.Size - half).Max(half)) - slot.Size / 2;
    }

    private void EndHit()
    {
        HitDim.Modulate = HitDim.Modulate with { A = 0 };
        HitRays.Intensity = 0;
        HitRing.Progress = 0;
        Shaken.Position = Vector2.Zero;
    }
    #endregion

    #region Results
    private async Task ShowResultsWhenDone()
    {
        if(result is null || slots.Any(slot => !slot.Revealed)) return;
        RevealAllButton.Hide();

        await Arrange();
        ResultsSummary.Text = string.Format(SpentText, result.TicketsSpent) + (result.DustTickets > 0 ? string.Format(DustBackText, result.DustTickets) : string.Empty);
        Results.Show();
    }

    /// <summary>The cards go from the arc to rows in the scene's %CardsRoom, the best rarity first.</summary>
    private async Task Arrange()
    {
        busy = true;
        var ordered = slots.OrderByDescending(slot => slot.PackCard.Rarity.Tier).ToList();
        var card = slots[0].Size;
        int rows = Mathf.CeilToInt((float)ordered.Count / CardsPerRow);
        // As big as fits, both ways
        float scale = Mathf.Min(CardsRoom.Size.X / (card.X * (CardsPerRow + CardGap * (CardsPerRow - 1))), CardsRoom.Size.Y / (card.Y * rows * (1 + NotesRoom)));
        var cell = card * new Vector2(1 + CardGap, 1 + NotesRoom) * scale;
        var center = CardsRoom.Position + CardsRoom.Size / 2;

        var timing = GachaConfig.Arrange;
        Hurryable(true);
        var tween = NewTween().SetParallel();
        int next = 0;
        for(int row = 0; row < rows; row++)
        {
            // Rows as even as can be, the longer ones on top
            int inRow = ordered.Count / rows + (row < ordered.Count % rows ? 1 : 0);
            for(int column = 0; column < inRow; column++, next++)
            {
                var slot = ordered[next];
                var place = center + new Vector2(column - (inRow - 1) / 2f, row - (rows - 1) / 2f) * cell;
                float delay = timing.Delay + timing.Stagger * next;
                Ease(tween.TweenProperty(slot, "position", place - slot.Size / 2, timing.Duration).SetDelay(delay), timing);
                Ease(tween.TweenProperty(slot, "rotation", 0f, timing.Duration).SetDelay(delay), timing);
                Ease(tween.TweenProperty(slot, "scale", Vector2.One * scale, timing.Duration).SetDelay(delay), timing);
                tween.TweenCallback(Callable.From(() => PlayCue(GachaCue.CardDealt, null))).SetDelay(delay);
            }
        }
        await Await(tween);
        Hurryable(false);

        foreach(var slot in ordered) slot.ShowCaption(CaptionOf(slot.PackCard, slot.PackCard.Rarity.Id), CaptionFontSize, slot.PackCard.Rarity.Color, CaptionWidth);
        arranged = ordered;
        busy = false;
    }

    private string CaptionOf(PackCard card, string rarity)
    {
        var notes = new List<string>();
        if(card.LateHitFrom is not null) notes.Add(LateHitText);
        if(card.IsBoxPrize) notes.Add(BoxPrizeText);
        if(card.DustedCopies > 0) notes.Add(string.Format(DustedText, card.DustTickets));
        return rarity + (notes.Count > 0 ? NotesGap + string.Join(NoteSeparator, notes) : string.Empty);
    }

    private void LookAt(GachaCardSlot slot)
    {
        looked = slot;
        CardView.Show(slot.View.Card, CaptionOf(slot.PackCard, slot.PackCard.Rarity.Name), slot.PackCard.Rarity.Color);
    }

    private void StepCard(int step)
    {
        int next = arranged.ToList().IndexOf(looked!) + step;
        if(next >= 0 && next < arranged.Count) LookAt(arranged[next]);
    }

    private void Close()
    {
        Reset();
        Hide();
        result = null;
        Finished?.Invoke();
    }
    #endregion

    #region Helpers
    private CardBase CardOf(string cardId) => CardSource is { } source ? source(cardId) : result!.Set.Game.Cards(DataManager.Get(this).Decks).CardOf(cardId);

    private void PlayCue(GachaCue cue, Rarity? rarity)
    {
        CuePlayed?.Invoke(cue, rarity);

        if(GetStream(cue, rarity) is AudioStream stream)
        {
            var voice = voices.Find(voice => !voice.Playing) ?? voices[0];
            voice.Stream = stream;
            voice.Play();
        }

        var effect = GachaConfig.EffectName(cue, rarity);
        if(EffectsPlayer.HasAnimation(effect)) EffectsPlayer.Play(effect);
        else if(EffectsPlayer.HasAnimation(GachaConfig.EffectName(cue, null))) EffectsPlayer.Play(GachaConfig.EffectName(cue, null));
    }

    private AudioStream? GetStream(GachaCue cue, Rarity? rarity)
    {
        string key = GachaConfig.EffectName(cue, rarity);
        if(streams.TryGetValue(key, out var cached)) return cached;

        var sfx = result!.Set.Game.SfxStreams;
        string? path = (rarity is not null && sfx.TryGetValue((cue, rarity.Id), out var forRarity)) ? forRarity
            : sfx.GetValueOrDefault((cue, null));
        var stream = path is not null && ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null;
        streams[key] = stream;
        return stream;
    }

    private void OnTapped()
    {
        if(tap is { Task.IsCompleted: false }) tap.TrySetResult();
        else if(canHurry) SetSpeed(HurrySpeed);
    }

    /// <summary>Whether a tap hurries what's shown from now on; it starts at the normal speed.</summary>
    private void Hurryable(bool can)
    {
        canHurry = can;
        SetSpeed(1);
    }

    private void SetSpeed(float value)
    {
        speed = value;
        foreach(var tween in playing) tween.SetSpeedScale(value);
    }

    private static void Ease(PropertyTweener tweener, Transition timing) => tweener.SetTrans(timing.Ease.ToTransitionType()).SetEase(timing.Ease.ToEaseType());
    private static void Ease(MethodTweener tweener, Transition timing) => tweener.SetTrans(timing.Ease.ToTransitionType()).SetEase(timing.Ease.ToEaseType());

    /// <summary>Moves <paramref name="target"/> about its place, ever more (<paramref name="grows"/>) or ever less (<paramref name="fades"/>), and leaves it there.</summary>
    private async Task Shake(Control target, float amplitude, float duration, int moves, bool grows = false, bool fades = false)
    {
        var rest = target.Position;
        var tween = NewTween();
        for(int i = 0; i < moves; i++)
        {
            float done = (i + 1f) / moves;
            float reach = amplitude * (grows ? done : fades ? 1 - done : 1);
            var offset = new Vector2((float)GD.RandRange(-reach, reach), (float)GD.RandRange(-reach, reach));
            tween.TweenProperty(target, "position", rest + offset, duration / (moves + 1));
        }
        tween.TweenProperty(target, "position", rest, duration / (moves + 1));
        await Await(tween);
    }

    private async Task FlashScreen(Color color, float duration)
    {
        Flash.Color = color with { A = 0 };
        var tween = NewTween();
        tween.TweenProperty(Flash, "color:a", FlashAlpha, duration * FlashRise);
        tween.TweenProperty(Flash, "color:a", 0f, duration * (1 - FlashRise));
        await Await(tween);
    }

    private async Task WaitForTap(string hint)
    {
        Hurryable(false);
        TapHint.Text = hint;
        TapHint.Show();
        tap = new TaskCompletionSource();
        await tap.Task;
        TapHint.Hide();
    }

    private Task Wait(float seconds)
    {
        var tween = NewTween();
        tween.TweenInterval(seconds);
        return Await(tween);
    }

    /// <summary>A tween a tap can hurry, to be awaited with <see cref="Await"/>.</summary>
    private Tween NewTween()
    {
        var tween = CreateTween();
        tween.SetSpeedScale(speed);
        playing.Add(tween);
        return tween;
    }

    private async Task Await(Tween tween)
    {
        await ToSignal(tween, Tween.SignalName.Finished);
        playing.Remove(tween);
    }
    #endregion
}
