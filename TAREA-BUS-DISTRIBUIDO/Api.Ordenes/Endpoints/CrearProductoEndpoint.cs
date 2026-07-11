using Api.Ordenes.Data;
using Api.Ordenes.Models;
using FastEndpoints;

namespace Api.Ordenes.Endpoints;

public class CrearProductoRequest
{
    public string Nombre { get; set; } = default!;
    public int Cantidad { get; set; }
}

public class CrearProductoResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = default!;
    public int Cantidad { get; set; }
}

public class CrearProductoEndpoint : Endpoint<CrearProductoRequest, CrearProductoResponse>
{
    private readonly AppDbContext _context;

    public CrearProductoEndpoint(AppDbContext context)
    {
        _context = context;
    }

    public override void Configure()
    {
        Post("/api/productos");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CrearProductoRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Nombre))
        {
            AddError(r => r.Nombre, "El nombre del producto es requerido.");
        }

        if (req.Cantidad <= 0)
        {
            AddError(r => r.Cantidad, "La cantidad debe ser mayor a cero.");
        }

        ThrowIfAnyErrors();

        var producto = new Producto
        {
            Nombre = req.Nombre,
            Cantidad = req.Cantidad
        };

        _context.Productos.Add(producto);
        await _context.SaveChangesAsync(ct);

        var response = new CrearProductoResponse
        {
            Id = producto.Id,
            Nombre = producto.Nombre,
            Cantidad = producto.Cantidad
        };

        await HttpContext.Response.SendCreatedAtAsync<GetProductoEndpoint>(new { id = producto.Id }, response, cancellation: ct);
    }
}
