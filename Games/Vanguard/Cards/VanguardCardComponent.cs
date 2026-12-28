using System;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// A Vanguard card: its power and critical (%PowerLabel, %CriticalLabel), or in <see cref="GuardMode"/> its shield
/// (%GuardLabel) instead, in the scene's face texts; its grade (%Grade) and trigger as icons. Power, critical and guard start as
/// printed and can be changed (a guardian's shield with boosts); a unit in play has them on its circle instead. A vanguard in Legion
/// shows as one box with its <see cref="Mate"/> (%Legion), a Protect I with its gift's picture (%GiftFace).
/// </summary>
[Tool]
public partial class VanguardCardComponent : Card
{
    CardFaceText PowerLabel = null!, CriticalLabel = null!, GuardLabel = null!;
    PanelContainer PowerPanel = null!, GradePanel = null!, TriggerPanel = null!;
    TextureRect TriggerRect = null!;
    GradeBadge GradeBadge = null!;
    LegionBox Legion = null!;
    ReferenceRect LegionOutline = null!;
    public override VanguardCard CurrentCard => (VanguardCard)base.CurrentCard;

    private const string TriggerTexturePath = "res://Assets/Vanguard/Cards/Triggers/";

    // Protect I: no card of a set, so it has the gift's picture instead of card art
    bool isGift;

    private VanguardTrigger Trigger { get; set; } = VanguardTrigger.NONE;

    private bool _guardMode;
    /// <summary>Shows the shield instead of power and critical (a guardian, a card picked to guard).</summary>
    public bool GuardMode { get => _guardMode; set { _guardMode = value; Render(); } }

    private int _power;
    public int Power { get => _power; set { _power = value; Render(); } }

    private int _critical;
    public int Critical { get => _critical; set { _critical = value; Render(); } }

    private int _grade;
    public int Grade { get => _grade; set { _grade = value; Render(); } }

    private int _guard;
    public int Guard { get => _guard; set { _guard = value; Render(); } }

    /// <summary>The card it's in Legion with, shown beside it in one box; null when it isn't.</summary>
    public VanguardCard? Mate
    {
        get;
        set
        {
            if(ReferenceEquals(field, value)) return;
            field = value;
            Render();
        }
    }

    protected override void FindNodes()
    {
        base.FindNodes();
        Legion = GetNode<LegionBox>($"%{nameof(Legion)}");
        LegionOutline = GetNode<ReferenceRect>("%Outline");
        PowerLabel = GetNode<CardFaceText>($"%{nameof(PowerLabel)}");
        CriticalLabel = GetNode<CardFaceText>($"%{nameof(CriticalLabel)}");
        GuardLabel = GetNode<CardFaceText>($"%{nameof(GuardLabel)}");
        PowerPanel = GetNode<PanelContainer>($"%{nameof(PowerPanel)}");
        GradePanel = GetNode<PanelContainer>($"%{nameof(GradePanel)}");
        TriggerPanel = GetNode<PanelContainer>($"%{nameof(TriggerPanel)}");
        GradeBadge = GetNode<GradeBadge>("%Grade");
        TriggerRect = GetNode<TextureRect>($"%{nameof(TriggerRect)}");
    }

    // The face panels show while one of their texts has a value: power or shield, by GuardMode
    protected override void ShowFace(CardBase card)
    {
        PowerLabel.Show(GuardMode ? null : Power);
        CriticalLabel.Show(GuardMode ? null : Critical);
        GuardLabel.Show(GuardMode ? Guard : null);
    }

    // The icons: images, not face texts
    protected override void RenderCore()
    {
        base.RenderCore();
        RenderLegion();
        GetNode<Control>("%GiftFace").Visible = isGift && IsFront;
        GradePanel.Visible = IsFront && ShowsStats;
        GradeBadge.Show(Grade);

        TriggerPanel.Visible = IsFront && ShowsStats && Trigger != VanguardTrigger.NONE;
        if(TriggerPanel.Visible) TriggerRect.Texture = ResourceLoader.Load<Texture2D>(TriggerTexturePath + Trigger switch
        {
            VanguardTrigger.DRAW => "Draw.png",
            VanguardTrigger.CRITICAL => "Critical.png",
            VanguardTrigger.HEAL => "Heal.png",
            VanguardTrigger.STAND => "Stand.png",
            _ => throw new NotImplementedException($"No icon for the {Trigger} trigger")
        });
    }

    private void RenderLegion()
    {
        if(Mate is null || !IsFront)
        {
            Legion.Visible = false;
            return;
        }
        Legion.Show(Texture, CardStyles.For(Mate).ArtOf(Mate), FaceColorValue);
        // The outline goes around both: the base class puts it around the card at each render
        LegionOutline.OffsetLeft -= Legion.Overhang;
        LegionOutline.OffsetRight += Legion.Overhang;
    }

    public override void LoadCard(CardBase card)
    {
        var vgcard = (VanguardCard)card;
        _power = vgcard.Power;
        _critical = vgcard.Critical;
        _grade = vgcard.Grade;
        _guard = vgcard.Guard;
        Trigger = vgcard.Trigger;
        isGift = card is ProtectCard;
        base.LoadCard(card);
    }

    public override Card CreateClone()
    {
        var card = (VanguardCardComponent)CardScenes.Create(CurrentCard);
        card.GuardMode = GuardMode;
        card.Mate = Mate;
        return card;
    }
}
