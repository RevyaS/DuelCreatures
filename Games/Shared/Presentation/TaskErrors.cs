using System;
using System.Threading.Tasks;
using Godot;

/// <summary>For a task nobody awaits.</summary>
public static class TaskErrors
{
    /// <summary>
    /// Lets <paramref name="task"/> go on by itself, instead of discarding it (<c>_ = task</c>), which would lose its
    /// error: that goes to <paramref name="report"/>, or to Godot's errors without one.
    /// </summary>
    public static async void ReportErrors(this Task task, Action<Exception>? report = null)
    {
        try
        {
            await task;
        }
        catch(Exception e)
        {
            if(report is null) GD.PushError(e.ToString());
            else report(e);
        }
    }
}
