using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Guarding, from the top: the attacker in a box like its circle's (%Attacker), its stats upright in the footer, with its power
/// in the battle (%AttackerPower) on it as on the board; the prompt; the player's own circles, enlarged into %FieldFocus, where the board's
/// battle powers mark the units attacked; and one %Grid of what can guard: the hand cards that can be called to the
/// guardian circle (Hand tag, their shield shown), the G guardians (G Zone tag) and the front rear-guards that can intercept
/// (their circle's tag, so copies of one card can be told apart).
/// A tap picks one (numbered) and shows its details, again drops it; the power on the guarded unit previews the picked
/// shields. Which fit together is ArC's to say (GuardQuestions). %Buttons: OK (Guard) answers the picks, Cancel (No Guard)
/// answers none. Nothing moves until then. Laid out in VanguardGuardView.tscn.
/// </summary>
[Tool]
public partial class VanguardGuardView : InputView
{
    CardSlot attackerBox = null!;
    Control attackerPowerSpace = null!;
    PowerBadge attackerPower = null!;
    PromptHeader Prompt = null!;
    SelectionGrid grid = null!;
    PromptButtons buttons = null!;
    // Null in the editor
    EnlargedField? enlarged;

    VanguardBoardView? board;
    Control? area;

    public event Action<CardBase>? CardPressed;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        attackerBox = GetNode<CardSlot>("%Attacker");
        attackerPowerSpace = GetNode<Control>("%AttackerPowerSpace");
        attackerPower = GetNode<PowerBadge>("%AttackerPower");
        Prompt = GetNode<PromptHeader>($"%{nameof(Prompt)}");
        grid = GetNode<SelectionGrid>("%Grid");
        buttons = GetNode<PromptButtons>("%Buttons");
        enlarged = new(this, GetNode<FieldFocus>("%FieldFocus"));
        grid.CardPressed += card => CardPressed?.Invoke(card.Card);
        attackerBox.Clicked += (_, card) =>
        {
            if(card is not null) CardPressed?.Invoke(card);
        };
        attackerPowerSpace.Resized += PlaceAttackerPower;
        PlaceAttackerPower();
    }

    /// <summary>The board whose <paramref name="own"/> circles this screen enlarges, and whose battle powers it previews on.</summary>
    public void Attach(VanguardBoardView board, ArcDriver driver, VanguardPlayArea own)
    {
        this.board = board;
        area = driver.AreaViews[own];
    }

    /// <summary>
    /// The cards picked from <paramref name="question"/> against <paramref name="attacker"/>'s attack on <paramref name="target"/>,
    /// in picking order; none for No Guard. <paramref name="tagOf"/> says where each offered card is.
    /// </summary>
    public async Task<IReadOnlyList<CardBase>> Stage(Choosing<CardBase> question, UnitCircle attacker, UnitCircle target, Func<CardBase, CardTag?> tagOf)
    {
        if(board is null || area is null || enlarged is null) throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
        UpdatePrompt(question.Prompt);
        var selection = new CardSelection<CardBase>(question);
        var powers = board.Powers;
        void OnPicksChanged()
        {
            powers.Preview(target, selection.Picks.Cast<VanguardCard>().Sum(card => card.Guard));
            buttons.CanConfirm = selection.CanConfirm;
        }
        try
        {
            ShowAttacker(attacker, board);
            Prompt.Hint = question.Prompt;
            Prompt.HideCount();
            buttons.ShowsOk = true;
            buttons.CanCancel = true;
            buttons.CanConfirm = true;
            var items = grid.LoadCards(selection, card => card);
            foreach(var item in items)
            {
                item.Tag = tagOf(item.Card);
                if(item.CardNode is VanguardCardComponent card) card.GuardMode = true;
            }
            selection.Changed += OnPicksChanged;
            // With the circles added since (Accel)
            enlarged.Show(board, area.Descendants<CardSlot>().Where(slot => slot.Space is UnitCircle).ToList<Control>());
            // Laid out first: the field's part is what the rest leaves
            await enlarged.Fit();

            if(await buttons.NextPress() == PromptButton.Cancel)
            {
                powers.Preview(target, 0);
                return [];
            }
            return selection.Picks.ToList();
        }
        finally
        {
            selection.Changed -= OnPicksChanged;
            enlarged.Clear();
            grid.Clear();
            Close();
        }
    }

    // The box shows the attacker's own circle, as the board does; nothing moves on it while this is asked
    private void ShowAttacker(UnitCircle attacker, VanguardBoardView board)
    {
        var unit = attacker.InPlay ?? throw new InvalidOperationException($"No unit attacks from {attacker}");
        attackerBox.Bind(attacker);
        LegionMates.Show(attackerBox, unit.Card, LegionMates.MateOf(unit));
        attackerBox.ShowStats(unit.Card, CardStatsInPlay.StatsOf(unit, board.FieldStats), null).ReportErrors();
        attackerPower.Enter(attacker.GetOverallPower(), animate: false).ReportErrors();
    }

    private void PlaceAttackerPower() => attackerPower.PlaceOn(new(Vector2.Zero, attackerPowerSpace.Size));
}
