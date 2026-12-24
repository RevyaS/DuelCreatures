using ArC.CardGames.Components;
using Godot;

/// <summary>What the players' status bars have in common, whatever each game counts in its own.</summary>
public static class StatusBarParts
{
    static readonly string[] ButtonStates = [ "normal", "hover", "pressed", "focus", "disabled" ];

    /// <summary>Puts <paramref name="box"/> behind every panel and button under <paramref name="parts"/>: the player's look or the opponent's.</summary>
    public static void Dress(Node parts, StyleBox box)
    {
        foreach(var panel in parts.Descendants<PanelContainer>()) panel.AddThemeStyleboxOverride("panel", box);
        foreach(var button in parts.Descendants<Button>())
        {
            foreach(var state in ButtonStates) button.AddThemeStyleboxOverride(state, box);
            // As bright as the labels beside them
            button.AddThemeColorOverride("font_color", Colors.White);
        }
    }

    /// <summary>Makes pressing <paramref name="button"/> the same as pressing <paramref name="pile"/> on the board <paramref name="driver"/> shows.</summary>
    public static void Presses(this Button button, ICardSpace pile, ArcDriver driver)
        => button.Pressed += () => ((StackZone)driver.ViewOf(pile)).Press();

    /// <summary>
    /// Opens <paramref name="popup"/> beside <paramref name="bar"/>, at <paramref name="button"/>, on the side of the board:
    /// <paramref name="below"/> the opponent's bar, above the player's. A press anywhere else closes it.
    /// </summary>
    public static void OpenBeside(this PopupPanel popup, Control bar, Button button, bool below)
    {
        var size = popup.GetContentsMinimumSize();
        var place = bar.GetGlobalRect();
        var left = Mathf.Clamp(button.GetGlobalRect().Position.X, 0, Mathf.Max(0, place.End.X - size.X));
        popup.Popup(new Rect2I((Vector2I)new Vector2(left, below ? place.End.Y : place.Position.Y - size.Y), (Vector2I)size));
    }
}
