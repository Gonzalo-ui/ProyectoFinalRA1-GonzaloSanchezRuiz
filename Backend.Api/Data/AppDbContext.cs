using Backend.Core;
using Microsoft.EntityFrameworkCore;

namespace Backend.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Smartphone> Smartphones { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Smartphone>()
                .Property(s => s.Precio)
                .HasPrecision(10, 2);
        }
    }
}