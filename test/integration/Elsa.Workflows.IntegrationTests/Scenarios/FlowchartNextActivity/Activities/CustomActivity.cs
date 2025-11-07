using System.Diagnostics;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;

namespace Elsa.Workflows.IntegrationTests.Scenarios.FlowchartNextActivity.Activities;

public class CustomActivity : CodeActivity
{
    [Input] public Input<string> Content { get; set; } = default!;
    [Input] public Input<string> PreviousOutput { get; set; } = default!;
    [Output] public Output<string> OutputContent { get; set; } = default!;

    public CustomActivity(string text)
    {
        Content = new Input<string>(text);
        PreviousOutput = new Input<string>("");
    }

    public CustomActivity()
    {
        Content = new Input<string>("");
        PreviousOutput = new Input<string>("");
    }

    protected override void Execute(ActivityExecutionContext context)
    {
        var text = context.Get(Content);
        var previousOutput = context.Get(PreviousOutput);

        // Combine previous output with current content
        var outputText = string.IsNullOrEmpty(previousOutput) ? text : $"{previousOutput} -> {text}";

        // Use standard output instead of Debug.WriteLine to ensure output is captured by tests
        var provider = context.GetService<IStandardOutStreamProvider>() ?? new StandardOutStreamProvider(System.Console.Out);
        var textWriter = provider.GetTextWriter();
        textWriter.WriteLine(outputText);
        OutputContent.Set(context, outputText);
    }
}