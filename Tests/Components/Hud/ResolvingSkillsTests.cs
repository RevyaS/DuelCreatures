using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;
using GdUnit4;
using static ComponentTestBase;

namespace ComponentTests.Hud;

/// <summary>Whose skill shows as the one asking.</summary>
[TestSuite]
public sealed class ResolvingSkillsTests
{
    sealed class TestSkill : ISkill;

    static CardBase NewCard(string name) => new YuGiOhNormalMonsterCard(4, name, "TEST", YuGiOhAttribute.DARK, [], 1000, 1000, [ MonsterType.EFFECT ]);

    // The suite's tests share one instance of this class
    ResolvingSkills skills = null!;
    readonly CardBase own = NewCard("Own"), other = NewCard("Other");

    [BeforeTest]
    public void StartFresh() => skills = new();

    // The opponent's effect asking the player shows while it asks, then the player's own again
    [TestCase]
    public async Task ShowsWhoAsks()
    {
        skills.Started(own, new TestSkill());
        await skills.Asking(new CardPlayQuestionSource(null!, other), () =>
        {
            Same(other, skills.Current?.Card, "while the other card asks");
            Check(skills.IsAsking, "it isn't asking");
            return Task.FromResult(true);
        });
        Same(own, skills.Current?.Card, "once answered");
        Check(!skills.IsAsking, "it's still asking");
    }

    // A question that doesn't say who asks keeps the skill being used
    [TestCase]
    public async Task KeepsTheSkillBeingUsed()
    {
        var skill = new TestSkill();
        skills.Started(own, skill);
        await skills.Asking(null, () =>
        {
            Same(own, skills.Current?.Card, "while asking");
            return Task.FromResult(true);
        });
        skills.Finished(skill);
        Check(skills.Current is null, "a finished skill still shows");
    }
}
