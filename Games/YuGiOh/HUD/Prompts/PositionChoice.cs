using System.Threading.Tasks;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// "Attack or Defense Position?" asked on the zone the monster is summoned to: two buttons above it, %Attack centred on
/// its left edge and %Defense on its right edge, so they keep clear of the zone. The buttons' looks (icons, styles) are
/// set in the scene; their size follows the zone's (<see cref="ButtonScale"/>).
/// </summary>
public partial class PositionChoice : Control
{
    /// <summary>Each button's width and height, as a ratio of the zone's width.</summary>
    [Export] public float ButtonScale { get; set; } = 0.45f;
    /// <summary>The room between the buttons and the zone's top, as a ratio of a button's size.</summary>
    [Export] public float Gap { get; set; } = 0.1f;

    Button Attack = null!;
    Button Defense = null!;

    public override void _Ready()
    {
        Attack = GetNode<Button>($"%{nameof(Attack)}");
        Defense = GetNode<Button>($"%{nameof(Defense)}");
        Visible = false;
    }

    /// <summary>
    /// Shows the buttons over <paramref name="zone"/> (its parent) until one is pressed; the Attack button answers
    /// <paramref name="attack"/>, the Defense one <paramref name="defense"/> (a null one is hidden).
    /// </summary>
    public async Task<BattlePosition> Ask(Control zone, BattlePosition? attack, BattlePosition? defense)
    {
        var answer = new TaskCompletionSource<BattlePosition>();
        void OnAttack() => answer.TrySetResult(attack!.Value);
        void OnDefense() => answer.TrySetResult(defense!.Value);

        Position = Vector2.Zero;
        Size = zone.Size;
        float side = zone.Size.X * ButtonScale;
        float top = -side * (1 + Gap);
        Place(Attack, new Vector2(-side / 2, top), side, attack is not null);
        Place(Defense, new Vector2(zone.Size.X - side / 2, top), side, defense is not null);

        Attack.Pressed += OnAttack;
        Defense.Pressed += OnDefense;
        Visible = true;
        try
        {
            return await answer.Task;
        }
        finally
        {
            Attack.Pressed -= OnAttack;
            Defense.Pressed -= OnDefense;
            Visible = false;
        }
    }

    private static void Place(Button button, Vector2 position, float side, bool shown)
    {
        button.Visible = shown;
        button.CustomMinimumSize = new Vector2(side, side);
        button.Size = new Vector2(side, side);
        button.Position = position;
    }
}
