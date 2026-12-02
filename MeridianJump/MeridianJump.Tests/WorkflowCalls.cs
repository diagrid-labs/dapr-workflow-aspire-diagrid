using Dapr.Workflow;
using NSubstitute;

namespace MeridianJump.Tests;

// Reads what a workflow did with its substituted WorkflowContext.
internal static class WorkflowCalls
{
    public static List<(string Name, object? Input, WorkflowTaskOptions? Options)> Activities(WorkflowContext context) =>
        context.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallActivityAsync))
            .Select(c => ((string)c.GetArguments()[0]!, c.GetArguments()[1], (WorkflowTaskOptions?)c.GetArguments()[2]))
            .ToList();
}
