using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.Common.Attributes;
using Godot;

/// <summary>
/// A Hololive card: a member's Level and HP in the scene's face texts (%Level, %HP), hidden on other cards, and the
/// cheers attached to it, one <see cref="CheerPill"/> per colour (<see cref="ShowCheers"/>; a card off the stage has none).
/// </summary>
[Tool]
public partial class HololiveCardComponent : Card
{
    CardFaceText Level = null!, HP = null!;
    List<CheerPill> pills = [];
    IReadOnlyList<CheerCard> cheers = [];

    protected override void FindNodes()
    {
        base.FindNodes();
        Level = GetNode<CardFaceText>($"%{nameof(Level)}");
        HP = GetNode<CardFaceText>($"%{nameof(HP)}");
        pills = this.Descendants<CheerPill>().ToList();
    }

    /// <summary>Shows <paramref name="attached"/>, the cheers attached to this member now, counted by colour.</summary>
    public void ShowCheers(IReadOnlyList<CheerCard> attached)
    {
        cheers = attached;
        Render();
    }

    protected override void ShowFace(CardBase card)
    {
        var member = card as HololiveMemberCard;
        Level.Show(member?.Level.GetEnumName());
        HP.Show(member?.HP);
        foreach(var pill in pills) pill.Show(cheers.Count(cheer => cheer.Type == pill.CheerColor));
    }
}
