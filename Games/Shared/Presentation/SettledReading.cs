using System;
using System.Threading.Tasks;
using ArC.CardGames.Flow;

/// <summary>
/// A value of the game shown on the board that has no event of its own (life points, a power with every effect on it):
/// it's read each time the game settles, and shown in step with the board. The component using it says only what to read
/// and how to show it, and disposes it when it leaves.
/// </summary>
public sealed class SettledReading : IDisposable
{
    readonly EventBus eventBus;
    readonly Action<SettledReading> read;
    bool disposed;

    private SettledReading(EventBus eventBus, Action<SettledReading> read)
    {
        this.eventBus = eventBus;
        this.read = read;
        eventBus.Settled += OnSettled;
    }

    /// <summary>
    /// Reads with <paramref name="read"/> whenever <paramref name="eventBus"/>'s game settles, then shows what was read
    /// with <paramref name="show"/> once the board gets there, which waits for it. Without a <paramref name="presentation"/>
    /// it shows right away. Every reading is shown, also an unchanged one: the card showing it may be a new one.
    /// </summary>
    public static SettledReading Of<T>(EventBus eventBus, PresentationContext? presentation, Func<T> read, Func<T, Task> show)
        => new(eventBus, reading =>
        {
            // Read now: the game runs ahead of what is shown
            var value = read();
            presentation.Present(() => reading.disposed ? Task.CompletedTask : show(value));
        });

    /// <inheritdoc cref="Of{T}(EventBus, PresentationContext?, Func{T}, Func{T, Task})"/>
    public static SettledReading Of<T>(EventBus eventBus, PresentationContext? presentation, Func<T> read, Action<T> show)
        => Of(eventBus, presentation, read, value =>
        {
            show(value);
            return Task.CompletedTask;
        });

    /// <summary>Reads now too, for a change known before the game settles.</summary>
    public void Read() => read(this);

    private Task OnSettled()
    {
        Read();
        return Task.CompletedTask;
    }

    /// <summary>Stops reading; what was read and not shown yet isn't shown any more.</summary>
    public void Dispose()
    {
        if(disposed) return;
        disposed = true;
        eventBus.Settled -= OnSettled;
    }
}
