using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Elsa.Testing.Shared;
using Elsa.Workflows.Activities.Flowchart.Activities;
using Elsa.Workflows.Activities.Flowchart.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Elsa.Workflows.IntegrationTests.Scenarios;

public class TestFlowchart
{
    private readonly CapturingTextWriter _capturingTextWriter = new();
    private readonly IServiceProvider _services;
    private readonly IWorkflowRunner _workflowRunner;

    public TestFlowchart(Xunit.Abstractions.ITestOutputHelper testOutputHelper)
    {
        _services = new TestApplicationBuilder(testOutputHelper)
            .WithCapturingTextWriter(_capturingTextWriter)
            .AddActivitiesFrom<TestFlowchart>()
            .Build();
        _workflowRunner = _services.GetRequiredService<IWorkflowRunner>();
    }

    [Fact(DisplayName = "test flowchart")]
    public async Task RunFlowchartWorkflowAsync()
    {
        var startNode = new StartNode();
        var flowActivity1 = new FlowActivity("flowActivity1");
        var flowActivity2 = new FlowActivity("flowActivity2");
        var flowActivity3 = new FlowActivity("flowActivity3");
        var flowActivity4 = new FlowActivity("flowActivity4");
        var endNode = new EndNode("endnode");

        var flowchart = new Flowchart();

        flowchart.Activities.Add(startNode);
        flowchart.Activities.Add(flowActivity1);
        flowchart.Activities.Add(flowActivity2);
        flowchart.Activities.Add(flowActivity3);
        flowchart.Activities.Add(flowActivity4);
        flowchart.Activities.Add(endNode);

        flowchart.Connections.Add(new Connection(startNode, flowActivity1));
        flowchart.Connections.Add(new Connection(flowActivity1, flowActivity3));
        flowchart.Connections.Add(new Connection(flowActivity1, flowActivity2));
        flowchart.Connections.Add(new Connection(flowActivity3, flowActivity2));
        flowchart.Connections.Add(new Connection(flowActivity2, flowActivity4));
        flowchart.Connections.Add(new Connection(flowActivity4, endNode));
        await _services.PopulateRegistriesAsync();
        await _workflowRunner.RunAsync(flowchart);
        var lines = _capturingTextWriter.Lines.ToList();
        Assert.Equal(new[] { "Start", "flowActivity1", "flowActivity3", "flowActivity2", "flowActivity4", "endnode" }, lines);
    }
}