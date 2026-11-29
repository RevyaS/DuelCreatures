using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.Common.Attributes;
using Godot;

/// <summary>
/// A Hololive card: a member's Level and HP in the scene's face texts (%Level, %HP), hidden on other cards, and the
/// cheers attached to it, one <see cref="CheerPill"/> per colour. On the stage it shows the member's state there
/// (<see cref="ShowInPlay"/>: the HP it has left, its cheers); elsewhere its printed HP and no cheers.
/// </summary>
[Tool]
public partial class HololiveCardComponent : Card
{
    CardFaceText Level = null!, HP = null!;
    List<CheerPill> pills = [];
    MemberState? inPlay;

    protected override void FindNodes()
    {
        base.FindNodes();
        Level = GetNode<CardFaceText>($"%{nameof(Level)}");
        HP = GetNode<CardFaceText>($"%{nameof(HP)}");
        pills = this.Descendants<CheerPill>().ToList();
    }

    /// <summary>Shows <paramref name="state"/>, the member's state on the stage now.</summary>
    public void ShowInPlay(MemberState state)
    {
        inPlay = state;
        Render();
    }

    protected override void ShowFace(CardBase card)
    {
        var member = card as HololiveMemberCard;
        Level.Show(member?.Level.GetEnumName());
        HP.Show(member is null ? null : $"{inPlay?.HpLeft ?? member.HP}/{inPlay?.MaxHp ?? member.HP}");
        var cheers = inPlay?.Cheers ?? [];
        foreach(var pill in pills) pill.Show(cheers.Count(cheer => cheer.Type == pill.CheerColor));
    }
}
