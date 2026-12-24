using System;
using Godot;

/// <summary>
/// What a node follows of a game (an event subscription, a SettledReading) for as long as it's in the tree: following
/// something new, or leaving the tree, ends it. The node then needs no _ExitTree for it.
/// </summary>
public sealed class WhileInTree
{
    IDisposable? following;
    Node? owner;

    /// <summary>Keeps <paramref name="next"/> until <paramref name="node"/> leaves the tree, in place of what it followed before.</summary>
    public void Follow(Node node, IDisposable next)
    {
        End();
        following = next;
        owner = node;
        node.TreeExiting += End;
    }

    /// <summary>Ends what it follows now, if anything.</summary>
    public void End()
    {
        if(owner is not null) owner.TreeExiting -= End;
        owner = null;
        following?.Dispose();
        following = null;
    }
}
