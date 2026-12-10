using System.Runtime.CompilerServices;
using Godot;

/// <summary>
/// Card art turned a quarter when it's wider than tall (CardBaseComponent.TurnLandscapeArt). Each art is turned once and
/// shared by every card showing it; upright art is returned as it is.
/// </summary>
public static class TurnedArt
{
    static readonly ConditionalWeakTable<Texture2D, Texture2D> clockwise = new();
    static readonly ConditionalWeakTable<Texture2D, Texture2D> counterclockwise = new();

    public static Texture2D? Of(Texture2D? art, ClockDirection turn)
    {
        if(art is null || art.GetWidth() <= art.GetHeight()) return art;
        var cache = turn == ClockDirection.Clockwise ? clockwise : counterclockwise;
        if(cache.TryGetValue(art, out var turned)) return turned;

        var image = art.GetImage();
        if(image is null) return art;
        if(image.IsCompressed()) image.Decompress();
        image.Rotate90(turn);
        turned = ImageTexture.CreateFromImage(image);
        cache.AddOrUpdate(art, turned);
        return turned;
    }
}
