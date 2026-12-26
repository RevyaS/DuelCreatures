using ArC.CardGames.Components;
using ArC.CardGames.WeissSchwarz;
using Godot;
using System;
using System.Linq;

public partial class WeissSchwarzCardComponent : Card
{
    private const string TriggerTexturePath = "res://Assets/WeissSchwarz/Triggers/";
    // How a skill's printed text marks it as usable in the counter step
    private const string CounterKeyword = "[COUNTER]";

    CardFaceText PowerLabel = null!, SoulLabel = null!, LevelLabel = null!, CostLabel = null!;
    CardFaceIcon TriggerRect = null!, BackupRect = null!;
    public override WeissSchwarzCard CurrentCard => (WeissSchwarzCard)base.CurrentCard;

    protected override void FindNodes()
    {
        base.FindNodes();
        PowerLabel = GetNode<CardFaceText>($"%{nameof(PowerLabel)}");
        SoulLabel = GetNode<CardFaceText>($"%{nameof(SoulLabel)}");
        LevelLabel = GetNode<CardFaceText>($"%{nameof(LevelLabel)}");
        CostLabel = GetNode<CardFaceText>($"%{nameof(CostLabel)}");
        TriggerRect = GetNode<CardFaceIcon>($"%{nameof(TriggerRect)}");
        BackupRect = GetNode<CardFaceIcon>($"%{nameof(BackupRect)}");
    }

    protected override void ShowFace(CardBase card)
    {
        var weissCard = ( WeissSchwarzCard)card;
        var character = card as WeissSchwarzCharacterCard;
        var eventCard = card as WeissSchwarzEventCard;

        LevelLabel.Show(character?.Level ?? eventCard?.Level);
        CostLabel.Show(character?.Cost ?? eventCard?.Cost);
        PowerLabel.Show(character?.Power);
        SoulLabel.Show(character?.Soul);

        // The counter mark: a [COUNTER] event, or a character with a [COUNTER] skill (a backup)
        BackupRect.Show(eventCard?.Effect?.Timing is Counter
            || character?.Skills.Any(skill => skill.Text?.ToString().Contains(CounterKeyword) == true) == true);

        TriggerRect.Show(ResourceLoader.Load<Texture2D>(TriggerTexturePath + weissCard.Trigger switch
        {
            WeissSchwarzTrigger.NONE => "none.png",
            WeissSchwarzTrigger.SOUL => "soul.png",
            WeissSchwarzTrigger.CHOICE => "choice.png",
            WeissSchwarzTrigger.COMEBACK => "door.png",
            WeissSchwarzTrigger.GATE => "gate.png",
            _ => throw new NotImplementedException($"No icon for the {weissCard.Trigger} trigger")
        }));
    }
}
