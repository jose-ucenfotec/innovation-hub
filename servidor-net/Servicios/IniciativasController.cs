// Controllers/IniciativasController.cs · Antes: routes/iniciativas.routes.js + controllers/iniciativas.controller.js
// Recibe la petición, llama al servicio y traduce el resultado al código del contrato. No usa el DbContext.
using InnovationHubApi.Dtos;
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHubApi.Controllers;

[ApiController]
[Route("api/initiatives")]
public class IniciativasController : ControllerBase
{
    private static readonly GuardarIniciativaDto Vacia = new GuardarIniciativaDto(null, null, null, null, null, null, null, null, null, null, null);

    private IniciativaServicio servicio;

    public IniciativasController(IniciativaServicio servicio)
    {
        this.servicio = servicio;
    }

    // GET /api/initiatives?q=&type=&category=&skill=&status=&hasSpots=&owner=&member=&page=&size=&sort=   (acceso opcional)
    [HttpGet]
    public async Task<ActionResult> Listar([FromQuery] ConsultaIniciativasDto consulta)
    {
        (List<DetalleCampo> errores, IniciativaServicio.ConsultaLimpia limpia) = servicio.ValidarConsulta(consulta);
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));                       // 400
        return this.Responder(await servicio.ListarAsync(limpia, User.IdUsuario()));                  // 200 · 401
    }

    // GET /api/initiatives/5   (acceso opcional)
    [HttpGet("{id}")]
    public async Task<ActionResult> Obtener(string id)
    {
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());               // 404, como el CastError de Express
        return this.Responder(await servicio.ObtenerAsync(numero, User.IdUsuario()));                 // 200 · 401 · 404
    }

    // POST /api/initiatives
    [HttpPost]
    [Authorize]
    public async Task<ActionResult> Crear(GuardarIniciativaDto? datos)
    {
        datos ??= Vacia;
        List<DetalleCampo> errores = servicio.Validar(datos);
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));                       // 400
        Resultado<object> resultado = await servicio.CrearAsync(datos, User.IdUsuario()!.Value);
        return this.Responder(resultado, $"/api/initiatives/{IdDe(resultado.Valor)}");                // 201 + Location
    }

    // PUT /api/initiatives/5   (solo el propietario)
    [HttpPut("{id}")]
    [Authorize]
    public async Task<ActionResult> Modificar(string id, GuardarIniciativaDto? datos)
    {
        datos ??= Vacia;
        List<DetalleCampo> errores = servicio.Validar(datos);                                         // primero el cuerpo, como Express
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));                       // 400
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());               // 404
        return this.Responder(await servicio.ModificarAsync(numero, datos, User.IdUsuario()!.Value)); // 200 · 403 · 404 · 409
    }

    // DELETE /api/initiatives/5   (solo el propietario, y sin datos relacionados)
    [HttpDelete("{id}")]
    [Authorize]
    public async Task<ActionResult> Eliminar(string id)
    {
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());
        return this.Responder(await servicio.EliminarAsync(numero, User.IdUsuario()!.Value));         // 204 · 403 · 404 · 409
    }

    // POST /api/initiatives/5/archive   (solo el propietario)
    [HttpPost("{id}/archive")]
    [Authorize]
    public async Task<ActionResult> Archivar(string id)
    {
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());
        return this.Responder(await servicio.ArchivarAsync(numero, User.IdUsuario()!.Value));         // 200 · 403 · 404 · 409
    }

    // GET /api/initiatives/5/members   (acceso "full")
    [HttpGet("{id}/members")]
    public async Task<ActionResult> Miembros(string id)
    {
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());
        return this.Responder(await servicio.MiembrosAsync(numero, User.IdUsuario()));                // 200 · 401 · 403 · 404
    }

    // DELETE /api/initiatives/5/members/3   (solo el propietario)
    [HttpDelete("{id}/members/{userId}")]
    [Authorize]
    public async Task<ActionResult> RetirarMiembro(string id, string userId)
    {
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());
        return this.Responder(await servicio.RetirarMiembroAsync(numero, userId, User.IdUsuario()!.Value)); // 204 · 403 · 404 · 409
    }

    private static string? IdDe(object? dto) => dto switch
    {
        IniciativaDetalleDto d => d.Id,
        IniciativaResumenDto r => r.Id,
        _ => null
    };
}