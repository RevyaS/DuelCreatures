using System.Linq;
using Godot;

/// <summary>
/// What a [Tool] component shows in the editor only, so its look can be judged without a game. Nodes it adds have no owner:
/// they're never saved into the scene.
/// </summary>
public static class EditorSample
{
    /// <summary>Whether <paramref name="node"/> should show its sample now: in the editor, once it's ready.</summary>
    public static bool Shows(Node node) => Engine.IsEditorHint() && node.IsNodeReady();

    /// <summary>Removes the sample nodes under <paramref name="node"/>, keeping what the scene itself holds.</summary>
    public static void Clear(Node node)
    {
        foreach(var child in node.GetChildren().Where(child => child.Owner is null))
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
