// Controllers/AuthController.cs · Antes: routes/auth.routes.js + controllers/auth.controller.js
// El controlador no toca la base: llama al servicio y traduce el resultado al código del contrato.
using InnovationHubApi.Dtos;
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHubApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private static readonly RegistroDto RegistroVacio = new RegistroDto(null, null, null, null, null, null, null, null, null);

    private AuthServicio servicio;
    private UsuarioServicio usuarios;

    public AuthController(AuthServicio servicio, UsuarioServicio usuarios)
    {
        this.servicio = servicio;
        this.usuarios = usuarios;
    }

    // POST /api/auth/register  →  201 UserMe + Location · 400 · 409 EMAIL_TAKEN
    [HttpPost("register")]
    public async Task<ActionResult<UsuarioPropioDto>> Registrar(RegistroDto? datos)
    {
        datos ??= RegistroVacio;                                           // sin cuerpo: un error por campo
        List<DetalleCampo> errores = servicio.ValidarRegistro(datos);
        if (errores.Count > 0)
        {
            return BadRequest(Errores.Validacion(errores));                           // 400
        }
        int? id = await servicio.CorreoUsadoAsync(datos.Email) ? null : await servicio.RegistrarAsync(datos);
        if (id == null)
        {
            return Conflict(Errores.Conflicto("EMAIL_TAKEN", "Ya existe una cuenta con ese correo."));   // 409
        }
        UsuarioPropioDto? perfil = await usuarios.PerfilPropioAsync(id.Value);
        return Created($"/api/users/{id}", perfil);                                   // 201 + Location
    }

    // POST /api/auth/login  →  200 { token, tokenType, expiresAt, user } · 400 · 401 INVALID_CREDENTIALS
    [HttpPost("login")]
    public async Task<ActionResult<SesionDto>> IniciarSesion(LoginDto? datos)
    {
        datos ??= new LoginDto(null, null);
        List<DetalleCampo> errores = servicio.ValidarLogin(datos);
        if (errores.Count > 0)
        {
            return BadRequest(Errores.Validacion(errores));                           // 400
        }
        SesionDto? sesion = await servicio.IniciarSesionAsync(datos);
        if (sesion == null)
        {
            return Unauthorized(Errores.CredencialesInvalidas());                     // 401
        }
        return Ok(sesion);                                                            // 200
    }

    // POST /api/auth/logout  →  204, el token queda revocado · 401
    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult> CerrarSesion()
    {
        await servicio.CerrarSesionAsync(User.IdToken()!.Value, User.VenceEn());
        return NoContent();                                                           // 204
    }

    // GET /api/auth/me  →  200 UserMe · 401
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UsuarioPropioDto>> Yo()
    {
        UsuarioPropioDto? perfil = await usuarios.PerfilPropioAsync(User.IdUsuario()!.Value);
        if (perfil == null)
        {
            return Unauthorized(Errores.NoAutenticado("La cuenta no existe o está inactiva."));
        }
        return Ok(perfil);
    }
}