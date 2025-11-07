using Elsa.Workflows.Activities;
using Elsa.Workflows.Activities.Flowchart.Activities;
using Elsa.Workflows.Activities.Flowchart.Models;
using Elsa.Workflows.IntegrationTests.Scenarios.FlowchartNextActivity.Activities;

namespace Elsa.Workflows.IntegrationTests.Scenarios.FlowchartNextActivity.Workflows;

public class FlowchartWorkflow : WorkflowBase
{
    private readonly Action<IWorkflowBuilder> _buildWorkflow;

    public FlowchartWorkflow(Action<IWorkflowBuilder> buildWorkflow)
    {
        _buildWorkflow = buildWorkflow;
    }

    protected override void Build(IWorkflowBuilder builder)
    {
        _buildWorkflow(builder);

        if (string.IsNullOrEmpty(builder.Id))
        {
            builder.Id = Guid.NewGuid().ToString();
        }
    }
}