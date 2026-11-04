using LiteDB;

namespace InsuranceClaims.Models
{
    public class Claim
    {
        [BsonId] public int ClaimId { get; set; }
        public int CustomerId { get; set; }
        public int PolicyId { get; set; }
        public string PolicyNumber { get; set; } = "";
        public string ClaimType { get; set; } = "";
        public string Status { get; set; } = "Submitted";
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public Dictionary<string, string> Details { get; set; } = new();

        [BsonIgnore] public string ClaimNumber => $"CLM-{ClaimId:D6}";
    }
}
