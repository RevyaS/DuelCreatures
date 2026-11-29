using System;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// A Vanguard card: its power and critical (%PowerLabel, %CriticalLabel), or in <see cref="GuardMode"/> its shield
/// (%GuardLabel) instead, in the scene's face texts; its grade and trigger as icons. Power, critical and guard start as
/// printed and are changed by the board (a unit's power with every effect on it, a guardian's shield with boosts).
/// </summary>
[Tool]
public partial class VanguardCardComponent : Card
{
    CardFaceText PowerLabel = null!, CriticalLabel = null!, GuardLabel = null!;
    PanelContainer PowerPanel = null!, GradePanel = null!, TriggerPanel = null!;
    TextureRect TriggerRect = null!, GradeRect = null!;
    public override VanguardCard CurrentCard => (VanguardCard)base.CurrentCard;

    // The power/critical panel, e.g. to pulse it when they change
    public Control StatsPanel => PowerPanel;

    private const string GradeTexturePath = "res://Assets/Vanguard/Grades/";
    private const string TriggerTexturePath = "res://Assets/Vanguard/Triggers/";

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

    protected override void FindNodes()
    {
        base.FindNodes();
        PowerLabel = GetNode<CardFaceText>($"%{nameof(PowerLabel)}");
        CriticalLabel = GetNode<CardFaceText>($"%{nameof(CriticalLabel)}");
        GuardLabel = GetNode<CardFaceText>($"%{nameof(GuardLabel)}");
        PowerPanel = GetNode<PanelContainer>($"%{nameof(PowerPanel)}");
        GradePanel = GetNode<PanelContainer>($"%{nameof(GradePanel)}");
        TriggerPanel = GetNode<PanelContainer>($"%{nameof(TriggerPanel)}");
        GradeRect = GetNode<TextureRect>($"%{nameof(GradeRect)}");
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
        GradePanel.Visible = IsFront;
        GradeRect.Texture = ResourceLoader.Load<Texture2D>(GradeTexturePath + $"fight@grade_icon_0{Grade}.png");

        TriggerPanel.Visible = IsFront && Trigger != VanguardTrigger.NONE;
        if(TriggerPanel.Visible) TriggerRect.Texture = ResourceLoader.Load<Texture2D>(TriggerTexturePath + Trigger switch
        {
            VanguardTrigger.DRAW => "Draw.png",
            VanguardTrigger.CRITICAL => "Critical.png",
            VanguardTrigger.HEAL => "Heal.png",
            VanguardTrigger.STAND => "Stand.png",
            _ => throw new NotImplementedException($"No icon for the {Trigger} trigger")
        });
    }

    public override void LoadCard(CardBase card)
    {
        var vgcard = (VanguardCard)card;
        _power = vgcard.Power;
        _critical = vgcard.Critical;
        _grade = vgcard.Grade;
        _guard = vgcard.Guard;
        Trigger = vgcard.Trigger;
        base.LoadCard(card);
    }

    public override Card CreateClone()
    {
        var card = (VanguardCardComponent)CardScenes.Create(CurrentCard);
        card.GuardMode = GuardMode;
        return card;
    }
}
