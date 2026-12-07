// Program.cs · Arranca el servidor (antes: server.js + app.js del servidor Express).
// Día 1: base de datos, servicios, CORS y controladores. El token y el formato de error se agregan el día 2.
using InnovationHubApi.Datos;
using InnovationHubApi.Servicios;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 1. Los controladores (las rutas)
builder.Services.AddControllers();

// 2. La base de datos: la cadena sale de User Secrets
string cadena = builder.Configuration.GetConnectionString("InnovationHub")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:InnovationHub en User Secrets.");
builder.Services.AddDbContext<InnovationHubContext>(opciones => opciones.UseSqlServer(cadena));

// 3. Los servicios: ASP.NET Core los crea y se los entrega a los controladores por el constructor
builder.Services.AddScoped<CatalogoServicio>();

// 4. CORS explícito: solo el cliente React
string origenCliente = builder.Configuration["OrigenCliente"] ?? "http://localhost:5173";
builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy("Cliente", politica => politica
        .WithOrigins(origenCliente)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders("Location"));
});

WebApplication app = builder.Build();

app.UseCors("Cliente");
app.MapControllers();

app.Run();