using InsuranceClaims.Models;
using LiteDB;

namespace InsuranceClaims.Database
{
    public static class LiteDbSeeder
    {
        public static void Seed(LiteDatabase db)
        {
            var customers = db.GetCollection<Customer>("customers");
            if (customers.Count() > 0) return;

            var alice = new Customer { FullName = "Alice Johnson", Email = "a@g.com" };
            var bob = new Customer { FullName = "Bob Smith", Email = "b@g.com" };
            var carol = new Customer { FullName = "Carol Lee", Email = "c@g.com" };
            customers.Insert(alice);
            customers.Insert(bob);
            customers.Insert(carol);

            db.GetCollection<Policy>("policies").Insert(new[]
            {
            // Alice: Motor + Property, both active. No Pet or Health cover.
            new Policy { CustomerId = alice.CustomerId, PolicyNumber = "POL-1001", PolicyType = "Motor",    AssetRef = "AB12 CDE",       StartDate = "2025-03-01", EndDate = "2027-02-28", Status = "Active" },
            new Policy { CustomerId = alice.CustomerId, PolicyNumber = "POL-1002", PolicyType = "Property", AssetRef = "12 High Street", StartDate = "2025-03-01", EndDate = "2027-02-28", Status = "Active" },
            // Bob: lapsed Motor; Pet policy that only started recently
            new Policy { CustomerId = bob.CustomerId,   PolicyNumber = "POL-2001", PolicyType = "Motor",    AssetRef = "XY34 ZZZ",       StartDate = "2024-02-01", EndDate = "2025-02-01", Status = "Lapsed" },
            new Policy { CustomerId = bob.CustomerId,   PolicyNumber = "POL-2002", PolicyType = "Pet",      AssetRef = "Rex",            StartDate = "2026-10-15", EndDate = "2027-10-14", Status = "Active" },
            // Carol: Health active this year; Motor started mid-2026
            new Policy { CustomerId = carol.CustomerId, PolicyNumber = "POL-3001", PolicyType = "Health",   AssetRef = null,             StartDate = "2026-01-01", EndDate = "2026-12-31", Status = "Active" },
            new Policy { CustomerId = carol.CustomerId, PolicyNumber = "POL-3002", PolicyType = "Motor",    AssetRef = "LM56 NOP",       StartDate = "2026-06-01", EndDate = "2027-05-31", Status = "Active" },
        });
        }
    }
}
