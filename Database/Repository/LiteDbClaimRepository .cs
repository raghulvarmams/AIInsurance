using InsuranceClaims.Models;
using LiteDB;

namespace InsuranceClaims.Database.Repository
{

    public class LiteDbClaimRepository : IClaimRepository
    {
        private readonly ILiteCollection<Claim> _col;

        public LiteDbClaimRepository(LiteDatabase db)
        {
            _col = db.GetCollection<Claim>("claims");
            _col.EnsureIndex(c => c.CustomerId);
        }

        public Task<Claim> CreateAsync(Claim claim)
        {
            _col.Insert(claim);          // assigns claim.ClaimId
            return Task.FromResult(claim);
        }
    }
}
