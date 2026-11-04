using InsuranceClaims.Models;

namespace InsuranceClaims.Helpers
{

    public record PolicyCheckResult(bool Eligible, Policy? Policy, string Reason);

    /// <summary>Deterministic eligibility rules. Pure function: no DB, no LLM.</summary>
    public static class PolicyEligibility
    {
        public static PolicyCheckResult Check(
            IReadOnlyList<Policy> policies, ClaimType type, DateOnly incidentDate, DateOnly today)
        {
            var ofType = policies
                .Where(p => Enum.TryParse<ClaimType>(p.PolicyType, ignoreCase: true, out var t) && t == type)
                .ToList();

            if (ofType.Count == 0)
                return new(false, null, $"There is no {type} policy on your account.");

            if (incidentDate > today)
                return new(false, null, "The incident date is in the future.");

            var active = ofType
                .Where(p => p.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (active.Count == 0)
                return new(false, null, $"Your {type} policy is not active (status: {ofType[0].Status}).");

            var covering = active.FirstOrDefault(p => incidentDate >= p.Start && incidentDate <= p.End);

            if (covering is null)
            {
                var p = active[0];
                return new(false, null,
                    $"The incident date ({incidentDate:yyyy-MM-dd}) is outside your {type} policy period " +
                    $"({p.Start:yyyy-MM-dd} to {p.End:yyyy-MM-dd}).");
            }

            return new(true, covering, "Policy is active and covers the incident date.");
        }
    }
}
