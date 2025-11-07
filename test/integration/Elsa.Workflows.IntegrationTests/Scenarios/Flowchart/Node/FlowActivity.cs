using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Elsa.Workflows.Activities.Flowchart.Attributes;
using Elsa.Workflows;

namespace Elsa.Workflows.IntegrationTests.Scenarios;

[FlowNode]
public class FlowActivity : Activity
{
    private string _name;

    public FlowActivity(string name)
    {
        _name = name;
    }

    protected override ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var provider = context.GetService<IStandardOutStreamProvider>() ?? new StandardOutStreamProvider(System.Console.Out);
        var textWriter = provider.GetTextWriter();
        textWriter.WriteLine(_name);
        // CodeActivity has AutoCompleteBehavior, which will complete the activity automatically as
        // long as no bookmarks are created.

        return context.CompleteActivityAsync();
    }
}