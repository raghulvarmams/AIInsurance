using LiteDB;
using System.Globalization;

namespace InsuranceClaims.Models
{
    public class Policy
    {
        [BsonId] public int PolicyId { get; set; }
        public int CustomerId { get; set; }
        public string PolicyNumber { get; set; } = "";
        public string PolicyType { get; set; } = "";     // Motor, Property, Health, Pet
        public string? AssetRef { get; set; }
        public string StartDate { get; set; } = "";      // yyyy-MM-dd (strings avoid LiteDB's UTC/local DateTime conversion)
        public string EndDate { get; set; } = "";
        public string Status { get; set; } = "";         // Active, Lapsed, Cancelled

        [BsonIgnore] public DateOnly Start => DateOnly.ParseExact(StartDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        [BsonIgnore] public DateOnly End => DateOnly.ParseExact(EndDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
