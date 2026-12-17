using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
