// Servicios/Reglas.cs · Las reglas de negocio puras: no consultan la base ni saben de HTTP.
// Antes: services/reglas.js del servidor Express.
namespace InnovationHubApi.Servicios;

public static class Reglas
{
    public static readonly List<string> Tipos = new List<string> { "idea", "need", "challenge" };                          // RN-04
    public static readonly List<string> Visibilidades = new List<string> { "public", "institutional", "restricted", "private" }; // RN-05
    public static readonly List<string> EstadosIniciativa = new List<string> { "draft", "published", "forming", "project", "archived" };
    public static readonly List<string> EstadosSolicitud = new List<string> { "pending", "accepted", "rejected", "cancelled" };
    public static readonly List<string> EstadosQueReciben = new List<string> { "published", "forming" };

    // RN-16: el propietario cuenta como integrante sin solicitud
    public static int Integrantes(int miembros) => miembros + 1;
    public static int EspaciosDisponibles(int estimados, int miembros) => Math.Max(0, estimados - Integrantes(miembros));

    // RN-20 · Los cuatro niveles: "full" ve todo · "summary" solo el resumen · "login" debe iniciar sesión · "none" no existe para él
    public static string NivelDeAcceso(string visibilidad, bool esPropietarioOMiembro, bool haySesion)
    {
        if (esPropietarioOMiembro) return "full";
        return visibilidad switch
        {
            "public" => "full",
            "institutional" => haySesion ? "full" : "login",
            "restricted" => "summary",
            _ => "none"
        };
    }

    // Al solicitar, en orden fijo: primero quién es, luego el estado, luego el cupo y al final los duplicados.
    // Devuelve el código y el mensaje del 409, o null si se puede solicitar.
    public static (string Codigo, string Mensaje)? VerificarSolicitud(
        bool esPropietario, bool esMiembro, string estado, int estimados, int miembros, bool tienePendiente)
    {
        if (esPropietario) return ("SELF_REQUEST", "No podés solicitar participación en tu propia iniciativa.");          // RN-10
        if (esMiembro) return ("ALREADY_MEMBER", "Ya formás parte del equipo de esta iniciativa.");                       // RN-15
        if (!EstadosQueReciben.Contains(estado)) return ("INITIATIVE_CLOSED", "Esta iniciativa ya no recibe solicitudes.");
        if (EspaciosDisponibles(estimados, miembros) == 0) return ("NO_SPOTS", "La iniciativa ya completó los espacios previstos.");
        if (tienePendiente) return ("DUPLICATE_PENDING", "Ya tenés una solicitud pendiente para esta iniciativa.");      // RN-11
        return null;
    }
}