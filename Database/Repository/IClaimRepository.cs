using InsuranceClaims.Models;

namespace InsuranceClaims.Database.Repository
{
    public interface IClaimRepository
    {
        Task<Claim> CreateAsync(Claim claim);
    }
}
