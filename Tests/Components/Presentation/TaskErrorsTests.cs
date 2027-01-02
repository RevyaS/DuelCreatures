using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using static ComponentTestBase;

namespace ComponentTests.Presentation;

/// <summary>A task nobody awaits still reports its error.</summary>
[TestSuite]
public sealed class TaskErrorsTests
{
    [TestCase]
    public async Task ReportsTheErrorNowOrLater()
    {
        List<Exception> reported = [];
        Task.CompletedTask.ReportErrors(reported.Add);
        Same(0, reported.Count, "errors of a task that went well");

        var now = new InvalidOperationException("now");
        Task.FromException(now).ReportErrors(reported.Add);
        Check(reported.Count == 1 && ReferenceEquals(reported[0], now), "the error of a failed task is lost");

        var later = new TaskCompletionSource();
        later.Task.ReportErrors(reported.Add);
        Same(1, reported.Count, "errors before it failed");
        later.SetException(new InvalidOperationException("later"));
        await Task.Delay(50);
        Same(2, reported.Count, "errors once it failed");
    }
}
