using Microsoft.EntityFrameworkCore;

namespace StatsService.Data;

/// <summary>
/// The database of stats-service. One instance per HTTP request (registered as scoped in
/// Program.cs), like the persistence context of a Spring transaction.
/// </summary>
public class StatsDbContext(DbContextOptions<StatsDbContext> options) : DbContext(options)
{
    public DbSet<CompletedTodo> CompletedTodos => Set<CompletedTodo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CompletedTodo>(entity =>
        {
            // Singular like the tables of the Java services (default would be the DbSet name)
            entity.ToTable("completed_todo");
            entity.Property(c => c.OwnerId).HasMaxLength(255);
            // The database rejects a second row for the same event (idempotent consumer)
            entity.HasIndex(c => c.EventId).IsUnique();
            // Every statistic filters by user and time
            entity.HasIndex(c => new { c.OwnerId, c.CompletedAt });
        });
    }
}
