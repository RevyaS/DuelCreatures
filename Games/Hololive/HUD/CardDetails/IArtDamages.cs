using ArC.CardGames.Components;
using ArC.CardGames.Hololive;

/// <summary>
/// What the arts of a member on the stage deal now, with effects on them (Arts+, the art's own bonus) but without what depends
/// on the target. Provided by an ancestor (IProvide) in a game; without one, arts show their printed damage.
/// </summary>
public interface IArtDamages
{
    int DamageOf(CardInPlay member, HololiveArt art);
}
