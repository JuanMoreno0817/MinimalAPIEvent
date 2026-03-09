using Itm.Booking.Api.DTOs;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddHttpClient("EventClient", client =>
{
    client.BaseAddress = new Uri("http://localhost:5253");
    client.Timeout = TimeSpan.FromSeconds(5);
}).AddStandardResilienceHandler();

builder.Services.AddHttpClient("DiscountClient", client =>
{
    client.BaseAddress = new Uri("http://localhost:5261");
    client.Timeout = TimeSpan.FromSeconds(5);
}).AddStandardResilienceHandler();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapPost("/api/bookings", async (BookingRequestDTO request, IHttpClientFactory factory) =>
{
    var eventClient = factory.CreateClient("EventClient");
    var discountClient = factory.CreateClient("DiscountClient");

    try
    {
        // 1 VALIDACIÓN PARALELA
        var eventTask = eventClient.GetFromJsonAsync<EventResponse>($"/api/events/{request.EventId}");
        var discountTask = discountClient.GetAsync($"/api/discounts/{request.DiscountCode}");

        await Task.WhenAll(eventTask, discountTask);

        var eventData = await eventTask;

        decimal discountData = 0;

        if (discountTask.Result.IsSuccessStatusCode)
        {
            discountData = await discountTask.Result.Content.ReadFromJsonAsync<decimal>();
        }
        else
        {
            Console.WriteLine($"[BOOKING] Código de descuento inválido: {request.DiscountCode}");
        }

        // 2 MATEMÁTICAS
        var subtotal = eventData.Price * request.Tickets;
        var discountAmount = subtotal * discountData;
        var total = subtotal - discountAmount;

        // 3 RESERVAR SILLAS (Inicio SAGA)
        var reserveResponse = await eventClient.PostAsJsonAsync("/api/events/reserve",
            new { EventId = request.EventId, Quantity = request.Tickets });

        if (!reserveResponse.IsSuccessStatusCode)
            return Results.BadRequest("No hay sillas suficientes o el evento no existe.");

        // 4 SIMULACIÓN DE PAGO
        bool paymentSuccess = new Random().Next(1, 10) > 5;

        if (!paymentSuccess)
            throw new Exception("Fondos insuficientes en la tarjeta de crédito.");

        return Results.Ok(new { Status = "Éxito", Message = $"¡Disfruta el concierto ITM! TOTAL PAGO: ${total} COP" });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[SAGA] Error en pago: {ex.Message}. Liberando sillas...");

        await eventClient.PostAsJsonAsync("/api/events/release",
            new { EventId = request.EventId, Quantity = request.Tickets });

        return Results.Problem("El pago falló, las sillas fueron liberadas.");
    }
});

app.MapControllers();

app.MapReverseProxy();

app.Run();
record EventResponse(int EventId, string Name, decimal Price, int ChairsAvailable);
