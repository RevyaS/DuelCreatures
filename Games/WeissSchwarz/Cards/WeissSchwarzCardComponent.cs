using ArC.CardGames.Components;
using ArC.CardGames.WeissSchwarz;
using Godot;
using System;

public partial class WeissSchwarzCardComponent : Card
{
    private const string TriggerTexturePath = "res://Assets/WeissSchwarz/Triggers/";

    CardFaceText PowerLabel = null!, SoulLabel = null!, LevelLabel = null!, CostLabel = null!;
    TextureRect TriggerRect = null!, BackupRect = null!;
    public override WeissSchwarzCard CurrentCard => (WeissSchwarzCard)base.CurrentCard;

    protected override void FindNodes()
    {
        base.FindNodes();
        PowerLabel = GetNode<CardFaceText>($"%{nameof(PowerLabel)}");
        SoulLabel = GetNode<CardFaceText>($"%{nameof(SoulLabel)}");
        LevelLabel = GetNode<CardFaceText>($"%{nameof(LevelLabel)}");
        CostLabel = GetNode<CardFaceText>($"%{nameof(CostLabel)}");
        TriggerRect = GetNode<TextureRect>($"%{nameof(TriggerRect)}");
        BackupRect = GetNode<TextureRect>($"%{nameof(BackupRect)}");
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

        TriggerRect.Texture = ResourceLoader.Load<Texture2D>(TriggerTexturePath + weissCard.Trigger switch
        {
            WeissSchwarzTrigger.NONE => "none.png",
            WeissSchwarzTrigger.SOUL => "soul.png",
            WeissSchwarzTrigger.RETURN => "choice.png",
            WeissSchwarzTrigger.CHARACTER => "door.png",
            _ => throw new NotImplementedException($"No icon for the {weissCard.Trigger} trigger")
        });
    }
}
