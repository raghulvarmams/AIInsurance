using InsuranceClaims.Database.Repository;
using Microsoft.Agents.AI.Workflows;
using static InsuranceClaims.Helpers.ExecutorsHelper;
using static InsuranceClaims.Helpers.Messages;

namespace InsuranceClaims.Workflow
{
    public static class ClaimWorkflow
    {
        public static Microsoft.Agents.AI.Workflows.Workflow Build(ClaimCase claim, IPolicyRepository policies, IClaimRepository claims)
        {
            var intake = new IntakeExecutor(claim);
            var validator = new ValidationExecutor();
            var policyCheck = new PolicyCheckExecutor(claim, policies);
            var gate = new ConfirmationGateExecutor(claim);
            var create = new CreateClaimExecutor(claim, claims);

            // The pause point: anything sent to this port is surfaced to the host as a
            // RequestInfoEvent; the host's answer (a string) flows back out of the port.
            var askUser = RequestPort.Create<AskUser, string>("AskUser");

            //   Intake -> Validation -+-> (incomplete) -> AskUser -> Intake   (the loop)
            //                         '-> (complete) -> PolicyCheck -+-> (not eligible) -> AskUser -> Intake
            //                                                        '-> (eligible) -> ConfirmationGate
            //                              ConfirmationGate -+-> (not yet confirmed) -> AskUser -> Intake
            //                                                '-> (confirmed) -> CreateClaim -> output
            //
            // Executors with two possible outputs (e.g. Validation sends AskUser OR ValidatedClaim)
            // rely on message-type routing: each message goes to the connected executors that accept
            // its type. If your package version delivers every message to every edge, add explicit
            // conditions to those edges instead.
            return new WorkflowBuilder(intake)
                .AddEdge(intake, validator)
                .AddEdge(intake, askUser)            // error path: "say that again"
                .AddEdge(validator, askUser)
                .AddEdge(validator, policyCheck)
                .AddEdge(policyCheck, askUser)
                .AddEdge(policyCheck, gate)
                .AddEdge(gate, askUser)
                .AddEdge(gate, create)
                .AddEdge(askUser, intake)            // the user's answer re-enters at Intake
                .WithOutputFrom(create, intake)      // executors allowed to yield the final output
                .Build();
        }
    }
}
