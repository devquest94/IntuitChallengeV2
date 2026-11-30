using ConsultasPlan.Data;
using ConsultasPlan.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Consultas")
        ?? throw new InvalidOperationException("Falta configurar la base de consultas.")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CalendarioConsultas>();
builder.Services.AddScoped<EscrituraSqlite>();
builder.Services.AddScoped<CupoNutricion>();
builder.Services.AddScoped<ConsultasService>();
builder.Services.AddScoped<AfiliadosService>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false)))
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
            new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Revisá los datos enviados.",
                Extensions = { ["code"] = "DATOS_INVALIDOS" }
            });
    });

builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var origenes = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(origenes)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (app.Configuration.GetValue<bool>("DatosDeEjemplo"))
        DbSeeder.Seed(db, scope.ServiceProvider.GetRequiredService<CalendarioConsultas>());
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler(error => error.Run(async context =>
{
    var excepcion = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var sqlite = excepcion as SqliteException ?? excepcion?.InnerException as SqliteException;
    var ocupado = sqlite?.SqliteErrorCode is 5 or 6;
    if (ocupado)
        context.Response.Headers.RetryAfter = "1";

    await Results.Problem(
        statusCode: ocupado ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status500InternalServerError,
        title: ocupado ? "Servicio ocupado" : "Error interno",
        detail: ocupado ? "La base está ocupada. Intentá de nuevo en unos segundos." : "Ocurrió un error al procesar la solicitud.",
        extensions: new Dictionary<string, object?> { ["code"] = ocupado ? "BASE_OCUPADA" : "ERROR_INTERNO" })
        .ExecuteAsync(context);
}));

app.UseCors();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();

public partial class Program;
