using BachelorProduct.Contracts.Models;
using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Wishlist>().HasIndex(w => new { w.UserId, w.CarId }).IsUnique();
        modelBuilder.Entity<RevokedToken>().HasIndex(rt => rt.ExpiresAt);
    }
}
