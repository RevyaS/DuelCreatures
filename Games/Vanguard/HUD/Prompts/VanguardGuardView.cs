using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

/// <summary>
/// Guarding, from the top: the attacker as it stands on its circle (%Attacker) with its power (%AttackerPower) and, above 1,
/// its critical (%AttackerCritical); the prompt; the player's own circles, enlarged into %FieldFocus, where the board's
/// battle powers mark the units attacked; and one %Grid of what can guard: the hand cards that can be called to the
/// guardian circle (Hand tag, their shield shown) and the front rear-guards that can intercept (Intercept tag).
/// A tap picks one (numbered) and shows its details, again drops it; the power on the guarded unit previews the picked
/// shields. %Buttons: OK (Guard) answers the picks, Cancel (No Guard) answers none. Nothing moves until then. Laid out in
/// VanguardGuardView.tscn.
/// </summary>
[Tool]
public partial class VanguardGuardView : InputView, IFieldFit
{
    /// <summary>Room kept around the circles in the field's part of the screen.</summary>
    [ExportGroup("Field")]
    [Export] public float FieldMarginTop { get; set { field = value; Refit(); } } = 24;
    [Export] public float FieldMarginBottom { get; set { field = value; Refit(); } } = 24;
    [Export] public float FieldMarginSides { get; set { field = value; Refit(); } } = 24;
    float IFieldFit.FieldZoom => 1;
    Vector2? IFieldFit.ZoomCenter => null;
    bool IFieldFit.ShowFitRect => false;

    TappableCard attackerCard = null!;
    PowerBadge attackerPower = null!;
    CriticalBadge attackerCritical = null!;
    PromptHeader Prompt = null!;
    SelectionGrid grid = null!;
    PromptButtons buttons = null!;
    // Null in the editor
    EnlargedField? enlarged;

    VanguardBoardView? board;
    IReadOnlyList<Control> circles = [];
    BattlePowers? powers;

    public event Action<CardBase>? CardPressed;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        attackerCard = GetNode<TappableCard>("%Attacker");
        attackerPower = GetNode<PowerBadge>("%AttackerPower");
        attackerCritical = GetNode<CriticalBadge>("%AttackerCritical");
        Prompt = GetNode<PromptHeader>($"%{nameof(Prompt)}");
        grid = GetNode<SelectionGrid>("%Grid");
        buttons = GetNode<PromptButtons>("%Buttons");
        enlarged = new(this, GetNode<FieldFocus>("%FieldFocus"));
        grid.CardPressed += card => CardPressed?.Invoke(card.Card);
        attackerCard.Pressed += () => CardPressed?.Invoke(attackerCard.Card);
    }

    /// <summary>The board whose <paramref name="own"/> circles this screen enlarges, and whose battle powers it previews on.</summary>
    public void Attach(VanguardBoardView board, ArcDriver driver, VanguardPlayArea own)
    {
        this.board = board;
        circles = driver.AreaViews[own].Descendants<CardSlot>().Where(slot => slot.Space is UnitCircle).ToList<Control>();
        powers = board.GetNode<BattlePowers>("%BattlePowers");
    }

    /// <summary>
    /// The guardians (from <paramref name="guardians"/>, hand cards) and interceptors (from <paramref name="interceptors"/>,
    /// rear-guards) picked against <paramref name="attacker"/>'s attack on <paramref name="target"/>; none for No Guard.
    /// </summary>
    public async Task<(List<VanguardCard> Guardians, List<RearGuard> Interceptors)> Stage(string hint, UnitCircle attacker, UnitCircle target,
        IReadOnlyList<VanguardCard> guardians, IReadOnlyList<RearGuard> interceptors, VanguardCardTags tags)
    {
        if(board is null || powers is null || enlarged is null) throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
        UpdatePrompt(hint);
        var interceptingUnits = interceptors.Select(circle => (CardBase)(circle.Card ?? throw new InvalidOperationException($"An empty {circle} was offered to intercept"))).ToList();
        var offered = guardians.Cast<CardBase>().Concat(interceptingUnits).ToList();
        var selection = new CardSelection<CardBase>(offered, 0, offered.Count);
        var defense = target.GetOverallPower();
        void PreviewShield() => powers.BadgeOf(target)?.ChangeTo(defense + selection.Picks.Cast<VanguardCard>().Sum(card => card.Guard));
        try
        {
            ShowAttacker(attacker);
            Prompt.Hint = hint;
            Prompt.HideCount();
            buttons.ShowsOk = true;
            buttons.CanCancel = true;
            buttons.CanConfirm = true;
            var items = grid.LoadCards(selection, card => card);
            foreach(var item in items)
            {
                item.Tag = interceptingUnits.ContainsSame(item.Card) ? tags.Intercept : tags.Hand;
                if(item.CardNode is VanguardCardComponent card) card.GuardMode = true;
            }
            selection.Changed += PreviewShield;
            enlarged.Show(board, circles);
            // Laid out first: the field's part is what the rest leaves
            await enlarged.Fit();

            if(await buttons.NextPress() == PromptButton.Cancel)
            {
                powers.BadgeOf(target)?.ChangeTo(defense);
                return ([], []);
            }
            var picked = selection.Picks;
            return (picked.Where(card => !interceptingUnits.ContainsSame(card)).Cast<VanguardCard>().ToList(),
                interceptors.Where(circle => picked.ContainsSame(circle.Card!)).ToList());
        }
        finally
        {
            selection.Changed -= PreviewShield;
            enlarged.Clear();
            grid.Clear();
            Close();
        }
    }

    private void ShowAttacker(UnitCircle attacker)
    {
        attackerCard.Sideways = attacker.Orientation == Orientation.HORIZONTAL;
        attackerCard.Show(attacker.Card!);
        _ = attackerPower.Enter(attacker.GetOverallPower(), animate: false);
        var critical = attacker.GetOverallCritical();
        attackerCritical.Visible = critical > 1;
        attackerCritical.Show(critical);
    }

    private void Refit()
    {
        if(IsNodeReady()) enlarged?.Refit();
    }

    protected override void OnCollapsedChanged(bool collapsed) => enlarged?.OnCollapsedChanged(collapsed);
}
