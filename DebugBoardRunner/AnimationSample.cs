using System;
using System.Threading.Tasks;

/// <summary>One animation the sandbox can play: <paramref name="Play"/> sets its cards out on the stage and plays it, as the game would.</summary>
public sealed record AnimationSample(string Group, string Name, Func<AnimationStage, Task> Play);
