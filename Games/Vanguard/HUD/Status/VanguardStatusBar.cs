using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// A player's status in one line: deck, hand size, a button opening the triggers and sentinels seen so far, Soul Blast and Counter
/// Blast available (pressed, they list the soul and the damage), and damage. Kept current with the board once bound to a play area. The opponent's has its own
/// colours and leans the other way (<see cref="Opponent"/>).
/// </summary>
[Tool]
public partial class VanguardStatusBar : Control, IBindable<VanguardPlayArea>
{
    readonly record struct Status(int Deck, int Hand, int SoulBlast, int CounterBlast, int Damage, SeenCards Seen)
    {
        public static Status Of(VanguardPlayArea area)
            => new(area.Deck.Count, area.Hand.Count, area.SoulBlastAvailable, area.CounterBlastAvailable, area.Damage, SeenCards.Of(area));
    }

    /// <summary>The opponent's bar: <see cref="OpponentBox"/>, leaning the other way, its counts opening below it.</summary>
    [Export] public bool Opponent { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the player's bar.</summary>
    [Export] public StyleBox? PlayerBox { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the opponent's bar.</summary>
    [Export] public StyleBox? OpponentBox { get; set { field = value; Render(); } }

    [ExportGroup("Lists")]
    [Export] public string SoulTitle { get; set; } = "Soul";
    [Export] public string DamageTitle { get; set; } = "Damage";
    /// <summary>The title of the opponent's lists; {0} is the zone's.</summary>
    [Export] public string OpponentTitleFormat { get; set; } = "Opponent's {0}";

    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "0,6,1")] public int SampleDamage { get; set { field = value; Render(); } } = 3;

    readonly WhileInTree following = new();

    public override void _Ready()
    {
        Render();
        if(Engine.IsEditorHint()) return;
        GetNode<Button>("%SeenButton").Pressed += () => GetNode<PopupPanel>("%Seen").OpenBeside(this, GetNode<Button>("%SeenButton"), below: Opponent);
    }

    public void Bind(VanguardPlayArea area)
    {
        GetNode<Button>("%SoulBlastButton").Pressed += () => List(SoulTitle, area.Soul);
        GetNode<Button>("%CounterBlastButton").Pressed += () => List(DamageTitle, area.DamageZone);
        Show(Status.Of(area));
        following.Follow(this, SettledReading.Of(area.EventBus, this.DependOn<PresentationContext>(), () => Status.Of(area), Show));
    }

    private void List(string title, ICardSpace zone)
        => this.DependOn<ICardLister>().List(Opponent ? string.Format(OpponentTitleFormat, title) : title, zone);

    private void Show(Status status)
    {
        GetNode<CountingLabel>("%Deck").CountTo(status.Deck);
        GetNode<CountingLabel>("%Hand").CountTo(status.Hand);
        GetNode<CountingLabel>("%SoulBlast").CountTo(status.SoulBlast);
        GetNode<CountingLabel>("%CounterBlast").CountTo(status.CounterBlast);
        GetNode<DangerGauge>("%Damage").Value = status.Damage;
        GetNode<CountingLabel>("%Critical").Value = status.Seen.Critical;
        GetNode<CountingLabel>("%Draw").Value = status.Seen.Draw;
        GetNode<CountingLabel>("%Stand").Value = status.Seen.Stand;
        GetNode<CountingLabel>("%Heal").Value = status.Seen.Heal;
        GetNode<CountingLabel>("%Sentinel").Value = status.Seen.Sentinel;
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        if((Opponent ? OpponentBox : PlayerBox) is { } box) StatusBarParts.Dress(GetNode("%Parts"), box);
        var gauge = GetNode<DangerGauge>("%Damage");
        gauge.Mirrored = Opponent;
        if(Engine.IsEditorHint()) gauge.Value = SampleDamage;
    }
}
