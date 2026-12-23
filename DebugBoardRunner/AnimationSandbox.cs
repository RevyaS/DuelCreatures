using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// Plays every game's animations without a game: run it with F6, pick a game and press an effect. The list comes from
/// <see cref="SandboxGame.Samples"/>. The settings apply from the next animation on; the speed at once.
/// </summary>
public partial class AnimationSandbox : Control
{
    /// <summary>Seconds between two animations played one after the other.</summary>
    [Export] public float PauseBetween { get; set; } = 0.5f;
    [Export] public Vector2 ButtonSize { get; set; } = new(320, 80);
    [Export] public int ButtonFontSize { get; set; } = 26;

    AnimationStage stage = null!;
    OptionButton game = null!;
    Container effects = null!;
    Label status = null!, speedValue = null!;
    Godot.Range cardCount = null!, speed = null!;
    BaseButton hiddenHand = null!, faceDown = null!, loop = null!;

    readonly Dictionary<SandboxGame, IReadOnlyList<CardBase>> cardsOf = [];
    readonly Queue<AnimationSample> queue = new();
    IReadOnlyList<AnimationSample> samples = [];
    bool playing;
    // Counts what was asked for, so an animation still playing isn't looped once something else was
    int asked;
    Exception? failure;

    private SandboxGame Game => SandboxGames.All[game.Selected];

    public override void _Ready()
    {
        stage = GetNode<AnimationStage>("%Stage");
        game = GetNode<OptionButton>("%Game");
        effects = GetNode<Container>("%Effects");
        status = GetNode<Label>("%Status");
        cardCount = GetNode<Godot.Range>("%CardCount");
        speed = GetNode<Godot.Range>("%Speed");
        speedValue = GetNode<Label>("%SpeedValue");
        hiddenHand = GetNode<BaseButton>("%HiddenHand");
        faceDown = GetNode<BaseButton>("%FaceDown");
        loop = GetNode<BaseButton>("%Loop");

        stage.Failed += error => failure = error;
        speed.ValueChanged += _ => ShowSpeed();
        ShowSpeed();
        GetNode<BaseButton>("%PlayAll").Pressed += () => Ask(samples);
        GetNode<BaseButton>("%Stop").Pressed += () => Ask([]);

        foreach(var each in SandboxGames.All) game.AddItem(each.Name);
        game.ItemSelected += _ => ListEffects();
        game.Select(0);
        ListEffects();
    }

    public override void _ExitTree() => Engine.TimeScale = 1;

    private void ShowSpeed()
    {
        Engine.TimeScale = speed.Value;
        speedValue.Text = $"{speed.Value:0.0#}x";
    }

    private void ListEffects()
    {
        Ask([]);
        samples = Game.Samples();
        foreach(var child in effects.GetChildren()) child.QueueFree();
        foreach(var group in samples.GroupBy(sample => sample.Group))
        {
            effects.AddChild(new Label { Text = group.Key });
            var buttons = new HFlowContainer();
            effects.AddChild(buttons);
            foreach(var sample in group)
            {
                var button = new Button { Text = sample.Name, CustomMinimumSize = ButtonSize, ClipText = true, TooltipText = sample.Name };
                button.AddThemeFontSizeOverride("font_size", ButtonFontSize);
                button.Pressed += () => Ask([ sample ]);
                buttons.AddChild(button);
            }
        }
    }

    // Plays these once what's playing is over, instead of what was waiting
    private void Ask(IReadOnlyList<AnimationSample> wanted)
    {
        asked++;
        queue.Clear();
        foreach(var sample in wanted) queue.Enqueue(sample);
        if(!playing) _ = PlayQueue();
    }

    private async Task PlayQueue()
    {
        playing = true;
        while(queue.TryDequeue(out var sample))
        {
            var (request, playedGame) = (asked, Game);
            status.Text = $"{playedGame.Name}: {sample.Name}";
            if(await Play(playedGame, sample) is { } error) status.Text = $"{playedGame.Name}: {sample.Name} failed: {error.Message}";
            if(!IsInsideTree()) return;
            await ToSignal(GetTree().CreateTimer(PauseBetween), SceneTreeTimer.SignalName.Timeout);
            if(!IsInsideTree()) return;
            if(loop.ButtonPressed && request == asked) queue.Enqueue(sample);
        }
        playing = false;
    }

    /// <summary>Plays <paramref name="sample"/> of <paramref name="played"/> on a fresh stage; returns what went wrong, if anything did.</summary>
    public async Task<Exception?> Play(SandboxGame played, AnimationSample sample)
    {
        failure = null;
        stage.CardCount = (int)cardCount.Value;
        stage.HidesHand = hiddenHand.ButtonPressed;
        stage.LandsFaceDown = faceDown.ButtonPressed;
        try
        {
            if(!cardsOf.TryGetValue(played, out var cards)) cardsOf[played] = cards = played.Cards();
            stage.Reset(played, cards);
            await sample.Play(stage);
            await stage.Presenter.WhenIdle();
        }
        catch(Exception error)
        {
            GD.PushError(error.ToString());
            failure = error;
        }
        return failure;
    }
}
