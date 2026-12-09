// Controllers/SolicitudesController.cs · Antes: routes/solicitudes.routes.js + controllers/solicitudes.controller.js
// Todo el recurso requiere sesión. No usa el DbContext: recibe el servicio por el constructor.
using InnovationHubApi.Dtos;
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHubApi.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize]
public class SolicitudesController : ControllerBase
{
    private static readonly GuardarSolicitudDto Vacia = new GuardarSolicitudDto(null, null, null, null);

    private SolicitudServicio servicio;

    public SolicitudesController(SolicitudServicio servicio)
    {
        this.servicio = servicio;
    }

    // POST /api/initiatives/5/requests   (la ruta cuelga de la iniciativa, como en el contrato)
    [HttpPost("/api/initiatives/{id}/requests")]
    public async Task<ActionResult> Crear(string id, GuardarSolicitudDto? datos)
    {
        datos ??= Vacia;
        List<DetalleCampo> errores = servicio.Validar(datos);
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));                       // 400
        if (!int.TryParse(id, out int iniciativaId)) return NotFound(Errores.NoEncontrado());          // 404
        Resultado<SolicitudDto> resultado = await servicio.CrearAsync(iniciativaId, datos, User.IdUsuario()!.Value);
        return this.Responder(resultado, $"/api/requests/{resultado.Valor?.Id}");                      // 201 · 404 · 409 · 400
    }

    // GET /api/requests/mine?status=&page=&size=&sort=
    [HttpGet("mine")]
    public async Task<ActionResult> Mias([FromQuery] ConsultaSolicitudesDto consulta)
    {
        (List<DetalleCampo> errores, SolicitudServicio.ConsultaLimpia limpia) = servicio.ValidarConsulta(consulta, false);
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));
        return Ok(await servicio.MiasAsync(limpia, User.IdUsuario()!.Value));
    }

    // GET /api/requests/received?initiativeId=&status=&skill=&role=&from=&to=&page=&size=&sort=
    [HttpGet("received")]
    public async Task<ActionResult> Recibidas([FromQuery] ConsultaSolicitudesDto consulta)
    {
        (List<DetalleCampo> errores, SolicitudServicio.ConsultaLimpia limpia) = servicio.ValidarConsulta(consulta, true);
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));
        return Ok(await servicio.RecibidasAsync(limpia, User.IdUsuario()!.Value));
    }

    // GET /api/requests/3   (el solicitante o el propietario de la iniciativa)
    [HttpGet("{id}")]
    public async Task<ActionResult> Obtener(string id)
    {
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());
        return this.Responder(await servicio.ObtenerAsync(numero, User.IdUsuario()!.Value));           // 200 · 403 · 404
    }

    // PUT /api/requests/3   (el solicitante, mientras esté pendiente)
    [HttpPut("{id}")]
    public async Task<ActionResult> Modificar(string id, GuardarSolicitudDto? datos)
    {
        datos ??= Vacia;
        List<DetalleCampo> errores = servicio.Validar(datos);
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());
        return this.Responder(await servicio.ModificarAsync(numero, datos, User.IdUsuario()!.Value));  // 200 · 403 · 404 · 409
    }

    // POST /api/requests/3/cancel   (el solicitante, mientras esté pendiente)
    [HttpPost("{id}/cancel")]
    public async Task<ActionResult> Cancelar(string id)
    {
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());
        return this.Responder(await servicio.CancelarAsync(numero, User.IdUsuario()!.Value));          // 200 · 403 · 404 · 409
    }

    // POST /api/requests/3/decision   (el propietario de la iniciativa)
    [HttpPost("{id}/decision")]
    public async Task<ActionResult> Decidir(string id, DecisionDto? datos)
    {
        datos ??= new DecisionDto(null, null);
        List<DetalleCampo> errores = servicio.ValidarDecision(datos);
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));
        if (!int.TryParse(id, out int numero)) return NotFound(Errores.NoEncontrado());
        return this.Responder(await servicio.DecidirAsync(numero, datos, User.IdUsuario()!.Value));    // 200 · 403 · 404 · 409
    }
}