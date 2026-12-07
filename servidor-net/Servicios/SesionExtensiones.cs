// Servicios/SesionExtensiones.cs · Lee del token quién hace la petición (antes: req.usuario y req.token).
using System.Security.Claims;

namespace InnovationHubApi.Servicios;

public static class SesionExtensiones
{
    // El Id del usuario sale del claim "sub" del token; null si no hay sesión
    public static int? IdUsuario(this ClaimsPrincipal usuario)
    {
        string? sub = usuario.FindFirst("sub")?.Value;
        return int.TryParse(sub, out int id) ? id : null;
    }

    // El identificador del token (jti) y su vencimiento (exp, en segundos desde 1970): los usa el logout
    public static Guid? IdToken(this ClaimsPrincipal usuario)
    {
        return Guid.TryParse(usuario.FindFirst("jti")?.Value, out Guid jti) ? jti : null;
    }

    public static DateTime VenceEn(this ClaimsPrincipal usuario)
    {
        long segundos = long.Parse(usuario.FindFirst("exp")?.Value ?? "0");
        return DateTimeOffset.FromUnixTimeSeconds(segundos).UtcDateTime;
    }
}