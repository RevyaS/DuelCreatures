using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Vanguard;

/// <summary>A skill being used: the effect lies on its card, however that's turned, its thin frame ahead of its thick one, and is gone after.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class SkillActivationTests : ComponentTestBase
{
    [TestCase]
    public async Task TheFramesComeOutOfTheCard()
    {
        var activation = GD.Load<PackedScene>("res://Games/Vanguard/HUD/SkillActivation.tscn").Instantiate<SkillActivation>();
        Stage.AddChild(activation);
        Check(!activation.Visible, "it shows before a skill is used");

        // A rested card of the opponent's, at a board's size
        var card = new Transform2D(-Mathf.Pi / 2, new Vector2(0.2f, 0.2f), 0, new Vector2(300, 400));
        var playing = activation.Play(card);
        var (inner, outer) = (activation.GetNode<Control>("%InnerFrame"), activation.GetNode<Control>("%OuterFrame"));
        Check(activation.Visible && activation.GetGlobalTransform().IsEqualApprox(card), "it isn't on the card");

        await Until(() => inner.Position.X < 0, "the inner frame comes out");
        Check(outer.Modulate.A == 0, "the outer frame shows along with the inner one");
        await Until(() => outer.Modulate.A > 0, "the outer frame comes out");
        await playing;
        Check(!activation.Visible, "it stays after it played");
        Check(outer.Position.X < inner.Position.X, "the outer frame didn't end further out");
    }

    private async Task Until(System.Func<bool> met, string what)
    {
        for(int frame = 0; frame < 120 && !met(); frame++) await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(met(), $"never happened: {what}");
    }
}
