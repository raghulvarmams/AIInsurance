using InsuranceClaims.Agents;
using InsuranceClaims.Database.Repository;
using InsuranceClaims.Models;
using Microsoft.Agents.AI.Workflows;
using System.Globalization;
using static InsuranceClaims.Helpers.Messages;

namespace InsuranceClaims.Helpers
{
    public class ExecutorsHelper
    {

        /// <summary>Per-conversation state shared by the executors.
        /// Fine for an in-process PoC; for hosting/checkpointing you would move this
        /// into the workflow's own shared state.</summary>
        public class ClaimCase(IntakeSessionAgent session, Customer customer)
        {
            public const int MaxTurns = 15;                       // cap on the clarification loop

            public IntakeSessionAgent Session { get; } = session;
            public Customer Customer { get; } = customer;
            public bool AwaitingConfirmation { get; set; }
            public bool Confirmed { get; set; }
            public int Turns { get; set; }
        }

        /// <summary>Wraps the intake agent: takes the user's text, returns the agent's reply + draft snapshot.</summary>
        [SendsMessage(typeof(IntakeTurn))]
        [SendsMessage(typeof(AskUser))]
        [YieldsOutput(typeof(ClaimOutcome))]
        internal sealed class IntakeExecutor(ClaimCase claim) : Executor<string>("Intake")
        {
            public override async ValueTask HandleAsync(
                string message, IWorkflowContext context, CancellationToken cancellationToken = default)
            {
                if (++claim.Turns > ClaimCase.MaxTurns)
                {
                    await context.YieldOutputAsync(
                        new ClaimOutcome(false,
                            "This is taking a while. I'll pass you to a human adviser who can help finish your claim.", null),
                        cancellationToken: cancellationToken);
                    return;   // no outgoing message, so the workflow winds down
                }

                // The user answered the "Is everything correct?" prompt.
                if (claim.AwaitingConfirmation)
                {
                    claim.AwaitingConfirmation = false;
                    if (IsYes(message))
                    {
                        claim.Confirmed = true;
                        // No LLM call needed: re-run validation + policy check on the unchanged draft.
                        await context.SendMessageAsync(
                            new IntakeTurn("", ClaimSnapshot.From(claim.Session.Draft)),
                            cancellationToken: cancellationToken);
                        return;
                    }
                    // Otherwise it's a correction: fall through and let the agent apply it.
                }

                string reply;
                try
                {
                    reply = await claim.Session.SendAsync(message);
                }
                catch (Exception ex)
                {
                    await context.SendMessageAsync(
                        new AskUser($"Sorry, something went wrong on my side ({ex.Message}). Could you say that again?"),
                        cancellationToken: cancellationToken);
                    return;
                }

                await context.SendMessageAsync(
                    new IntakeTurn(reply, ClaimSnapshot.From(claim.Session.Draft)),
                    cancellationToken: cancellationToken);
            }

            private static bool IsYes(string s) =>
                s.Trim().ToLowerInvariant() is "yes" or "y" or "yes." or "yep" or "correct";
        }

        /// <summary>Deterministic completeness check. Incomplete => back to the user; complete => onwards.</summary>
        [SendsMessage(typeof(ValidatedClaim))]
        [SendsMessage(typeof(AskUser))]
        internal sealed class ValidationExecutor() : Executor<IntakeTurn>("Validation")
        {
            public override async ValueTask HandleAsync(
                IntakeTurn turn, IWorkflowContext context, CancellationToken cancellationToken = default)
            {
                var draft = turn.Claim.ToDraft();

                if (ClaimValidatorHelper.IsComplete(draft))
                    await context.SendMessageAsync(
                        new ValidatedClaim(draft.Type!.Value, turn.Claim.Fields),
                        cancellationToken: cancellationToken);
                else
                    await context.SendMessageAsync(new AskUser(turn.Reply), cancellationToken: cancellationToken);
            }
        }

