// Dtos/RespuestaError.cs · El formato de error del contrato (docs/api-contract.md, sección 1.3):
// { "error": { "code": "VALIDATION_ERROR", "message": "Hay datos inválidos.", "details": [ { "field", "message" } ] } }
// Antes: utils/ErrorApi.js + middleware/manejadorErrores.js del servidor Express.
namespace InnovationHubApi.Dtos;

public record DetalleCampo(string Field, string Message);                        // un mensaje por campo
public record CuerpoError(string Code, string Message, List<DetalleCampo> Details); // details siempre es un arreglo
public record RespuestaError(CuerpoError Error);                                 // la envoltura { "error": … }

// Los errores que se repiten, con los mismos códigos y mensajes de Express (ErrorApi.validacion, …)
public static class Errores
{
    public static RespuestaError Crear(string code, string message, List<DetalleCampo>? details = null)
    {
        return new RespuestaError(new CuerpoError(code, message, details ?? new List<DetalleCampo>()));
    }

    public static RespuestaError Validacion(List<DetalleCampo> details, string message = "Hay datos inválidos.")
    {
        return Crear("VALIDATION_ERROR", message, details);
    }

    public static RespuestaError NoAutenticado(string message = "Necesitás iniciar sesión.")
    {
        return Crear("UNAUTHORIZED", message);
    }

    public static RespuestaError CredencialesInvalidas()
    {
        return Crear("INVALID_CREDENTIALS", "Correo o contraseña incorrectos.");
    }

    public static RespuestaError Prohibido(string message = "No tenés permiso para realizar esta acción.")
    {
        return Crear("FORBIDDEN", message);
    }

    public static RespuestaError NoEncontrado(string message = "El recurso no existe.")
    {
        return Crear("NOT_FOUND", message);
    }

    public static RespuestaError Conflicto(string code, string message)
    {
        return Crear(code, message);
    }

    public static RespuestaError Interno()
    {
        return Crear("INTERNAL_ERROR", "Ocurrió un error inesperado.");
    }
}