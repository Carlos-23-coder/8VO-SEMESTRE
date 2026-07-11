using Api.Facturacion.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Facturacion.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<ProductoProcesado> ProductosProcesados => Set<ProductoProcesado>();
}
