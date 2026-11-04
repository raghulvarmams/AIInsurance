using System;
using System.Collections.Generic;
using System.Text;

namespace InsuranceClaims.Models
{

    public enum ClaimType { Motor, Property, Health, Pet }

    /// <summary>One extracted field. A list of these is used instead of a dictionary
    /// because structured-output JSON schemas don't support open-ended dictionaries.</summary>
    public record FieldValue(string Name, string? Value);

    /// <summary>What the intake agent returns on every turn (structured output).</summary>
    public record IntakeResult(
        string? ClaimType,            // Motor | Property | Health | Pet, or null if still unclear
        List<FieldValue> Fields,      // fields learned or corrected in the latest user message
        string MessageToUser);        // the reply / follow-up question to show the user

    public record FieldSpec(string Name, string Description, bool Required = true);

    /// <summary>The claim information collected so far. Owned by code, not by the LLM.</summary>
    public class ClaimDraft
    {
        public ClaimType? Type { get; set; }
        public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);

        public bool Has(string field) =>
            Values.TryGetValue(field, out var v) && !string.IsNullOrWhiteSpace(v);
    }
}
