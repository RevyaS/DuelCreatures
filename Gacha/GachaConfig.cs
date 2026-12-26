/// <summary>A moment of a pack's opening that has a sound and an effect.</summary>
public enum GachaCue
{
    AnticipationStep,
    PackBurst,
    CardDealt,
    LateHit,
    Flip,
    HitCharge,
    HitImpact,
}

/// <summary>The timings and places of a pack's opening, the same for every game. A game's rarities, odds and sounds are in <see cref="GachaGames"/>.</summary>
public static class GachaConfig
{
    // One step of the aura climbing a tier, then the pack is cut open and falls away
    public static readonly Transition AnticipationStep = new(0.45f, Easing.EaseInOut);
    public static float AnticipationShake = 6;          // pixels per tier
    public static readonly Transition PackCut = new(0.22f, Easing.EaseIn);
    public static readonly Transition PackBurst = new(0.45f, Easing.EaseIn);

    // Cards fanned out face down in an arc. Each card is ArcCardScale big and covers ArcOverlap of its neighbour's width,
    // the scale only shrinks when the fan would get wider than ArcMaxWidth
    public static readonly Transition ArcDeal = new(0.35f, Easing.BackOut, Stagger: 0.08f);
    public static float ArcCardScale = 0.4f;
    public static float ArcOverlap = 0.3f;              // 0 side by side, 0.5 half covered
    public static float ArcRadius = 1600;               // bigger is flatter
    public static float ArcMaxWidth = 1040;
    public static float ArcOffsetY = 100;               // below the screen's middle

    // A filler card jolting into its upgraded rarity
    public static readonly Transition LateHit = new(0.9f, Easing.EaseOut, Delay: 0.4f);

    // Reveal All flips the plain cards in a wave
    public static readonly Transition Flip = new(0.3f, Easing.EaseInOut, Stagger: 0.09f);

    // A hit opening where it lies: it charges up, snaps over in a burst, stays big for a moment, then settles. The charge
    // and the hold are this long for the highest rarity, shorter for the ones below
    public static readonly Transition HitCharge = new(1.1f, Easing.EaseIn);
    public static readonly Transition HitTurn = new(0.07f, Easing.EaseIn);
    public static readonly Transition HitImpact = new(0.45f, Easing.BackOut);
    public static readonly Transition HitBurst = new(0.7f, Easing.EaseOut);
    public static float HitHold = 1.1f;
    public static readonly Transition HitSettle = new(0.35f, Easing.EaseInOut);

    // Every card is up: they go from the arc to their rows, the best first
    public static readonly Transition Arrange = new(0.4f, Easing.EaseInOut, Delay: 0.5f, Stagger: 0.05f);

    // Effects: the opening scene's EffectsPlayer plays "<cue>_<rarity id>" if it has it, else "<cue>",
    // eg; "HitImpact_RRR" or "LateHit". Add the animations there, nothing is needed in code
    public static string EffectName(GachaCue cue, Rarity? rarity) => rarity is null ? cue.ToString() : $"{cue}_{rarity.Id}";
}
