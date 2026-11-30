using Microsoft.EntityFrameworkCore;
using NutriLife.Domain.Entities;
namespace NutriLife.Data.Context;
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Alimento> Alimentos => Set<Alimento>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Alimento>().Property(x => x.EnergiaKcalPor100g).HasPrecision(10, 2);
    }
}
