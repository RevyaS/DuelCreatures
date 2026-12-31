using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// YuGiOh's card details: fills the card's values (%Level, %Attack, %Defense, %CardType), their pictures (%Star, %AttributeIcon, %PropertyIcon), and in a game what it's
/// equipped to or with (%Equipped), and whether its effects are negated (%Negated, %NegatedBy saying which). Skills read as printed, keywords
/// linked (PrintedTextInterpreter, SkillListPart), with <see cref="Icons"/>; one with no text written reads its name when it can be used. A Set
/// card is activated with the details' Activate command and a spell from the hand by dropping it on a zone
/// (YuGiOhMainPhaseStrategy).
/// </summary>
public partial class YuGiOhCardDetails : CardDetailsView
{
    [Export] public string LevelLabel { get; set; } = "Level";
    [Export] public string RankLabel { get; set; } = "Rank";
    [Export] public string SpellSuffix { get; set; } = "Spell";
    [Export] public string TrapSuffix { get; set; } = "Trap";

    [Export] public string AlternativeSummonLabel { get; set; } = "Alternative Summon";
    /// <summary>What an Extra Deck monster's materials read as: {0} is the materials (e.g. "Materials: 2 Level 4 monsters").</summary>
    [Export] public string MaterialsFormat { get; set; } = "Materials: {0}";

    /// <summary>An equipped card's line: {0} is the monster it's equipped to.</summary>
    [Export] public string EquippedToFormat { get; set; } = "Equipped to {0}";
    /// <summary>A monster's line: {0} is the cards equipped to it.</summary>
    [Export] public string EquippedWithFormat { get; set; } = "Equipped with {0}";

    /// <summary>The icons in skill texts (SkillTags.tres).</summary>
    [Export] public SkillTags? Icons { get; set; }

    protected override ITextIcons TextIcons => Icons ?? throw new InvalidOperationException($"{GetPath()}: set {nameof(Icons)} (SkillTags.tres)");

    protected override ISkillTextInterpreter SkillText => PrintedTextInterpreter.Instance;

    // A monster's own ways to be Special Summoned, as rows (an Xyz Monster's are its Xyz Summon command's)
    public override IEnumerable<DetailAction> ActionsOf(CardDetail detail)
    {
        IEnumerable<AlternativeSummon> summons = detail.Card switch
        {
            YuGiOhNormalMonsterCard normal => normal.AlternativeSummons,
            YuGiOhFusionMonsterCard fusion => fusion.AlternativeSummons,
            _ => [],
        };
        return summons.Select(summon => new DetailAction(new AlternativeSummonSkill(summon), summon.Text, AlternativeSummonLabel));
    }

    // An Xyz Monster's materials
    public override IEnumerable<CardBase> AttachedTo(CardInPlay card) => card.Attached(YuGiOhAttachments.Materials).Cards;

    protected override void ShowValues(CardDetail detail)
    {
        var card = detail.Card;
        var monster = card as YuGiOhMonsterCard;
        var level = GetNode<LabelValueContainer>("%Level");
        switch(card)
        {
            case YuGiOhXYZMonsterCard xyz: SetValue(level, xyz.Rank.ToString(), RankLabel); break;
            case IHasLevel monsterWithLevel: SetValue(level, monsterWithLevel.Level.ToString(), LevelLabel); break;
            default: SetValue(level, null); break;
        }
        SetIcon("%Star", YuGiOhIcons.StarOf(card));
        SetIcon("%AttributeIcon", YuGiOhIcons.AttributeOf(card));
        SetIcon("%PropertyIcon", YuGiOhIcons.PropertyOf(card));
        SetValue(GetNode<LabelValueContainer>("%Attack"), monster?.Attack.ToString());
        SetValue(GetNode<LabelValueContainer>("%Defense"), monster?.Defense.ToString());
        SetValue(GetNode<LabelValueContainer>("%Attribute"), monster?.Attribute.ToString());
        SetValue(GetNode<LabelValueContainer>("%CardType"), card switch
        {
            YuGiOhMonsterCard m => string.Join(" / ", m.Types.Select(type => Words(type))),
            YuGiOhSpellCard spell => $"{Words(spell.Property)} {SpellSuffix}",
            YuGiOhTrapCard trap => $"{Words(trap.Property)} {TrapSuffix}",
            _ => null,
        });
        SetValue(GetNode<Label>("%Materials"), MaterialsOf(card) is { } materials ? string.Format(MaterialsFormat, materials) : null);
        SetValue(GetNode<Label>("%Equipped"), EquipsOf(card));
        var negated = NegationsOf(detail);
        GetNode<Control>("%Negated").Visible = negated.Count > 0;
        GetNode<Label>("%NegatedBy").Text = string.Join("\n", negated);
    }

    private void SetIcon(string name, string? path)
    {
        var icon = GetNode<TextureRect>(name);
        icon.Visible = path is not null;
        icon.Texture = YuGiOhIcons.Load(path);
    }

    // Null outside a game, and for a card with no equips
    private string? EquipsOf(CardBase card)
    {
        if(this.DependOn<YuGiOhGameSession?>(null) is not { } session) return null;
        var history = session.Actions.History;
        if(history.FindEquippedMonster(card) is { } monster) return string.Format(EquippedToFormat, monster.Name);
        YuGiOhPlayArea[] areas = [ session.GetCurrentPlayerPlayArea(), session.GetCurrentOpponentPlayArea() ];
        var equips = history.FindCardsEquippedTo(card, areas).Select(zone => zone.Card!.Name).ToList();
        return equips.Count == 0 ? null : string.Format(EquippedWithFormat, string.Join(", ", equips));
    }

    // What negates the card's effects where it is now, each in words; none outside a game
    private IReadOnlyList<string> NegationsOf(CardDetail detail)
    {
        if(this.DependOn<YuGiOhGameSession?>(null) is not { } session) return [];
        if((detail.From ?? session.Game.Board.FindZoneOf(detail.Card)) is not { } zone) return [];
        return detail.AllSkills.OfType<Skill>()
            .SelectMany(skill => session.Actions.Effects.FindNegationsOfEffect(new(detail.Card, zone, skill)))
            .Select(negation => negation.What.Description).Distinct().ToList();
    }

    // An Extra Deck monster's summoning materials, in words; null for any other card
    private static string? MaterialsOf(CardBase card) => card switch
    {
        YuGiOhXYZMonsterCard xyz => XyzMaterials(xyz.Requirements),
        YuGiOhFusionMonsterCard fusion => fusion.Materials.ToString(),
        YuGiOhSynchroMonsterCard synchro => synchro.Materials.ToString(),
        YuGiOhLinkMonsterCard link => link.Materials.Description,
        _ => null,
    };

    private static string XyzMaterials(XYZMaterialRequirement requirement) => requirement switch
    {
        NormalMonsterXYZMaterialRequirement normal => $"{normal.Amount} Level {normal.Level} monsters",
        NamedXYZMaterialRequirement named => $"{named.Amount} \"{named.Name}\"",
        XYZMonsterArchetypeXYZMaterialRequirement archetype => $"{archetype.Amount} Rank {archetype.Rank} \"{Words(archetype.Archetype)}\" Xyz Monsters",
        XyzMonsterXYZMaterialRequirement any => $"{any.Amount} Xyz Monsters",
        _ => $"{requirement.Amount} monsters",
    };
}
