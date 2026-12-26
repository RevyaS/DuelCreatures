using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Stats;

/// <summary>
/// The block step, for the player attacked: tap the Character to block with on the enlarged field, or No Block. Passed
/// without asking when nothing can block.
/// </summary>
public sealed class OnePieceBlockPrompt(OnePieceInput input, ActionChoice offered, OnePieceBattle battle)
{
    public static class Text
    {
        /// <summary>{0} attacks with {1} power, {2} is attacked, with {3}.</summary>
        public static string Block = "{0} ({1}) attacks {2} ({3}): tap a Character to block";
        public static string NoBlock = "No Block";
    }

    public async Task<Request> Answer()
    {
        var pass = offered.GetSingle<PassRequest>();
        var blocks = offered.OfType<BlockRequest>().ToList();
        if(blocks.Count == 0) return pass;

        var attacker = battle.Attack.Attacker;
        var attacked = battle.AttackedUnit ?? throw new InvalidOperationException("A block was asked for an attack on nothing");
        var prompt = string.Format(Text.Block, OnePieceInput.NameOf(attacker.Card), PowerOf(attacker), OnePieceInput.NameOf(attacked.Card), PowerOf(attacked));
        var picked = await input.Views.FieldSelect.PickCardsOnField(
            new Choosing<CardBase>(blocks.Select(block => block.Blocker.Card).ToList(), Quantity.Exactly(1), prompt, blocks[0], CanCancel: true),
            declineText: Text.NoBlock);
        return picked.Count == 0 ? pass : blocks.Single(block => block.Blocker.Card.IsSame(picked[0]));
    }

    private static int PowerOf(CardInPlay unit) => StatService.ValueOf(unit, OnePieceStats.Power);
}
