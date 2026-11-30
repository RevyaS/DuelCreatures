using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

public sealed class HololiveMulliganStrategy(HololiveInput input, HololiveMulliganQuestion purpose)
{
    HololivePlayArea PlayArea => input.PlayArea;

    public static readonly DropChoice Center = new("Center");

    public async Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question)
    {
        using var scope = input.Board.Scope()
            .Drag(PlayArea.Hand, CardInChoice)
            .Hint("Select center card");
        
        if(purpose is HololiveMulliganQuestion.Center)
        {
            scope.Drop(PlayArea.Center, card => CardInChoice(card) ? [ Center ] : []);
        } else
        {
            scope.Drop(PlayArea.Back, card => CardInChoice(card) ? [ Center ] : [])
                 .Button(BoardButton.Confirm);
        }

        switch(await scope.Next())
        {
            case CardDropped drop:
                return [ drop.Card ];
            default:
                throw new NotImplementedException();
        }

        bool CardInChoice(CardBase card) => question.Offered.Any(c => card.IsSame(c));
    }
}