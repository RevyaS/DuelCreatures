using System;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>Shows a player's life points on the <see cref="CountingLabel"/> it's directly under, counting to a new value.</summary>
public partial class LifePoints : Node, IBindable<YuGiOhPlayArea>
{
    readonly WhileInTree following = new();

    public void Bind(YuGiOhPlayArea playArea)
    {
        var label = GetParent() as CountingLabel ?? throw new InvalidOperationException($"{GetPath()}: {nameof(LifePoints)} goes directly under a {nameof(CountingLabel)}");
        var presentation = this.DependOn<PresentationContext>();
        label.Value = playArea.LifePoints;
        following.Follow(this, SettledReading.Of(playArea.EventBus, presentation, () => playArea.LifePoints, lifePoints =>
        {
            if(Presenter.Animates(presentation.Side)) label.CountTo(lifePoints);
            else label.Value = lifePoints;
        }));
    }
}
