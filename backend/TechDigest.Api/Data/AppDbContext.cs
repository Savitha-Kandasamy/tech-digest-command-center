using Microsoft.EntityFrameworkCore;
using TechDigest.Api.Models;

namespace TechDigest.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<DigestHistory> DigestHistories => Set<DigestHistory>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>().HasIndex(u => u.Email).IsUnique();
        mb.Entity<DigestHistory>().HasIndex(d => new { d.UserId, d.SentAt });
    }
}
