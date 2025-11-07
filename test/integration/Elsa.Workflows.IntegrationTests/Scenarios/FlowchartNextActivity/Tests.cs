using Elsa.Expressions.Models;
using Elsa.Testing.Shared;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Activities.Flowchart.Activities;
using Elsa.Workflows.Activities.Flowchart.Models;
using Elsa.Workflows.IntegrationTests.Scenarios.FlowchartNextActivity.Activities;
using Elsa.Workflows.IntegrationTests.Scenarios.FlowchartNextActivity.Workflows;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Elsa.Workflows.IntegrationTests.Scenarios.FlowchartNextActivity;

public class FlowchartNextActivityTests
{
    private readonly CapturingTextWriter _capturingTextWriter = new();
    private readonly IServiceProvider _services;
    private readonly IWorkflowRunner _workflowRunner;

    public FlowchartNextActivityTests(ITestOutputHelper testOutputHelper)
    {
        _services = new TestApplicationBuilder(testOutputHelper)
            .WithCapturingTextWriter(_capturingTextWriter)
            .AddActivitiesFrom<FlowchartNextActivityTests>()
            .Build();

        _workflowRunner = _services.GetRequiredService<IWorkflowRunner>();
    }

    [Fact(DisplayName = "Flowchart only schedules next activity connected to outcome of previous activity.")]
    public async Task Test1()
    {
        await _services.PopulateRegistriesAsync();
        //await _workflowRunner.RunAsync<FlowchartWorkflow>();
        await _workflowRunner.RunAsync(new FlowchartWorkflow(build => { }));
        var lines = _capturingTextWriter.Lines.ToList();
        Assert.Equal(new[] { "Line 1" }, lines);
    }

    [Fact(DisplayName = "Flowchart with backward connections and a dangling activity")]
    public async Task Test2()
    {
        var start = new Start();
        var writeLine0 = new CustomActivity("Line 0") { Id = "writeLine0" };
        var writeLine1 = new CustomActivity("Line 1") { Id = "writeLine1" };
        var writeLine2 = new CustomActivity("Line 2") { Id = "writeLine2" };
        var writeLine3 = new CustomActivity("Line 3") { Id = "writeLine3" };
        var end = new End();

        var flowchart = new Flowchart();
        flowchart.Activities.Add(start);
        flowchart.Activities.Add(writeLine0);
        flowchart.Activities.Add(writeLine1);
        flowchart.Activities.Add(writeLine2);
        flowchart.Activities.Add(writeLine3);
        flowchart.Activities.Add(end);

        // Main flow: start -> writeLine0 -> writeLine1 -> end
        flowchart.Connections.Add(new Connection(start, writeLine0));
        flowchart.Connections.Add(new Connection(writeLine0, writeLine1));
        flowchart.Connections.Add(new Connection(writeLine1, end));

        // Backward connection: writeLine1 -> writeLine2 (backward)
        flowchart.Connections.Add(new Connection(writeLine1, writeLine2));

        // Forward connection from writeLine2: writeLine2 -> writeLine3
        flowchart.Connections.Add(new Connection(writeLine2, writeLine3));

        // Dangling activity: writeLine3 has no outgoing connections (dangling)
        // Note: writeLine3 is left dangling to test the scenario

        // Bind outputs to inputs for data flow
        writeLine1.PreviousOutput = new Input<string>(new Expression("JavaScript", "getOutputFrom('writeLine0', 'OutputContent')"));
        writeLine2.PreviousOutput = new Input<string>(new Expression("JavaScript", "getOutputFrom('writeLine1', 'OutputContent')"));
        writeLine3.PreviousOutput = new Input<string>(new Expression("JavaScript", "getOutputFrom('writeLine2', 'OutputContent')"));

        var flowchartWorkflow = new TestWorkflow(_buildWorkflow =>
        {
            _buildWorkflow.Root = flowchart;
        });

        await _services.PopulateRegistriesAsync();
        await _workflowRunner.RunAsync(flowchartWorkflow);

        var lines = _capturingTextWriter.Lines.ToList();

        // Expected execution with data flow: Line 0 -> Line 0 -> Line 1 -> Line 0 -> Line 1 -> Line
        // 2 -> Line 0 -> Line 1 -> Line 2 -> Line 3 The backward connection from writeLine1 to
        // writeLine2 creates a loop but since writeLine3 is dangling, the workflow should complete
        // after Line 3 Each activity now receives the accumulated output from previous activities
        Assert.Equal(new[] {
            "Line 0",
            "Line 0 -> Line 1",
            "Line 0 -> Line 1 -> Line 2",
            "Line 0 -> Line 1 -> Line 2 -> Line 3"
        }, lines);
    }

