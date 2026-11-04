using LiteDB;

namespace InsuranceClaims.Models
{

    public class Customer
    {
        [BsonId] public int CustomerId { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";          // stored lowercase
    }
}
