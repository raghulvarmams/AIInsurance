using InsuranceClaims.Models;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace InsuranceClaims.Helpers
{
    internal class ClaimSchemasHelper
    {
        public static readonly FieldSpec[] Common =
   [
       new("incident_date", "Date the incident happened (yyyy-MM-dd)"),
        new("incident_location", "Where the incident happened"),
        new("incident_description", "What happened, in the customer's words"),
    ];

        public static readonly Dictionary<ClaimType, FieldSpec[]> ByType = new()
        {
            [ClaimType.Motor] =
            [
                new("vehicle_registration", "Registration / plate number of the insured vehicle"),
            new("vehicle_make_model", "Make and model of the vehicle"),
            new("driver_name", "Who was driving at the time"),
            new("damage_description", "What parts of the vehicle were damaged"),
            new("third_party_involved", "Whether another vehicle/person was involved, with their details if so"),
            new("injuries", "Whether anyone was injured (yes/no, details if yes)"),
            new("other_insurance", "Whether the same vehicle is insured with another provider (name, or 'none')"),
            new("has_warranty", "Whether the vehicle has a manufacturer/extended warranty (yes/no)"),
            new("police_report_number", "Police report number, if one was filed", Required: false),
        ],
            [ClaimType.Property] =
            [
                new("property_address", "Address of the damaged property"),
            new("damage_type", "Type of damage (fire, flood, storm, theft, other)"),
            new("damaged_items", "What was damaged or stolen"),
            new("estimated_cost", "Customer's estimate of the damage cost"),
            new("property_habitable", "Whether the property is still safe to live in (yes/no)"),
            new("other_insurance", "Whether the property is insured with another provider (name, or 'none')"),
            new("police_report_number", "Police report number (e.g. for theft)", Required: false),
        ],
            [ClaimType.Health] =
            [
                new("patient_name", "Name of the person who needs treatment"),
            new("condition_or_treatment", "Condition, injury or treatment involved"),
            new("provider_name", "Hospital / clinic / doctor providing treatment"),
            new("treatment_dates", "Date(s) of treatment or admission"),
            new("estimated_cost", "Cost of treatment, if known"),
            new("is_emergency", "Whether it was an emergency (yes/no)"),
            new("other_insurance", "Whether covered by another health insurer (name, or 'none')"),
        ],
            [ClaimType.Pet] =
            [
                new("pet_name", "Name of the pet"),
            new("species_breed", "Species and breed"),
            new("pet_age", "Age of the pet"),
            new("condition_or_injury", "Illness or injury"),
            new("vet_clinic", "Vet clinic providing treatment"),
            new("treatment_cost", "Cost of treatment, if known"),
            new("pre_existing_condition", "Whether the condition existed before the policy started (yes/no/unsure)"),
        ],
        };

        public static IEnumerable<FieldSpec> For(ClaimType type) => Common.Concat(ByType[type]);

        /// <summary>Text description of all schemas, injected into the agent's instructions.</summary>
        public static string Describe() => string.Join("\n\n", ByType.Keys.Select(type =>
            $"{type}:\n" + string.Join("\n", For(type).Select(s =>
                $"  - {s.Name}: {s.Description}{(s.Required ? "" : " (optional)")}"))));
    }
}
