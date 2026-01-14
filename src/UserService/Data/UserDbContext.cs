using Microsoft.EntityFrameworkCore;
using UserService.Models;

namespace UserService.Data;

public sealed class UserDbContext(DbContextOptions<UserDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
}
