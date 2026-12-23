using Godot;

/// <summary>
/// The game's data, one class per job. Reads and writes through the <see cref="RevDataManager"/> autoload, so it has to
/// be loaded after it.
/// </summary>
public partial class DataManager : Node
{
    /// <summary>The profile in use, and the slots profiles are saved in.</summary>
    public PlayerProfiles Profiles { get; private set; } = null!;
    /// <summary>The cards played with.</summary>
    public CardPools CardPools { get; private set; } = null!;
    /// <summary>The player's Vanguard decks.</summary>
    public PlayerDecks Decks { get; private set; } = null!;
    /// <summary>The sleeve picked for each game.</summary>
    public PlayerSleeves Sleeves { get; private set; } = null!;
    /// <summary>The booster boxes the player opens packs from.</summary>
    public PlayerGacha Gacha { get; private set; } = null!;

    public static DataManager Get(Node node) => node.GetTree().Root.GetNode<DataManager>(nameof(DataManager));

    public override void _Ready()
    {
        var files = RevDataManager.Get(this);
        Profiles = new(files);
        CardPools = new(files);
        Decks = new(Profiles, CardPools);
        Sleeves = new(Profiles);
        Gacha = new(Profiles, CardPools);
    }
}
