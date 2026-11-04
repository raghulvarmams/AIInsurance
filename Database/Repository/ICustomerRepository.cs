using InsuranceClaims.Models;

namespace InsuranceClaims.Database.Repository
{
    public interface ICustomerRepository
    {
        Task<Customer?> FindByEmailAsync(string email);
    }
}