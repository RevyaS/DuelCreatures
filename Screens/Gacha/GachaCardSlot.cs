using DuelCreatures.Data;
using Godot;

/// <summary>A pulled card in the opening's arc: the card (face down until revealed) over a glow of the rarity it shows.</summary>
public partial class GachaCardSlot : Control
{
    public PackCard PackCard { get; private set; } = null!;
    public TappableCard View { get; private set; } = null!;
    public RarityAura Aura { get; private set; } = null!;
    public bool Revealed { get; set; }

    GachaGame game = null!;

    public Vector2 RestPosition { get; set; }
    public float RestRotation { get; set; }

    /// <summary>The slot of <paramref name="packCard"/>, its glow <paramref name="auraScale"/> times the card's size.</summary>
    public static GachaCardSlot Create(PackCard packCard, TappableCard view, SleeveInfo sleeve, GachaGame game, float auraScale)
    {
        var slot = new GachaCardSlot();
        slot.Initialize(packCard, view, sleeve, game, auraScale);
        return slot;
    }

    private void Initialize(PackCard packCard, TappableCard view, SleeveInfo sleeve, GachaGame game, float auraScale)
    {
        this.game = game;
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

    /// <summary>Writes <paramref name="text"/> above the card, towards its left: the part its neighbour in the arc doesn't cover.</summary>
    public void ShowNote(string text, int fontSize, Color color)
    {
        var note = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        note.AddThemeFontSizeOverride("font_size", fontSize);
        note.AddThemeColorOverride("font_color", color);
        AddChild(note);
        note.Position = new(Size.X * 0.15f, -note.GetCombinedMinimumSize().Y);
    }

    // Commons don't glow, so the hits stand out
    public void ShowRarity(Rarity rarity)
    {
        Aura.SetRarity(rarity);
        Aura.Intensity = rarity.Tier == 0 ? 0 : 0.5f + 0.5f * rarity.Tier / game.Highest.Tier;
    }
}
