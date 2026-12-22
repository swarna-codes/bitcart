using BitCart.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace BitCart.Tests
{
    public static class TestDbContextFactory
    {
        public static BitCartDbContext Create(SqliteConnection connection)
        {
            var options = new DbContextOptionsBuilder<BitCartDbContext>()
                .UseSqlite(connection)
                .Options;

            var db = new BitCartDbContext(options);
            db.Database.EnsureCreated();

            return db;
        }
    }
}
