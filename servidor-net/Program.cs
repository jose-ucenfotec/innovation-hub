// Program.cs · Arranca el servidor. Antes: server.js + app.js + middleware/ del servidor Express.
using System.Text.Encodings.Web;
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// ── 1. Controladores y JSON ─────────────────────────────────────────────
// El JSON sale igual que en Express: camelCase (por defecto), tildes sin escapar y fechas …T15:00:00.000Z
builder.Services
    .AddControllers(opciones => opciones.AllowEmptyInputInBodyModelBinding = true)   // sin cuerpo = DTO null
    .AddJsonOptions(opciones =>
    {
        opciones.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        opciones.JsonSerializerOptions.Converters.Add(new FechaUtcConverter());
    })
    // Si ASP.NET Core no puede leer el cuerpo, responde con el formato del contrato (no con el suyo)
    .ConfigureApiBehaviorOptions(opciones =>
    {
        opciones.InvalidModelStateResponseFactory = contexto =>
        {
            List<DetalleCampo> detalles = new List<DetalleCampo>();
            foreach (KeyValuePair<string, ModelStateEntry> entrada in contexto.ModelState)
            {
                foreach (ModelError error in entrada.Value.Errors)
                {
                    // Un texto que no es JSON: lo mismo que el entity.parse.failed de Express
                    if (!error.ErrorMessage.StartsWith("The JSON value could not be converted"))
                    {
                        return new BadRequestObjectResult(
                            Errores.Validacion(new List<DetalleCampo>(), "El cuerpo de la petición no es JSON válido."));
                    }
                }
                // Un campo con un tipo que no corresponde, por ejemplo "estimatedMembers": "cuatro"
                string campo = entrada.Key.StartsWith("$.") ? entrada.Key.Substring(2) : entrada.Key;
                detalles.Add(new DetalleCampo(campo, "El valor no tiene el formato correcto."));
            }
            return new BadRequestObjectResult(Errores.Validacion(detalles));
        };
    });
// Las respuestas que se escriben fuera de los controladores (401, 404, 500) usan el mismo formato
builder.Services.ConfigureHttpJsonOptions(opciones =>
{
    opciones.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    opciones.SerializerOptions.Converters.Add(new FechaUtcConverter());
});

// ── 2. Base de datos: la cadena sale de User Secrets (nunca del repositorio) ──
string cadena = builder.Configuration.GetConnectionString("InnovationHub")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:InnovationHub en User Secrets.");
builder.Services.AddDbContext<InnovationHubContext>(opciones => opciones.UseSqlServer(cadena));

// ── 3. Servicios: ASP.NET Core los crea y los entrega por el constructor ──
builder.Services.AddScoped<CatalogoServicio>();

// ── 4. CORS explícito: solo el cliente React (antes: cors({ origin: CLIENT_ORIGIN })) ──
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

// ── 6. Cualquier error inesperado: 500 sin trazas ni errores de la base ──
app.UseExceptionHandler(manejador => manejador.Run(async contexto =>
{
    contexto.Response.StatusCode = 500;
    await contexto.Response.WriteAsJsonAsync(Errores.Interno());
}));

// Las respuestas de error que ASP.NET Core deja sin cuerpo (por ejemplo, un verbo que la ruta no tiene)
app.UseStatusCodePages(async contexto =>
{
    HttpResponse respuesta = contexto.HttpContext.Response;
    HttpRequest peticion = contexto.HttpContext.Request;
    RespuestaError cuerpo = respuesta.StatusCode switch
    {
        401 => Errores.NoAutenticado(),
        403 => Errores.Prohibido(),
        404 or 405 => Errores.NoEncontrado($"La ruta {peticion.Method} {peticion.Path}{peticion.QueryString} no existe."),
        415 => Errores.Validacion(new List<DetalleCampo>(), "El cuerpo de la petición no es JSON válido."),
        _ => Errores.Interno()
    };
    if (respuesta.StatusCode == 405) respuesta.StatusCode = 404;    // como Express: la ruta no existe
    if (respuesta.StatusCode == 415) respuesta.StatusCode = 400;
    await respuesta.WriteAsJsonAsync(cuerpo);
});

app.UseCors("Cliente");
app.MapControllers();

// ── 7. Una ruta que no existe: 404 con el formato del contrato (antes: noEncontrado.js) ──
app.MapFallback(async contexto =>
{
    contexto.Response.StatusCode = 404;
    await contexto.Response.WriteAsJsonAsync(
        Errores.NoEncontrado($"La ruta {contexto.Request.Method} {contexto.Request.Path}{contexto.Request.QueryString} no existe."));
});

app.Run();