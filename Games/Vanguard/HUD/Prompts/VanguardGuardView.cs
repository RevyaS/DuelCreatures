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
/// Guarding, from the top: room for a card's details; the prompt; the board itself, its two fields brought together and fitted into
/// %FieldFocus with every unit circle of both sides (the Accel circles' room too), where its battle powers mark the attacker and
/// the units attacked, and the attack's arrows fly over and over; and one %Grid of what can guard: the hand cards that can be called to the
/// guardian circle (Hand tag, their shield shown), the G guardians (G Zone tag) and the front rear-guards that can intercept
/// (their circle's tag, so copies of one card can be told apart).
/// A tap picks one (numbered) and shows its details, again drops it; the power on the guarded unit previews the picked
/// shields. Which fit together is ArC's to say (GuardQuestions): a card that doesn't fit with the picks is dimmed and can't be picked. %Buttons: OK (Guard) answers the picks, Cancel (No Guard)
/// answers none. Nothing moves until then. Laid out in VanguardGuardView.tscn.
/// </summary>
[Tool]
public partial class VanguardGuardView : InputView
{
    PromptHeader Prompt = null!;
    SelectionGrid grid = null!;
    PromptButtons buttons = null!;
    // Null in the editor
    EnlargedField? enlarged;

    VanguardBoardView? board;
    ArcDriver? driver;
    IReadOnlyList<Control> areas = [];

    public event Action<CardBase>? CardPressed;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        Prompt = GetNode<PromptHeader>($"%{nameof(Prompt)}");
        grid = GetNode<SelectionGrid>("%Grid");
        buttons = GetNode<PromptButtons>("%Buttons");
        enlarged = new(this, GetNode<FieldFocus>("%FieldFocus"));
        grid.CardPressed += card => CardPressed?.Invoke(card.Card);
    }

    /// <summary>The board this screen fits in, and whose battle powers it previews on.</summary>
    public void Attach(VanguardBoardView board, ArcDriver driver)
    {
        this.board = board;
        this.driver = driver;
        areas = driver.AreaViews.Values.ToList();
    }

    /// <summary>
    /// The cards picked from <paramref name="question"/> against <paramref name="attacker"/>'s attack on <paramref name="target"/>,
    /// in picking order; none for No Guard. <paramref name="tagOf"/> says where each offered card is.
    /// </summary>
    public async Task<IReadOnlyList<CardBase>> Stage(Choosing<CardBase> question, UnitCircle attacker, UnitCircle target, Func<CardBase, CardTag?> tagOf)
    {
        if(board is null || driver is null || areas.Count == 0 || enlarged is null) throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
        UpdatePrompt(question.Prompt);
        var selection = new CardSelection<CardBase>(question) { EachPickMustFit = true };
        var powers = board.Powers;
        void OnPicksChanged()
        {
            powers.Preview(target, selection.Picks.Cast<VanguardCard>().Sum(card => card.Guard));
            buttons.CanConfirm = selection.CanConfirm;
        }
        try
        {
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
            // The Accel circles' room also while it's empty, so the field is as large in every battle
            enlarged.Show(board, areas.SelectMany(area => area.Descendants<CardSlot>().Where(slot => slot.Space is UnitCircle).Append<Control>(area.GetNode<AccelCircles>($"%{nameof(AccelCircles)}"))).ToList(), arrange: board.BringFieldsTogether);
            // Laid out first: the field's part is what the rest leaves
            await enlarged.Fit();
            board.Lines.StartLoop(driver.ViewOf(attacker), driver.ViewOf(target));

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
            board.Lines.StopLoop();
            enlarged.Clear();
            grid.Clear();
            Close();
        }
    }
}
