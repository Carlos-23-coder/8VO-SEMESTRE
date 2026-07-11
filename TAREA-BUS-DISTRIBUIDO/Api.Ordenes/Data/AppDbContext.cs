using Api.Ordenes.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Ordenes.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Producto> Productos => Set<Producto>();
}
