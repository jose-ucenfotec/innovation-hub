// Modelos/IniciativaMiembro.cs · Tabla intermedia iniciativa–usuario (el equipo), con datos propios:
// el rol y la fecha de ingreso. Por esos datos es una entidad y no una lista List<Usuario>.
namespace InnovationHubApi.Modelos;

public class IniciativaMiembro
{
    public int IniciativaId { get; set; }                         // llave primaria compuesta + foránea
    public int UsuarioId { get; set; }                            // llave primaria compuesta + foránea (RN-15)
    public string RolId { get; set; } = "";                       // llave foránea → Roles
    public DateTime FechaIngreso { get; set; }

    public Iniciativa Iniciativa { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
    public Rol Rol { get; set; } = null!;
}