// Modelos/Solicitud.cs · Una solicitud de participación: una fila de la tabla Solicitudes
namespace InnovationHubApi.Modelos;

public class Solicitud
{
    public int Id { get; set; }
    public int IniciativaId { get; set; }                         // llave foránea → Iniciativas
    public int UsuarioId { get; set; }                            // llave foránea → Usuarios (el solicitante)
    public string Mensaje { get; set; } = "";
    public string CompetenciaOfrecidaId { get; set; } = "";       // llave foránea → Competencias
    public string RolId { get; set; } = "";                       // llave foránea → Roles
    public string Disponibilidad { get; set; } = "";              // "3 h/semana"
    public string Estado { get; set; } = "pending";               // pending · accepted · rejected · cancelled
    public string? ComentarioDecision { get; set; }
    public DateTime? DecididaEn { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }

    public Iniciativa Iniciativa { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
    public Competencia CompetenciaOfrecida { get; set; } = null!;
    public Rol Rol { get; set; } = null!;
}