using System;
using GdUnit4;
using Godot;

namespace ComponentTests.Board;

/// <summary>What a node follows ends when it follows something else, and when it leaves the tree.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class WhileInTreeTests : ComponentTestBase
{
    sealed class Ends : IDisposable
    {
        public int Times { get; private set; }
        public void Dispose() => Times++;
    }

    [TestCase]
    public void EndsWithTheNextOneAndWithTheNode()
    {
        var node = new Node();
        Stage.AddChild(node);
        var following = new WhileInTree();
        var (first, second, third) = (new Ends(), new Ends(), new Ends());

        following.Follow(node, first);
        following.Follow(node, second);
        Same(1, first.Times, "the first one ended by the second");
        Same(0, second.Times, "the second one ended early");

        Stage.RemoveChild(node);
        Same(1, second.Times, "the second one ended by leaving the tree");

        Stage.AddChild(node);
        following.Follow(node, third);
        Stage.RemoveChild(node);
        Same(1, first.Times, "the first one ended once");
        Same(1, second.Times, "the second one ended once");
        Same(1, third.Times, "one followed after coming back");
        node.Free();
    }
}
