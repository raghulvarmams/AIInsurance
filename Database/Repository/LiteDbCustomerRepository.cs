using InsuranceClaims.Models;
using LiteDB;

namespace InsuranceClaims.Database.Repository
{

    public class LiteDbCustomerRepository : ICustomerRepository
    {
        private readonly ILiteCollection<Customer> _col;

        public LiteDbCustomerRepository(LiteDatabase db)
        {
            _col = db.GetCollection<Customer>("customers");
            _col.EnsureIndex(c => c.Email, unique: true);
        }

        public Task<Customer?> FindByEmailAsync(string email)
        {
            var e = email.Trim().ToLowerInvariant();
            Console.Write(_col.FindAll().First().Email);
            return Task.FromResult<Customer?>(_col.FindOne(c => c.Email == e));
        }
    }
}
