using ArC.CardGames.Actions;
using ArC.CardGames.Setup;
using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class HololiveInputProvider : VBoxContainer, IPlayerInput
{
    public Task<IReadOnlyList<T>> Choose<T>(Choosing<T> question)
    {
        throw new NotImplementedException();
    }

    public Task<Request> ChooseAction(ActionChoice choice)
    {
        throw new NotImplementedException();
    }

    public Task<bool> Confirm(Confirmation question)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<T>> Order<T>(Ordering<T> question)
    {
        throw new NotImplementedException();
    }
}
