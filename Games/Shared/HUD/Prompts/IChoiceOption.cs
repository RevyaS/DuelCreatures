using System;

/// <summary>A control that is one answer on a <see cref="CardChoicePanel"/>, given by tapping it.</summary>
public interface IChoiceOption
{
    event Action? Pressed;
}
