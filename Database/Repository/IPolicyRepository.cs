using InsuranceClaims.Models;

namespace InsuranceClaims.Database.Repository
{
    public interface IPolicyRepository
    {
        Task<IReadOnlyList<Policy>> GetByCustomerAsync(int customerId);
    }
}
