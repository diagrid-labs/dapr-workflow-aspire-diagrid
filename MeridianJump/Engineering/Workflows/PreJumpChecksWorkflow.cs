using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;

namespace Engineering.Workflows;

public class PreJumpChecksWorkflow : Workflow<JumpOrder, string>
{
    private static readonly string[] Subsystems =
    [
        CheckSubsystemActivity.WarpCore,
        CheckSubsystemActivity.LifeSupport,
        CheckSubsystemActivity.Shields,
        CheckSubsystemActivity.SensorArray
    ];

    public override async Task<string> RunAsync(WorkflowContext context, JumpOrder order)
    {
        var logger = context.CreateReplaySafeLogger<PreJumpChecksWorkflow>();
        logger.LogInformation("Pre-jump checks for {Destination}: all four subsystems are sent off at once.", order.Destination);

        // Fan out: schedule every check first, await none of them yet.
        var checks = Subsystems
            .Select(s => context.CallActivityAsync<SubsystemReport>(nameof(CheckSubsystemActivity), s))
            .ToList();

        // Fan in: one await for all, so the run takes as long as the slowest check.
        var reports = await Task.WhenAll(checks);

        logger.LogInformation("All {Count} reports are in, handing them to Lieutenant Commander Okafor.", reports.Length);
        return await context.CallActivityAsync<string>(nameof(SummarizeChecksActivity), reports);
    }
}
