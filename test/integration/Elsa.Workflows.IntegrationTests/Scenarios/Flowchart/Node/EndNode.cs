using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Elsa.Workflows.IntegrationTests.Scenarios;

public class EndNode : Activity, IStartNode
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
        return ValueTask.CompletedTask;
    }
}