using InsuranceClaims.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace InsuranceClaims.Helpers
{
    internal class Messages
    {

        /// <summary>Immutable copy of the draft at one point in time.</summary>
        public record ClaimSnapshot(ClaimType? Type, Dictionary<string, string> Fields)
        {
            public ClaimDraft ToDraft()
            {
                var draft = new ClaimDraft { Type = Type };
                foreach (var kv in Fields) draft.Values[kv.Key] = kv.Value;
                return draft;
            }

            public static ClaimSnapshot From(ClaimDraft draft) =>
                new(draft.Type, new Dictionary<string, string>(draft.Values));
        }

        /// <summary>Intake agent finished a turn.</summary>
        public record IntakeTurn(string Reply, ClaimSnapshot Claim);

        /// <summary>Request to the human (goes through the request port). The answer comes back as a string.</summary>
        public record AskUser(string Message);

        /// <summary>All required fields present.</summary>
        public record ValidatedClaim(ClaimType Type, Dictionary<string, string> Fields);

        /// <summary>Complete AND the customer has a policy that covers it.</summary>
        public record EligibleClaim(ClaimType Type, Dictionary<string, string> Fields, int PolicyId, string PolicyNumber);

        /// <summary>The customer confirmed the summary.</summary>
        public record ConfirmedClaim(EligibleClaim Claim);

        /// <summary>Final result yielded as the workflow's output.</summary>
        public record ClaimOutcome(bool Created, string Message, string? ClaimNumber);
    }
}
