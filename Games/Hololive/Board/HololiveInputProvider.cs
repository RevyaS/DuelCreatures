using ArC.CardGames.Hololive;

/// <summary>
/// The human player of Hololive (see InputProvider for what every game does). The shared prompts answer every question
/// by its shape; override Act for the phase strategies, and ChooseCards for cards to pick.
/// </summary>
public partial class HololiveInputProvider : InputProvider<HololiveGameSession, HololivePlayArea, HololiveBoardView>
{
    HololiveInput? input;

    protected override void OnActivated() => input = new(this);
}
