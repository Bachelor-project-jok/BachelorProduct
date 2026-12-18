using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.Models;
using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Services;

public class UserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db)
    {
        _db = db;
    }

    public async Task SaveUserIfNewAsync(
        int userId,
        string username,
        string email,
        CancellationToken cancellationToken)
    {
        var userExists = await _db.Users.AnyAsync(user => user.Id == userId, cancellationToken);
        if (userExists)
        {
            return;
        }

        _db.Users.Add(new User
        {
            Id = userId,
            Username = username,
            Email = email
        });

        await _db.SaveChangesAsync(cancellationToken);
    }
}
