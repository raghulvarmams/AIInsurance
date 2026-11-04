using InsuranceClaims.Helpers;
using InsuranceClaims.Models;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System.Globalization;

namespace InsuranceClaims.Agents
{
    public class IntakeSessionAgent
    {
        private readonly ChatClientAgent _agent;
        private readonly List<ChatMessage> _history = [];
        private readonly Customer _customer;
        private readonly IReadOnlyList<Policy> _policies;

        public ClaimDraft Draft { get; } = new();

        public IntakeSessionAgent(IChatClient chatClient, Customer customer, IReadOnlyList<Policy> policies)
        {
            _customer = customer;
            _policies = policies;
            _agent = new ChatClientAgent(chatClient, instructions: BuildInstructions(), name: "ClaimsIntake");
        }

        public async Task<string> SendAsync(string userText)
        {
            _history.Add(new ChatMessage(ChatRole.User, userText));

            var messages = new List<ChatMessage> { new(ChatRole.System, BuildStatusNote()) };
            messages.AddRange(_history);

            var response = await _agent.RunAsync<IntakeResult>(messages);
            var result = response.Result;

            Merge(result);
            _history.Add(new ChatMessage(ChatRole.Assistant, result.MessageToUser));
            return result.MessageToUser;
        }

        private void Merge(IntakeResult result)
        {
            if (Enum.TryParse<ClaimType>(result.ClaimType, ignoreCase: true, out var type) && Enum.IsDefined(type))
                Draft.Type = type;

            if (Draft.Type is null) return;

            var allowed = ClaimSchemasHelper.For(Draft.Type.Value)
                .Select(s => s.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var f in result.Fields ?? [])
            {
                if (!allowed.Contains(f.Name)) continue;                       // ignore invented fields
                if (string.IsNullOrWhiteSpace(f.Value)) continue;               // ignore blanks
                var value = f.Value.Trim();
                if (value.Equals("null", StringComparison.OrdinalIgnoreCase)) continue;

                // The eligibility check needs a real date, so a malformed one stays "missing"
                // and the agent will ask again on the next turn.
                if (f.Name.Equals("incident_date", StringComparison.OrdinalIgnoreCase) &&
                    !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                            DateTimeStyles.None, out _))
                    continue;

                Draft.Values[f.Name] = value;
            }
        }

        private string BuildStatusNote()
        {
            var collected = Draft.Values.Count == 0
                ? "(nothing yet)"
                : string.Join("\n", Draft.Values.Select(kv => $"  - {kv.Key}: {kv.Value}"));

            string missing;
            if (Draft.Type is null)
                missing = "The claim type is not known yet. First find out what kind of incident this is.";
            else
            {
                var m = ClaimValidatorHelper.Missing(Draft);
                missing = m.Count == 0
                    ? "(none) - all required fields are collected. Only update fields if the customer corrects something."
                    : string.Join("\n", m.Select(s => $"  - {s.Name}: {s.Description}"));
            }

            // Only coarse policy facts go to the LLM: type, status, period.
            // No policy numbers, asset references or email addresses.
            var policyLines = _policies.Count == 0
                ? "  (none)"
                : string.Join("\n", _policies.Select(p =>
                    $"  - {p.PolicyType}: {p.Status}, {p.Start:yyyy-MM-dd} to {p.End:yyyy-MM-dd}"));

            return $"""
            STATUS NOTE (system-generated)
            Today's date: {DateTime.Today:yyyy-MM-dd}
            Customer: {_customer.FullName}
            Customer's policies:
            {policyLines}
            Claim type: {(Draft.Type?.ToString() ?? "not yet known")}
            Fields collected so far:
            {collected}
            Required fields still missing:
            {missing}
            """;
        }

        private static string BuildInstructions() => $"""
        You are a friendly insurance claims intake assistant. Your only job is to collect
        the information needed to open a claim.
 
        Claim types and the fields to collect:
        {ClaimSchemasHelper.Describe()}
 
        Rules:
        - Work out the claim type (Motor, Property, Health or Pet) from what the customer says. If unclear, ask.
        - The status note lists the customer's policies. If the customer describes an incident for a cover
          type they have no Active policy for, tell them kindly that you can't see that cover on their
          account and don't collect further details unless they say you misunderstood. The system does
          the formal policy check later; never promise that a claim will be accepted.
        - Extract every field you can from the customer's messages. Never invent values.
        - In "fields", return only fields you learned or corrected in the customer's LATEST message.
          Use the exact field names listed above.
        - Dates must be yyyy-MM-dd. Resolve words like "yesterday" using today's date from the status note.
        - If the customer says a field does not apply or they don't know, record "N/A" or "Unknown".
        - Every turn you get a status note with what has been collected and what is still missing.
          Ask only about missing required fields, at most three questions at a time,
          in a warm and concise tone. Acknowledge what they told you briefly.
        - Never say the claim is complete or submitted; the system decides that.
        - Do not give coverage, eligibility or payout advice.
        """;
    }
}
