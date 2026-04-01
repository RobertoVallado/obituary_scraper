using Microsoft.EntityFrameworkCore;
using ObituaryScraper.Domain.Entities;

namespace ObituaryScraper.Infrastructure.Persistence;

public class ObituaryDbContext : DbContext
{
    public ObituaryDbContext(DbContextOptions<ObituaryDbContext> options) : base(options)
    {
    }

    public DbSet<Obituary> Obituaries => Set<Obituary>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Obituary>(entity =>
        {
            entity.HasKey(o => o.Id);

            entity.Property(o => o.Name)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(o => o.Summary)
                .HasMaxLength(2000);

            entity.Property(o => o.Url)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(o => o.PostedDate)
                .IsRequired();

            entity.Property(o => o.CreatedAt)
                .IsRequired();

            // Unique index on Url to prevent duplicate entries
            entity.HasIndex(o => o.Url)
                .IsUnique()
                .HasDatabaseName("IX_Obituaries_Url");
        });
    }
}
