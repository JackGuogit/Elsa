using System.Diagnostics;

namespace Elsa.Workflows.IntegrationTests.Scenarios.FlowchartNextActivity.Activities;

public class CustomActivity : CodeActivity
{
    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        Debug.WriteLine("CustomActivity");
        await context.CompleteActivityAsync();
    }
}