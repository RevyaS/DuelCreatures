using Godot;

/// <summary>Where a zone writes how many cards it holds, as its number reads: also in a zone lying on its side.</summary>
public enum CountPlace
{
    /// <summary>In the middle, over the cards.</summary>
    Center,
    /// <summary>In the top right corner, so the card under it can be seen.</summary>
    TopRight,
}

/// <summary>Places a zone's count within it.</summary>
public static class CountPlacing
{
    /// <summary>
    /// Turns <paramref name="count"/> by <paramref name="degrees"/> and puts it at <paramref name="place"/> in
    /// <paramref name="zone"/>. Call it each time the zone laid out its children: a container puts them back.
    /// </summary>
    /// <param name="drop">For a corner: how far below the top it starts, in pixels.</param>
    public static void Put(Label count, Control zone, CountPlace place, float degrees, float drop)
    {
        var turn = Mathf.DegToRad(degrees);
        if(place == CountPlace.TopRight)
        {
            var size = count.GetCombinedMinimumSize();
            // The zone as the number reads it: on its side, its width is its height
            var seen = Mathf.Abs(Mathf.Sin(turn)) > 0.5f ? new Vector2(zone.Size.Y, zone.Size.X) : zone.Size;
            var fromCenter = new Vector2(seen.X - size.X / 2, size.Y / 2 + drop) - seen / 2;
            count.Size = size;
            count.Position = zone.Size / 2 + fromCenter.Rotated(turn) - size / 2;
        }
        count.PivotOffset = count.Size / 2;
        count.RotationDegrees = degrees;
    }
}
