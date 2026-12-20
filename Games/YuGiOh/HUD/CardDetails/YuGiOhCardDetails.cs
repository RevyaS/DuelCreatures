using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// YuGiOh's card details: fills the card's values (%Level, %Attack, %Defense, %CardType). Skills read as printed, keywords
/// linked (PrintedTextInterpreter, SkillListPart); one with no text written reads its name when it can be used. A Set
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

    protected override void ShowValues(CardDetail detail)
    {
        var card = detail.Card;
        var monster = card as YuGiOhMonsterCard;
        var level = GetNode<LabelValueContainer>("%Level");
        switch(card)
        {
            case YuGiOhXYZMonsterCard xyz: SetValue(level, xyz.Rank.ToString(), RankLabel); break;
            case YuGiOhNormalMonsterCard normal: SetValue(level, normal.Level.ToString(), LevelLabel); break;
            default: SetValue(level, null); break;
        }
        SetValue(GetNode<LabelValueContainer>("%Attack"), monster?.Attack.ToString());
        SetValue(GetNode<LabelValueContainer>("%Defense"), monster?.Defense.ToString());
        SetValue(GetNode<LabelValueContainer>("%CardType"), card switch
        {
            YuGiOhMonsterCard m => string.Join(" / ", m.Types.Select(type => Words(type))),
            YuGiOhSpellCard spell => $"{Words(spell.Property)} {SpellSuffix}",
            YuGiOhTrapCard trap => $"{Words(trap.Property)} {TrapSuffix}",
            _ => null,
        });
    }
}
