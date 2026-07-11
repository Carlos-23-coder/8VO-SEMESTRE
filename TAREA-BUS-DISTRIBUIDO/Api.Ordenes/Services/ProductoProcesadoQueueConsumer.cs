using System.Text.Json;
using Api.Ordenes.Data;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;

namespace Api.Ordenes.Services;

public class ProductoProcesadoQueueConsumer : IHostedService
{
    private readonly ServiceBusClient _serviceBusClient;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ProductoProcesadoQueueConsumer> _logger;

    public ProductoProcesadoQueueConsumer(ServiceBusClient serviceBusClient, IServiceProvider serviceProvider, ILogger<ProductoProcesadoQueueConsumer> logger)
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
        await using var processor = _serviceBusClient.CreateProcessor("producto-procesado-queue", new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 1
        });

        processor.ProcessMessageAsync += async args =>
        {
            try
            {
                var body = args.Message.Body.ToString();
                _logger.LogInformation("Mensaje recibido para actualizar estado: {Body}", body);

                using var scope = _serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var payload = JsonSerializer.Deserialize<ProductoProcesadoMessage>(body, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (payload is null || payload.ProductoId <= 0)
                {
                    await args.DeadLetterMessageAsync(args.Message, cancellationToken: cancellationToken);
                    return;
                }

                var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == payload.ProductoId, cancellationToken);
                if (producto is null)
                {
                    await args.DeadLetterMessageAsync(args.Message, cancellationToken: cancellationToken);
                    return;
                }

                producto.Estado = "procesado";
                producto.FechaModificacion = DateTime.UtcNow;
                await db.SaveChangesAsync(cancellationToken);
                await args.CompleteMessageAsync(args.Message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar el mensaje de producto procesado {MessageId}", args.Message.MessageId);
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

    private sealed class ProductoProcesadoMessage
    {
        public int ProductoId { get; set; }
    }
}
