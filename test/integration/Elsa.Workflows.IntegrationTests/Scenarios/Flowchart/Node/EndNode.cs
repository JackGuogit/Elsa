using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Elsa.Workflows;
using Elsa.Workflows.Activities.Flowchart.Attributes;

namespace Elsa.Workflows.IntegrationTests.Scenarios;

[FlowNode]
public class EndNode : Activity, ITerminalNode
{
    private string _name;

    public EndNode(string name)
    {
        _name = name;
    }

    protected override ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var provider = context.GetService<IStandardOutStreamProvider>() ?? new StandardOutStreamProvider(System.Console.Out);
        var textWriter = provider.GetTextWriter();
        textWriter.WriteLine(_name);
        // 终止节点：执行后自动完成，并让流程图立即结束（由 Flowchart 识别 ITerminalNode）。
        return context.CompleteActivityAsync();
    }
}