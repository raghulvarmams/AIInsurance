using InsuranceClaims.Models;
using LiteDB;
using System;
using System.Collections.Generic;
using System.Text;

namespace InsuranceClaims.Database
{
    public static class ClaimsDatabase
    {
        /// <summary>Stable absolute location, independent of the working directory.</summary>
        public static string DefaultPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "InsuranceClaims", "claims.db");

        public static LiteDatabase Open(string path)
        {
            var fullPath = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            // Shared mode lets the console app and (later) the MCP server open the same file.
            var db = new LiteDatabase(new ConnectionString
            {
                Filename = fullPath,
                Connection = ConnectionType.Shared
            });

            db.GetCollection<Customer>("customers").EnsureIndex(c => c.Email, unique: true);
            db.GetCollection<Policy>("policies").EnsureIndex(p => p.CustomerId);

            Seed(db);
            return db;
        }

        /// <summary>Demo data. Only runs when the customers collection is empty.
        /// To reset the demo: stop the app and delete the db file.</summary>
        private static void Seed(LiteDatabase db)
        {
            var customers = db.GetCollection<Customer>("customers");
            if (customers.Count() > 0) return;

            customers.InsertBulk(new[]
            {
            new Customer { CustomerId = 1, FullName = "Alice Johnson", Email = "a@g.com" },
            new Customer { CustomerId = 2, FullName = "Bob Smith",     Email = "b@g.com"   },
            new Customer { CustomerId = 3, FullName = "Carol Lee",     Email = "c@g.com" },
        });

            db.GetCollection<Policy>("policies").InsertBulk(new[]
            {
            // Alice: Motor + Property, both active (happy path). No Pet or Health cover.
            P(1, 1, "POL-1001", "Motor",    "AB12 CDE",       "2025-03-01", "2027-02-28", "Active"),
            P(2, 1, "POL-1002", "Property", "12 High Street", "2025-03-01", "2027-02-28", "Active"),
            // Bob: lapsed Motor; Pet policy that only started recently
            P(3, 2, "POL-2001", "Motor",    "XY34 ZZZ",       "2024-02-01", "2025-02-01", "Lapsed"),
            P(4, 2, "POL-2002", "Pet",      "Rex",            "2026-10-15", "2027-10-14", "Active"),
            // Carol: Health active this year; Motor started mid-2026
            P(5, 3, "POL-3001", "Health",   null,             "2026-01-01", "2026-12-31", "Active"),
            P(6, 3, "POL-3002", "Motor",    "LM56 NOP",       "2026-06-01", "2027-05-31", "Active"),
        });
        }

        private static Policy P(int id, int customerId, string number, string type, string? asset,
                                string start, string end, string status) => new()
                                {
                                    PolicyId = id,
                                    CustomerId = customerId,
                                    PolicyNumber = number,
                                    PolicyType = type,
                                    AssetRef = asset,
                                    StartDate = start,
                                    EndDate = end,
                                    Status = status
                                };
    }
}
