using System.Text.Json;
using Api.Ordenes.Data;
using Api.Ordenes.Models;
using Azure.Messaging.ServiceBus;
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
    public string Estado { get; set; } = default!;
}

public class CrearProductoEndpoint : Endpoint<CrearProductoRequest, CrearProductoResponse>
{
    private readonly AppDbContext _context;
    private readonly ServiceBusClient _serviceBusClient;

    public CrearProductoEndpoint(AppDbContext context, ServiceBusClient serviceBusClient)
    {
        _context = context;
        _serviceBusClient = serviceBusClient;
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

        // Save to database
        _context.Productos.Add(producto);
        await _context.SaveChangesAsync(ct);

        // Send message to Azure Service Bus queue
        await using var sender = _serviceBusClient.CreateSender("productos-queue");
        var messagePayload = JsonSerializer.Serialize(producto);
        var message = new ServiceBusMessage(messagePayload)
        {
            ContentType = "application/json"
        };
        await sender.SendMessageAsync(message, ct);

        var response = new CrearProductoResponse
        {
            Id = producto.Id,
            Nombre = producto.Nombre,
            Cantidad = producto.Cantidad,
            Estado = producto.Estado
        };

        await HttpContext.Response.SendCreatedAtAsync<GetProductoEndpoint>(new { id = producto.Id }, response, cancellation: ct);
    }
}
