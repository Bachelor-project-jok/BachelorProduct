using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.V1;
using UserModel = BachelorProduct.Contracts.Models.User;

namespace BachelorProduct.Api.Repositories;

public class UserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task SaveUsersAsync(IEnumerable<User> users, CancellationToken cancellationToken)
    {
        foreach (var user in users)
        {
            var savedUser = await _db.Users.FindAsync([user.Id], cancellationToken);
            if (savedUser is null)
            {
                savedUser = new UserModel { Id = user.Id };
                _db.Users.Add(savedUser);
            }

            savedUser.Username = user.Username;
            savedUser.Email = user.Email;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
