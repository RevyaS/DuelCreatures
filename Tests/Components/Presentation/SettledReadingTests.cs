using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Flow;
using GdUnit4;
using static ComponentTestBase;

namespace ComponentTests.Presentation;

/// <summary>A value without an event of its own is read when the game settles.</summary>
[TestSuite]
public sealed class SettledReadingTests
{
    sealed record SomethingHappened : IGameEvent;

    [TestCase]
    public async Task ReadsWhenTheGameSettles()
    {
        var bus = new EventBus();
        var value = 1;
        List<int> shown = [];
        using var reading = SettledReading.Of(bus, null, () => value, shown.Add);
        Same("", string.Join(",", shown), "shown before anything happened");
        // Changed while the event is handled: only the settled value counts
        bus.Subscribe<SomethingHappened>(_ => { value++; });
        await bus.Publish(new SomethingHappened());
        await bus.Publish(new SomethingHappened());
        Same("2,3", string.Join(",", shown), "shown after two events");
    }

    [TestCase]
    public void ReadsWhenAsked()
    {
        List<int> shown = [];
        using var reading = SettledReading.Of(new EventBus(), null, () => 7, shown.Add);
        reading.Read();
        Same("7", string.Join(",", shown), "shown after an asked reading");
    }

    [TestCase]
    public async Task StopsOnceDisposed()
    {
        var bus = new EventBus();
        List<int> shown = [];
        var reading = SettledReading.Of(bus, null, () => 1, shown.Add);
        reading.Dispose();
        await bus.Publish(new SomethingHappened());
        Same(0, shown.Count, "readings shown after it was disposed");
    }
}
