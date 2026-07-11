using Api.Ordenes.Data;
using Api.Ordenes.Services;
using FastEndpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddFastEndpoints();
builder.AddNpgsqlDbContext<AppDbContext>("bdordenes");
builder.AddAzureServiceBusClient("messaging");
builder.Services.AddHostedService<ProductoProcesadoQueueConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();
}

app.UseHttpsRedirection();
app.UseFastEndpoints();

app.Run();
