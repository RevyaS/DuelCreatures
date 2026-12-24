using System;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// A player's status in one line: deck, a button opening the triggers and sentinels seen so far, Soul Blast and Counter
/// Blast available, and damage. Kept current with the board once bound to a play area. The opponent's has its own
/// colours and leans the other way (<see cref="Opponent"/>).
/// </summary>
[Tool]
public partial class VanguardStatusBar : Control, IBindable<VanguardPlayArea>
{
    readonly record struct Status(int Deck, int SoulBlast, int CounterBlast, int Damage, SeenCards Seen)
    {
        public static Status Of(VanguardPlayArea area)
            => new(area.Deck.Count, area.SoulBlastAvailable, area.CounterBlastAvailable, area.Damage, SeenCards.Of(area));
    }

    /// <summary>The opponent's bar: <see cref="OpponentBox"/>, leaning the other way, its counts opening below it.</summary>
    [Export] public bool Opponent { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the player's bar.</summary>
    [Export] public StyleBox? PlayerBox { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the opponent's bar.</summary>
    [Export] public StyleBox? OpponentBox { get; set { field = value; Render(); } }

    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "0,6,1")] public int SampleDamage { get; set { field = value; Render(); } } = 3;

    IDisposable? reading;

    public override void _Ready()
    {
        Render();
        if(Engine.IsEditorHint()) return;
        GetNode<Button>("%SeenButton").Pressed += OpenSeen;
    }

    public override void _ExitTree() => reading?.Dispose();

    public void Bind(VanguardPlayArea area)
    {
        reading?.Dispose();
        Show(Status.Of(area));
        reading = SettledReading.Of(area.EventBus, this.DependOn<PresentationContext>(), () => Status.Of(area), Show);
    }

    private void Show(Status status)
    {
        GetNode<CountingLabel>("%Deck").CountTo(status.Deck);
        GetNode<CountingLabel>("%SoulBlast").CountTo(status.SoulBlast);
        GetNode<CountingLabel>("%CounterBlast").CountTo(status.CounterBlast);
        GetNode<DamageGauge>("%Damage").Damage = status.Damage;
        GetNode<CountingLabel>("%Critical").Value = status.Seen.Critical;
        GetNode<CountingLabel>("%Draw").Value = status.Seen.Draw;
        GetNode<CountingLabel>("%Stand").Value = status.Seen.Stand;
        GetNode<CountingLabel>("%Heal").Value = status.Seen.Heal;
        GetNode<CountingLabel>("%Sentinel").Value = status.Seen.Sentinel;
    }

    // Beside the bar, on the side of the board; a press anywhere else closes it
    private void OpenSeen()
    {
        var popup = GetNode<PopupPanel>("%Seen");
        var size = popup.GetContentsMinimumSize();
        var bar = GetGlobalRect();
        var left = Mathf.Clamp(GetNode<Button>("%SeenButton").GetGlobalRect().Position.X, 0, Mathf.Max(0, bar.End.X - size.X));
        popup.Popup(new Rect2I((Vector2I)new Vector2(left, Opponent ? bar.End.Y : bar.Position.Y - size.Y), (Vector2I)size));
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        if((Opponent ? OpponentBox : PlayerBox) is { } box)
        {
            foreach(var panel in GetNode("%Parts").Descendants<PanelContainer>()) panel.AddThemeStyleboxOverride("panel", box);
            foreach(var state in new[] { "normal", "hover", "pressed", "focus" }) GetNode<Button>("%SeenButton").AddThemeStyleboxOverride(state, box);
        }
        var gauge = GetNode<DamageGauge>("%Damage");
        gauge.Mirrored = Opponent;
        if(Engine.IsEditorHint()) gauge.Damage = SampleDamage;
    }
}
