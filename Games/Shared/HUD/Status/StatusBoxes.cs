using Godot;

/// <summary>The boxes a player's status bar is made of (its panels and buttons), all in one look: the player's or the opponent's.</summary>
public static class StatusBoxes
{
    static readonly string[] ButtonStates = [ "normal", "hover", "pressed", "focus", "disabled" ];

    /// <summary>Puts <paramref name="box"/> behind every panel and button under <paramref name="parts"/>.</summary>
    public static void Dress(Node parts, StyleBox box)
    {
        foreach(var panel in parts.Descendants<PanelContainer>()) panel.AddThemeStyleboxOverride("panel", box);
        foreach(var button in parts.Descendants<Button>())
        {
            foreach(var state in ButtonStates) button.AddThemeStyleboxOverride(state, box);
        }
    }
}
