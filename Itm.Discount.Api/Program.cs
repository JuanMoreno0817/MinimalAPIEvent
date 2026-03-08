using Itm.Discount.Api.DTOs;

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
var discountDb = new List<PromotionDTO> {
    new("ITM50", 0.5m),
    new("UPB50", 0.5m)
};

app.MapGet("/api/discounts/{code}", (string code) =>
{
    var item = discountDb.FirstOrDefault(p => p.Code == code);

    return item is not null ? Results.Ok(item.percentage) : Results.NotFound();
});

app.MapControllers();

app.Run();