    [Fact(DisplayName = "Flowchart with backward connections and a dangling activity")]
    public async Task BackwardConnectionTest()
    {
        var workflow = new TestWorkflow(workflowBuilder =>
        {
            var loopVariable = new Variable<int>("LoopCount", 0);

            var start = new Start();
            var dangling = new WriteLine("dangling");
            var writeLineDecision = new FlowSwitch()
            {
                Cases = {
                    new FlowSwitchCase("LessThanThree", new Expression("JavaScript", "getVariable('LoopCount') < 3")),
                    new FlowSwitchCase("LessThanOne", new Expression("JavaScript", "getVariable('LoopCount') < 1")),
                },
                Mode = new(SwitchMode.MatchAny)
            };
            var a = new WriteLine("A");
            var b = new WriteLine("B");
            var c = new WriteLine("C");
            var incrementLoop = new SetVariable()
            {
                Variable = loopVariable,
                Value = new Models.Input<object?>(new Expression("JavaScript", "getVariable('LoopCount') + 1"))
            };
            var loopbackDecision = new FlowSwitch()
            {
                Cases = {
                    new FlowSwitchCase("EqualOne", new Expression("JavaScript", "getVariable('LoopCount') == 1")),
                    new FlowSwitchCase("LessThanFour", new Expression("JavaScript", "getVariable('LoopCount') < 4")),
                },
                Mode = new(SwitchMode.MatchFirst)
            };
            var d = new WriteLine("D");
            var e = new WriteLine("E");
            var f = new WriteLine("F");
            var end = new End();

            workflowBuilder.Root = new Flowchart
            {
                Variables =
                    {
                        loopVariable
                    },
                Activities =
                    {
                        start,
                        dangling,
                        writeLineDecision,
                        a,
                        b,
                        c,
                        incrementLoop,
                        loopbackDecision,
                        d,
                        e,
                        f,
                        end
                    },
                Connections =
                {
                    new(start, writeLineDecision),
                    new(dangling, writeLineDecision),
                    new(new Endpoint(writeLineDecision, "LessThanThree"), new Endpoint(a)),
                    new(new Endpoint(writeLineDecision, "LessThanThree"), new Endpoint(b)),
                    new(new Endpoint(writeLineDecision, "LessThanOne"), new Endpoint(c)),
                    new(new Endpoint(writeLineDecision, "Default"), new Endpoint(incrementLoop)),
                    new(a, incrementLoop),
                    new(b, incrementLoop),
                    new(c, incrementLoop),
                    new(incrementLoop, loopbackDecision),
                    new(new Endpoint(loopbackDecision, "EqualOne"), new Endpoint(d)),
                    new(d, incrementLoop),
                    new(new Endpoint(loopbackDecision, "LessThanFour"), new Endpoint(e)),
                    new(e, writeLineDecision),
                    new(new Endpoint(loopbackDecision, "Default"), new Endpoint(f)),
                    new(f, end),
                }
            };
        });

        await _services.PopulateRegistriesAsync();
        var result = await _workflowRunner.RunAsync(workflow);
        var lines = _capturingTextWriter.Lines.ToList();
        Assert.Equal(WorkflowSubStatus.Finished, result.WorkflowState.SubStatus);
        Assert.Equal(new[] { "A", "B", "C", "D", "E", "A", "B", "E", "F" }, lines);
    }

    [Fact(DisplayName = "Flowchart with an invalid backward connection")]
    public async Task InvalidBackwardConnectionTest()
    {
        if (Flowchart.UseTokenFlow)
            return;

        var workflow = new TestWorkflow(workflowBuilder =>
        {
            var start = new Start() { Id = "Start" };
            var a = new WriteLine("A") { Id = "WriteLineA" };
            var b = new WriteLine("B") { Id = "WriteLineB" };
            var c = new WriteLine("C") { Id = "WriteLineC" };
            var d = new WriteLine("D") { Id = "WriteLineD" };
            var e = new WriteLine("E") { Id = "WriteLineE" };

            workflowBuilder.Root = new Flowchart
            {
                Activities =
                    {
                        start,
                        a,
                        b,
                        c,
                        d,
                        e,
                    },
                Connections =
                {
                    new(start, a),
                    new(a, b),
                    new(b, c),
                    new(b, d),
                    new(c, e),
                    new(d, e),
                    new(e, c),
                }
            };
        });

        await _services.PopulateRegistriesAsync();
        var result = await _workflowRunner.RunAsync(workflow);
        var lines = _capturingTextWriter.Lines.ToList();
        Assert.Equal(WorkflowSubStatus.Faulted, result.WorkflowState.SubStatus);
        Assert.Equal(1, result.WorkflowState.Incidents.Count());
        Assert.Equal("Invalid backward connection: Every path from the source ('WriteLineE') must go through the target ('WriteLineC') when tracing back to the start.", result.WorkflowState.Incidents.First().Message);
        Assert.Equal(new[] { "A", "B", "C", "D", "E" }, lines);
    }

