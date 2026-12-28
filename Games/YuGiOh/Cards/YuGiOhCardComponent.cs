using System;
using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// A YuGiOh card: its frame colour by kind, its Attribute or that it's a spell or a trap (%Attribute), and on a monster its Level
/// (or an Xyz monster's Rank) after its star (%Star), ATK and DEF, in the scene's face texts (%Level, %Attack, %Defense), and a
/// Link Monster's arrows (%LinkArrows). A spell or trap has its property instead (%Property), unless it's a Normal one.
/// </summary>
[Tool]
public partial class YuGiOhCardComponent : Card
{
    CardFaceText Level = null!, Attack = null!, Defense = null!;
    CardFaceIcon Attribute = null!, Property = null!, Star = null!;
    LinkArrows LinkArrows = null!;

    protected override void FindNodes()
    {
        base.FindNodes();
        Level = GetNode<CardFaceText>($"%{nameof(Level)}");
        Attack = GetNode<CardFaceText>($"%{nameof(Attack)}");
        Defense = GetNode<CardFaceText>($"%{nameof(Defense)}");
        Attribute = GetNode<CardFaceIcon>($"%{nameof(Attribute)}");
        Property = GetNode<CardFaceIcon>($"%{nameof(Property)}");
        Star = GetNode<CardFaceIcon>($"%{nameof(Star)}");
        LinkArrows = GetNode<LinkArrows>($"%{nameof(LinkArrows)}");
    }

    public override void LoadCard(CardBase card)
    {
        Color color = card switch
        {
            YuGiOhLinkMonsterCard => Color.Color8(0, 128, 198),
            YuGiOhFusionMonsterCard => Color.Color8(141, 73, 153),
            YuGiOhSynchroMonsterCard => Color.Color8(150, 154, 160),
            YuGiOhXYZMonsterCard => Color.Color8(8, 10, 10),
            YuGiOhRitualMonsterCard => Color.Color8(62, 104, 178),
            YuGiOhNormalMonsterCard => Color.Color8(182, 84, 44),
            YuGiOhSpellCard => Color.Color8(1, 146, 129),
            YuGiOhTrapCard => Color.Color8(170, 24, 118),
            _ => throw new NotImplementedException($"{card.Name} type color is not setup")
        };
        FaceColorValue = color;
        base.LoadCard(card);
    }

    protected override void ShowFace(CardBase card)
    {
        switch(card)
        {
            case YuGiOhXYZMonsterCard xyz: Level.Show(xyz.Rank); break;
            case IHasLevel monster: Level.Show(monster.Level); break;
            default: Level.Show((string?)null); break;
        }
        Star.Show(YuGiOhIcons.Load(YuGiOhIcons.StarOf(card)));
        Attribute.Show(YuGiOhIcons.Load(YuGiOhIcons.AttributeOf(card)));
        Property.Show(YuGiOhIcons.Load(YuGiOhIcons.PropertyOf(card)));
        var stats = card as YuGiOhMonsterCard;
        Attack.Show(stats?.Attack);
        // A Link Monster has no DEF
        Defense.Show(card is YuGiOhLinkMonsterCard ? null : stats?.Defense);
        LinkArrows.Show(card is YuGiOhLinkMonsterCard link ? link.Arrows : []);
    }
}
