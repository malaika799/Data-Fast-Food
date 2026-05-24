using Microsoft.EntityFrameworkCore;
using POS.Models;

namespace POS.Data
{
    public class MasterDbContext : DbContext
    {
        public MasterDbContext(DbContextOptions<MasterDbContext> options) : base(options) { }
        public DbSet<Tenant> Tenants => Set<Tenant>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<Tenant>()
                .HasIndex(t => t.Slug)
                .IsUnique();
        }
    }
}
