var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder
    .AddPostgres("postgres")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin(o => o.WithHostPort(5555).WithLifetime(ContainerLifetime.Persistent));

var bdOrdenes = postgres.AddDatabase("bdordenes");

var bdFacturaciones = postgres.AddDatabase("bdfacturaciones");

// Configure Azure Service Bus Emulator
var serviceBus = builder
    .AddAzureServiceBus("messaging")
    .RunAsEmulator(c => c.WithLifetime(ContainerLifetime.Persistent));

// Define the queues used by the workflow
serviceBus.AddServiceBusQueue("productos-queue");
serviceBus.AddServiceBusQueue("producto-procesado-queue");

// Add the Service Bus Dashboard Visualizer
builder.AddAsbEmulatorUi("asb-ui", serviceBus);

builder
    .AddProject<Projects.Api_Facturacion>("api-facturacion")
    .WithReference(bdFacturaciones)
    .WaitFor(bdFacturaciones)
    .WithReference(serviceBus)
    .WaitFor(serviceBus)
    .WithExternalHttpEndpoints();

builder
    .AddProject<Projects.Api_Ordenes>("api-ordenes")
    .WithReference(bdOrdenes)
    .WaitFor(bdOrdenes)
    .WithReference(serviceBus)
    .WaitFor(serviceBus)
    .WithExternalHttpEndpoints();

builder.Build().Run();