        /// <summary>Loads the customer's policies and applies the eligibility rules (code, no LLM).</summary>
        [SendsMessage(typeof(EligibleClaim))]
        [SendsMessage(typeof(AskUser))]
        internal sealed class PolicyCheckExecutor(ClaimCase claim, IPolicyRepository policies)
            : Executor<ValidatedClaim>("PolicyCheck")
        {
            public override async ValueTask HandleAsync(
                ValidatedClaim validated, IWorkflowContext context, CancellationToken cancellationToken = default)
            {
                var customerPolicies = await policies.GetByCustomerAsync(claim.Customer.CustomerId);
                var incidentDate = DateOnly.ParseExact(
                    validated.Fields["incident_date"], "yyyy-MM-dd", CultureInfo.InvariantCulture);

                var check = PolicyEligibility.Check(
                    customerPolicies, validated.Type, incidentDate, DateOnly.FromDateTime(DateTime.Today));

                if (!check.Eligible)
                {
                    await context.SendMessageAsync(
                        new AskUser($"I can't open this claim as things stand. {check.Reason} " +
                                    "If I've misunderstood something (for example the date), please tell me."),
                        cancellationToken: cancellationToken);
                    return;
                }

                await context.SendMessageAsync(
                    new EligibleClaim(validated.Type, validated.Fields, check.Policy!.PolicyId, check.Policy.PolicyNumber),
                    cancellationToken: cancellationToken);
            }
        }

        /// <summary>Shows the summary and asks the customer to confirm, once. After confirmation it lets the claim through.</summary>
        [SendsMessage(typeof(ConfirmedClaim))]
        [SendsMessage(typeof(AskUser))]
        internal sealed class ConfirmationGateExecutor(ClaimCase claim) : Executor<EligibleClaim>("ConfirmationGate")
        {
            public override async ValueTask HandleAsync(
                EligibleClaim eligible, IWorkflowContext context, CancellationToken cancellationToken = default)
            {
                if (claim.Confirmed)
                {
                    await context.SendMessageAsync(new ConfirmedClaim(eligible), cancellationToken: cancellationToken);
                    return;
                }

                claim.AwaitingConfirmation = true;

                var lines = ClaimSchemasHelper.For(eligible.Type)
                    .Where(s => eligible.Fields.ContainsKey(s.Name))
                    .Select(s => $"  {s.Name,-24} {eligible.Fields[s.Name]}");

                var summary =
                    $"Here's what I have for your {eligible.Type} claim (policy {eligible.PolicyNumber}):\n\n" +
                    string.Join("\n", lines) +
                    "\n\nIs everything correct? (yes, or tell me what to change)";

                await context.SendMessageAsync(new AskUser(summary), cancellationToken: cancellationToken);
            }
        }

        /// <summary>Writes the claim document. Deterministic; the LLM never writes to the database.</summary>
        [YieldsOutput(typeof(ClaimOutcome))]
        internal sealed class CreateClaimExecutor(ClaimCase claim, IClaimRepository claims)
            : Executor<ConfirmedClaim>("CreateClaim")
        {
            public override async ValueTask HandleAsync(
                ConfirmedClaim confirmed, IWorkflowContext context, CancellationToken cancellationToken = default)
            {
                var c = confirmed.Claim;

                var saved = await claims.CreateAsync(new Models.Claim
                {
                    CustomerId = claim.Customer.CustomerId,
                    PolicyId = c.PolicyId,
                    PolicyNumber = c.PolicyNumber,
                    ClaimType = c.Type.ToString(),
                    Status = "Submitted",
                    Details = new Dictionary<string, string>(c.Fields),
                });

                // Stage 4 will also SendMessageAsync(...) here to fan out to Email and Processing.
                await context.YieldOutputAsync(
                    new ClaimOutcome(true, $"Your claim {saved.ClaimNumber} has been created.", saved.ClaimNumber),
                    cancellationToken: cancellationToken);
            }
        }
    }
}
