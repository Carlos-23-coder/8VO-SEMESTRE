using System.Text.Json;
using Api.Facturacion.Data;
using Api.Facturacion.Models;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;

namespace Api.Facturacion.Services;

public class ProductoQueueConsumer : IHostedService
{
    private readonly ServiceBusClient _serviceBusClient;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ProductoQueueConsumer> _logger;

    public ProductoQueueConsumer(ServiceBusClient serviceBusClient, IServiceProvider serviceProvider, ILogger<ProductoQueueConsumer> logger)
    {
        _serviceBusClient = serviceBusClient;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _ = Task.Run(() => ProcessMessagesAsync(cancellationToken), cancellationToken);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task ProcessMessagesAsync(CancellationToken cancellationToken)
    {
        await using var processor = _serviceBusClient.CreateProcessor("productos-queue", new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 1
        });

        processor.ProcessMessageAsync += async args =>
        {
            try
            {
                var body = args.Message.Body.ToString();
                _logger.LogInformation("Mensaje recibido de la cola: {Body}", body);

                using var scope = _serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var producto = JsonSerializer.Deserialize<ProductoMessage>(body, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (producto is null)
                {
                    await args.DeadLetterMessageAsync(args.Message, cancellationToken: cancellationToken);
                    return;
                }

                var registro = new ProductoProcesado
                {
                    ProductoId = producto.Id,
                    FechaProcesado = DateTime.UtcNow
                };

                db.ProductosProcesados.Add(registro);
                await db.SaveChangesAsync(cancellationToken);

                await SendCompletionMessageAsync(producto.Id, cancellationToken);

                await args.CompleteMessageAsync(args.Message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar el mensaje de producto {MessageId}", args.Message.MessageId);
                await args.AbandonMessageAsync(args.Message, cancellationToken: cancellationToken);
            }
        };

        processor.ProcessErrorAsync += args =>
        {
            _logger.LogError(args.Exception, "Error en el processor de Service Bus: {ErrorSource}", args.ErrorSource);
            return Task.CompletedTask;
        };

        await processor.StartProcessingAsync(cancellationToken);

        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
    }

    private async Task SendCompletionMessageAsync(int productoId, CancellationToken cancellationToken)
    {
        await using var sender = _serviceBusClient.CreateSender("producto-procesado-queue");
        var payload = JsonSerializer.Serialize(new ProductoProcesadoMessage { ProductoId = productoId });
        var message = new ServiceBusMessage(payload)
        {
            ContentType = "application/json"
        };

        await sender.SendMessageAsync(message, cancellationToken);
    }

    private sealed class ProductoMessage
    {
        public int Id { get; set; }
    }

    private sealed class ProductoProcesadoMessage
    {
        public int ProductoId { get; set; }
    }
}
