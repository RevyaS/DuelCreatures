using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using Godot;

public record PresentationStep(BoardSide Side, Func<Task> Play);

// Plays board updates strictly in the order the game raised them. ArC runs ahead at
// full speed, so handlers must snapshot the game state they need when they enqueue,
// not read it when the step plays. Input prompts wait for WhenIdle().
public class Presenter
{
    readonly Queue<PresentationStep> steps = new();
    readonly List<Task> inFlight = [];
    readonly List<Func<CardBase, bool>> holders = [];
    bool running = false;
    TaskCompletionSource? idle = null;


    /// <summary>A step failed. It was reported, and the next ones still play.</summary>
    public event Action<Exception>? StepFailed;

    // Where each card was last shown, for card flights
    public CardSightings Sightings { get; } = new();

    // Where card flights are drawn; without one, moves just apply their end state
    public CardFlightLayer? Flights { get; set; }

    readonly Dictionary<CardMove, CardPath> paths = [];

    /// <summary>Cards moving as <paramref name="move"/> fly along <paramref name="path"/> instead of straight to where they go.</summary>
    public void UsePath(CardMove move, CardPath path) => paths[move] = path;

    /// <summary>The path cards moving as <paramref name="move"/> fly along (<see cref="UsePath"/>); null: straight.</summary>
    public CardPath? PathOf(CardMove move) => paths.GetValueOrDefault(move);

    // Animations that outlive their step (staggered moves); the queue isn't idle until they end
    public void Track(Task animation)
    {
        inFlight.Add(animation);
    }

    // A location that keeps showing cards the game has already moved on
    // (e.g. the guard zone until the battle ends); those moves wait for it
    public void AddHolder(ICardLocation location)
    {
        holders.Add(card => location.FindCardNode(card) is not null);
    }

    // Same, for cards that aren't shown anywhere yet but will be (e.g. guards the game
    // already sent to the drop zone before saying they were guards)
    public void AddHolder(Func<CardBase, bool> holds)
    {
        holders.Add(holds);
    }

    public bool IsHeld(CardBase card)
    {
        return holders.Any(holds => holds(card));
    }

    public void Enqueue(BoardSide side, Func<Task> play)
    {
        steps.Enqueue(new(side, play));
        if(!running)
        {
            _ = RunAsync();
        }
    }

    // Instant step; runs immediately when nothing is playing
    public void Enqueue(BoardSide side, Action apply)
    {
        Enqueue(side, () =>
        {
            apply();
            return Task.CompletedTask;
        });
    }

    /// <summary>Nothing is playing or waiting to.</summary>
    public bool IsIdle => !running;

    public Task WhenIdle()
    {
        if(!running) return Task.CompletedTask;

        idle ??= new();
        return idle.Task;
    }

    // Whether a step for this side should animate, or just apply its end state
    public static bool Animates(BoardSide side) => PresentationConfig.Animations.Includes(side);

    private void Report(Exception e)
    {
        GD.PushError(e.ToString());
        StepFailed?.Invoke(e);
    }

    private async Task RunAsync()
    {
        running = true;
        while(true)
        {
            while(steps.TryDequeue(out var step))
            {
                try
                {
                    await step.Play();
                }
                catch(Exception e)
                {
                    Report(e);
                }
            }

            if(inFlight.Count == 0) break;

            var animations = inFlight.ToArray();
            inFlight.Clear();
            try
            {
                await Task.WhenAll(animations);
            }
            catch(Exception e)
            {
                Report(e);
            }
        }
        running = false;

        var waiting = idle;
        idle = null;
        waiting?.SetResult();
    }
}

// What a board component needs to present itself: the shared queue and Sfx bus,
// and which side of the board it belongs to
public record PresentationContext(Presenter Presenter, SfxBus Sfx, BoardSide Side);

// Extensions (not instance methods) so they're safe on a null context: components can
// be used before a game is bound, and then simply apply right away
public static class PresentationContextExtensions
{
    public static void Present(this PresentationContext? context, Action apply)
    {
        if(context is null)
        {
            apply();
            return;
        }
        context.Presenter.Enqueue(context.Side, apply);
    }

    public static void Present(this PresentationContext? context, Func<Task> play)
    {
        if(context is null)
        {
            play().ReportErrors();
            return;
        }
        context.Presenter.Enqueue(context.Side, play);
    }

    public static void PlaySfx(this PresentationContext? context, SfxCue cue)
    {
        context?.Sfx.Play(cue, context.Side);
    }
}
