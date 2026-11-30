/// <summary>Hololive's own answers to Choose and Confirm; every question it doesn't answer goes to the shared prompts.</summary>
public sealed class HololiveChoices(HololiveInput input) : GameChoices
{
    HololiveInput Input { get; } = input;
}
