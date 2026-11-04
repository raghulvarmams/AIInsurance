using InsuranceClaims.Models;
using LiteDB;

namespace InsuranceClaims.Database.Repository
{

    public class LiteDbPolicyRepository : IPolicyRepository
    {
        private readonly ILiteCollection<Policy> _col;

        public LiteDbPolicyRepository(LiteDatabase db)
        {
            _col = db.GetCollection<Policy>("policies");
            _col.EnsureIndex(p => p.CustomerId);
        }

        public Task<IReadOnlyList<Policy>> GetByCustomerAsync(int customerId) =>
            Task.FromResult<IReadOnlyList<Policy>>(_col.Find(p => p.CustomerId == customerId).ToList());
    }
}
