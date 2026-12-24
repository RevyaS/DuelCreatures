using DuelCreatures.Data;
using Godot;

/// <summary>A pulled card in the opening's arc: the card (face down until revealed) over a glow of the rarity it shows.</summary>
public partial class GachaCardSlot : Control
{
    public PackCard PackCard { get; private set; } = null!;
    public TappableCard View { get; private set; } = null!;
    public RarityAura Aura { get; private set; } = null!;
    public bool Revealed { get; set; }

    public Vector2 RestPosition { get; set; }
    public float RestRotation { get; set; }

    /// <summary>The slot of <paramref name="packCard"/>, its glow <paramref name="auraScale"/> times the card's size.</summary>
    public static GachaCardSlot Create(PackCard packCard, TappableCard view, SleeveInfo sleeve, float auraScale)
    {
        var slot = new GachaCardSlot();
        slot.Initialize(packCard, view, sleeve, auraScale);
        return slot;
    }

    private void Initialize(PackCard packCard, TappableCard view, SleeveInfo sleeve, float auraScale)
    {
        PackCard = packCard;
        View = view;
        Size = view.CustomMinimumSize;
        PivotOffset = Size / 2;
        MouseFilter = MouseFilterEnum.Ignore;

        Aura = new RarityAura { Size = Size * auraScale, Position = Size * (1 - auraScale) / 2 };
        ShowRarity(packCard.ShownRarity);
        AddChild(Aura);

        View.Sleeve = sleeve;
        View.FaceUp = false;
        AddChild(View);
    }

    // Commons don't glow, so the hits stand out
    public void ShowRarity(Rarity rarity)
    {
        Aura.SetRarity(rarity);
        Aura.Intensity = rarity.Tier == 0 ? 0 : 0.5f + 0.5f * rarity.Tier / GachaConfig.Rarities[^1].Tier;
    }
}
