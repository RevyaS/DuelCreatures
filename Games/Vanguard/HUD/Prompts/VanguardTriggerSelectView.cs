using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Picking the unit a trigger goes to (its power, its critical, the rear-guard it stands): on the board as it is, not
/// enlarged, the prompt between the opponent's board above and the player's below, so the attack stays drawn and both
/// sides can be read. The revealed trigger is on the board's trigger zone (a tap shows it). A tap picks a unit
/// (numbered), a tap on another moves the pick, OK answers. A power trigger's pick previews its power on the battle's
/// powers. Give it the board with <see cref="Attach"/>.
/// </summary>
[Tool]
public partial class VanguardTriggerSelectView : InputView
{
    // Null in the editor
    FieldPicker picker = null!;
    InputBoard? input;
    BattlePowers? powers;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        picker = new(GetNode<PromptHeader>("%Header"), GetNode<PromptButtons>("%Buttons"));
    }

    /// <summary>The board the units are picked on, and the <paramref name="powers"/> of the battle on it.</summary>
    public void Attach(InputBoard input, BattlePowers powers)
    {
        this.input = input;
        this.powers = powers;
    }

    /// <summary>The unit answering <paramref name="question"/> (a TriggerQuestion): always one, never declined.</summary>
    public async Task<ICardSpace> ChooseTriggerTarget(Choosing<ICardSpace> question, string hint)
    {
        if(input is null || powers is null) throw new InvalidOperationException($"{GetPath()} has no board yet ({nameof(Attach)})");
        var strategy = new ZonePickingStrategy(question with { Quantity = Quantity.Exactly(1), CanCancel = false }, hint, confirmsOne: true);
        if(question.Purpose is TriggerQuestion.Power { Amount: var amount })
        {
            var units = question.Offered.Cast<UnitCircle>().ToList();
            strategy.Changed += () =>
            {
                foreach(var unit in units) powers.Preview(unit, strategy.Answer.ContainsSame(unit) ? amount : 0);
            };
        }
        UpdatePrompt(hint);
        try
        {
            picker.Show(strategy);
            return (await picker.Pick(strategy, input)).Single();
        }
        finally
        {
            Close();
        }
    }
}
