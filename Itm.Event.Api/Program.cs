using Itm.Event.Api.DTOs;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

// --- ZONA DE DATOS ---
var eventDb = new List<EventDTO> { 
    new(1, "Concierto ITM", 50000, 100),
    new(2, "Concierto UPB", 60000, 80)
};

// --- ZONA DE ENDPOINTS ---

//Obtiene la información del evento
app.MapGet("/api/events/{id}", (int id) =>
{
    var item = eventDb.FirstOrDefault(p => p.EventId == id);

    return item is not null ? Results.Ok(item) : Results.NotFound();
});

//Hace la petición para reducir sitios disponibles en el evento
app.MapPost("/api/events/reserve", (ReduceChairDTO request) =>
{
    var item = eventDb.FirstOrDefault(p => p.EventId == request.EventId);

    if (item is null)
    {
        return Results.NotFound(new { Error = "Evento no existe" });
    }
    if (item.ChairsAvailable < request.Quantity)
    {
        // 400 Bad Request: No hay suficiente puestos para reducir
        return Results.BadRequest(new { Error = "No hay suficiente puestos para asignar", CurrentStock = item.ChairsAvailable });

    }
    var index = eventDb.IndexOf(item);
    eventDb[index] = item with { ChairsAvailable = item.ChairsAvailable - request.Quantity }; // Crea una nueva instancia con los puestos reducido

    return Results.Ok(new { Message = "Puestos actualizado", NewStock = eventDb[index].ChairsAvailable });
});

//Devolvemos las sillas en caso de que no se complete la transacción
app.MapPost("/api/events/release", (ReduceChairDTO request) =>
{
    var item = eventDb.FirstOrDefault(p => p.EventId == request.EventId);
    if (item is null) return Results.NotFound();

    var index = eventDb.IndexOf(item);
    eventDb[index] = item with { ChairsAvailable = item.ChairsAvailable + request.Quantity };
    Console.WriteLine($"[COMPENSACIÓN] Se devolvieron {request.Quantity} sillas al evento {item.Name}. Nuevo stock: {eventDb[index].ChairsAvailable}");
    return Results.Ok(new { Message = "Sillas liberadas por fallo de transacción", ChairsAvailable = eventDb[index].ChairsAvailable });

});

app.MapControllers();

app.Run();
