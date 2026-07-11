using Api.Ordenes.Data;
using Api.Ordenes.Models;
using FastEndpoints;

namespace Api.Ordenes.Endpoints;

public class GetProductoRequest
{
    public int Id { get; set; }
}

public class GetProductoEndpoint : Endpoint<GetProductoRequest, CrearProductoResponse>
{
    private readonly AppDbContext _context;

    public GetProductoEndpoint(AppDbContext context)
    {
        _context = context;
    }

    public override void Configure()
    {
        Get("/api/productos/{id}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetProductoRequest req, CancellationToken ct)
    {
        var producto = await _context.Productos.FindAsync(new object[] { req.Id }, ct);

        if (producto is null)
        {
            await HttpContext.Response.SendNotFoundAsync(ct);
            return;
        }

        var response = new CrearProductoResponse
        {
            Id = producto.Id,
            Nombre = producto.Nombre,
            Cantidad = producto.Cantidad,
            Estado = producto.Estado
        };

        await HttpContext.Response.SendAsync(response, cancellation: ct);
    }
}