    [Theory(DisplayName = "Flowchart with a Join activity executed multiple times")]
    [InlineData(FlowJoinMode.WaitAll)]
    [InlineData(FlowJoinMode.WaitAny)]
    public async Task WaitAnyLoopTest(FlowJoinMode joinMode)
    {
        var workflow = new TestWorkflow(workflowBuilder =>
        {
            var loopVariable = new Variable<int>("LoopCount", 0);

            var start = new Start();
            var a = new WriteLine("A");
            var b = new WriteLine("B");
            var c = new WriteLine("C");
            var d = new WriteLine("D");
            var join = new FlowJoin()
            {
                Mode = new(joinMode)
            };
            var incrementLoop = new SetVariable()
            {
                Variable = loopVariable,
                Value = new Models.Input<object?>(new Expression("JavaScript", "getVariable('LoopCount') + 1"))
            };
            var loopbackDecision = new FlowSwitch()
            {
                Cases = {
                    new FlowSwitchCase("LessThanThree", new Expression("JavaScript", "getVariable('LoopCount') < 3")),
                },
                Mode = new(SwitchMode.MatchFirst)
            };
            var end = new End();

            workflowBuilder.Root = new Flowchart
            {
                Variables =
                    {
                        loopVariable
                    },
                Activities =
                    {
                        start,
                        a,
                        b,
                        c,
                        d,
                        join,
                        incrementLoop,
                        loopbackDecision,
                        end
                    },
                Connections =
                {
                    new(start, a),
                    new(a, b),
                    new(a, c),
                    new(a, d),
                    new(b, join),
                    new(c, join),
                    new(d, join),
                    new(join, incrementLoop),
                    new(incrementLoop,loopbackDecision),
                    new(new Endpoint(loopbackDecision, "LessThanThree"), new Endpoint(a)),
                    new(new Endpoint(loopbackDecision, "Default"), new Endpoint(end)),
                }
            };
        });

        await _services.PopulateRegistriesAsync();
        var result = await _workflowRunner.RunAsync(workflow);
        var lines = _capturingTextWriter.Lines.ToList();
        Assert.Equal(WorkflowSubStatus.Finished, result.WorkflowState.SubStatus);
        Assert.Equal(new[] { "A", "B", "C", "D", "A", "B", "C", "D", "A", "B", "C", "D" }, lines);
    }

    [Theory(DisplayName = "Flowchart with a Join activity executed multiple times, bug 6479")]
    [InlineData(FlowJoinMode.WaitAll)]
    [InlineData(FlowJoinMode.WaitAny)]
    public async Task WaitLoopBug6479Test(FlowJoinMode joinMode)
    {
        var workflow = new TestWorkflow(workflowBuilder =>
        {
            var loopVariable = new Variable<int>("LoopCount", 0);

            var start = new Start();
            var loopbackSwitch = new FlowSwitch()
            {
                Cases = {
                    new FlowSwitchCase("DoLoopback", new Expression("JavaScript", "getVariable('LoopCount') < 3")),
                },
                Mode = new(SwitchMode.MatchFirst)
            };
            var a = new WriteLine("A");
            var incrementLoop = new SetVariable()
            {
                Variable = loopVariable,
                Value = new Models.Input<object?>(new Expression("JavaScript", "getVariable('LoopCount') + 1"))
            };
            var join = new FlowJoin()
            {
                Mode = new(joinMode)
            };
            var b = new WriteLine("B");
            var end = new End();

            workflowBuilder.Root = new Flowchart
            {
                Variables =
                    {
                        loopVariable
                    },
                Activities =
                    {
                        start,
                        loopbackSwitch,
                        a,
                        incrementLoop,
                        join,
                        b,
                        end
                    },
                Connections =
                {
                    new(start, loopbackSwitch),
                    new(new Endpoint(loopbackSwitch, "DoLoopback"), new Endpoint(a)),
                    new(new Endpoint(loopbackSwitch, "DoLoopback"), new Endpoint(incrementLoop)),
                    new(new Endpoint(loopbackSwitch, "Default"), new Endpoint(b)),
                    new(a, join),
                    new(incrementLoop, join),
                    new(join, loopbackSwitch),
                    new(b, end),
                }
            };
        });

        await _services.PopulateRegistriesAsync();
        var result = await _workflowRunner.RunAsync(workflow);
        var lines = _capturingTextWriter.Lines.ToList();
        Assert.Equal(WorkflowSubStatus.Finished, result.WorkflowState.SubStatus);
        Assert.Equal(new[] { "A", "A", "A", "B" }, lines);
    }
}