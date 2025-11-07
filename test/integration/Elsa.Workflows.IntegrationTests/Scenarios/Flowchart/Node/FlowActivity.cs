using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Elsa.Workflows.Activities.Flowchart.Attributes;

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
        return base.ExecuteAsync(context);
    }
}