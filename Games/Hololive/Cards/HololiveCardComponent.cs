using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.Common.Attributes;
using Godot;

/// <summary>
/// A Hololive card: a member's Level and HP in the scene's face texts (%Level, %HP), hidden on other cards, the
/// cheers attached to it, one <see cref="CheerPill"/> per colour, the damage on it (%Damage, a DamageBadge) and its Arts+ (%ArtsPlus, an ArtsPlusMark). On the
/// stage it shows the member's state there (<see cref="ShowInPlay"/>: its HP with effects, its cheers, its Arts+, its damage, a
/// rise dropping a counter onto the badge); elsewhere its printed HP and none of the others.
/// </summary>
[Tool]
public partial class HololiveCardComponent : Card
{
    CardFaceText Level = null!, HP = null!;
    List<CheerPill> pills = [];
    DamageBadge Damage = null!;
    ArtsPlusMark ArtsPlus = null!;
    MemberState? inPlay;

    protected override void FindNodes()
    {
        base.FindNodes();
        Level = GetNode<CardFaceText>($"%{nameof(Level)}");
        HP = GetNode<CardFaceText>($"%{nameof(HP)}");
        pills = this.Descendants<CheerPill>().ToList();
        Damage = GetNode<DamageBadge>($"%{nameof(Damage)}");
        ArtsPlus = GetNode<ArtsPlusMark>($"%{nameof(ArtsPlus)}");
    }

    public void ShowInPlay(MemberState state)
    {
        // A rise on a member already shown on the stage drops a counter; a first showing just sets it
        var animate = inPlay is not null;
        inPlay = state;
        Render();
        Damage.Show(state.Damage, animate);
    }

    protected override void ShowFace(CardBase card)
    {
        var member = card as HololiveMemberCard;
        Level.Show(member?.Level.GetEnumName());
        HP.Show(member is null ? null : $"{inPlay?.MaxHp ?? member.HP}");
        if(inPlay is null) Damage.Show(0, animate: false);
        ArtsPlus.Show(inPlay?.ArtsPlus ?? 0);
        var cheers = inPlay?.Cheers ?? [];
        foreach(var pill in pills) pill.Show(cheers.Count(cheer => cheer.Type == pill.CheerColor));
    }
}
