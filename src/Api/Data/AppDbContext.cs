using BachelorProduct.Contracts.Models;
using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<UserModel> Users => Set<UserModel>();
    public DbSet<CarModel> Cars => Set<CarModel>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserModel>().HasIndex(u => u.Username).IsUnique();
        modelBuilder.Entity<UserModel>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Wishlist>().HasIndex(w => new { w.UserId, w.CarId }).IsUnique();
        modelBuilder.Entity<RevokedToken>().HasIndex(rt => rt.ExpiresAt);
    }
}
