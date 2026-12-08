// Controllers/Respuestas.cs · Traduce el resultado de un servicio al código HTTP del contrato.
// Es lo único que hace el controlador con lo que devuelve el servicio.
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHubApi.Controllers;

public static class Respuestas
{
    public static ActionResult Responder<T>(this ControllerBase controlador, Resultado<T> resultado, string? ubicacion = null)
    {
        return resultado.Tipo switch
        {
            TipoResultado.Hecho => controlador.Ok(resultado.Valor),                          // 200
            TipoResultado.Creado => controlador.Created(ubicacion, resultado.Valor),          // 201 + Location
            TipoResultado.SinContenido => controlador.NoContent(),                            // 204
            TipoResultado.Invalido => controlador.BadRequest(resultado.Error),                // 400
            TipoResultado.NoAutenticado => controlador.Unauthorized(resultado.Error),         // 401
            TipoResultado.SinPermiso => controlador.StatusCode(403, resultado.Error),         // 403
            TipoResultado.NoExiste => controlador.NotFound(resultado.Error),                  // 404
            _ => controlador.Conflict(resultado.Error)                                        // 409
        };
    }
}