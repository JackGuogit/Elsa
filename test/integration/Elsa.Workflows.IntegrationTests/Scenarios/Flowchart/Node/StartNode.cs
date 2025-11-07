using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Elsa.Workflows.Activities.Flowchart.Attributes;
using Elsa.Workflows;

namespace Elsa.Workflows.IntegrationTests.Scenarios;

[FlowNode]
public class StartNode : Activity, IStartNode
{
    private string _name = "Start";

    protected override ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var provider = context.GetService<IStandardOutStreamProvider>() ?? new StandardOutStreamProvider(System.Console.Out);
        var textWriter = provider.GetTextWriter();
        textWriter.WriteLine(_name);
        // CodeActivity 自动完成，无需显式调用 Complete。
        return context.CompleteActivityAsync();
    }
}