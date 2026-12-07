// Modelos/Usuario.cs · Un usuario: una fila de la tabla Usuarios
namespace InnovationHubApi.Modelos;

public class Usuario
{
    public int Id { get; set; }                                   // llave primaria
    public string Nombre { get; set; } = "";
    public string PrimerApellido { get; set; } = "";
    public string? SegundoApellido { get; set; }                  // acepta NULL
    public string Correo { get; set; } = "";                      // UNIQUE (RN-01)
    public string ContrasenaHash { get; set; } = "";              // el hash, nunca la contraseña
    public string TipoMiembro { get; set; } = "";                 // student · teacher · staff
    public string Carrera { get; set; } = "";
    public string? Biografia { get; set; }
    public byte HorasDisponibles { get; set; }                    // TINYINT
    public string? DetalleDisponibilidad { get; set; }
    public string? PortafolioUrl { get; set; }
    public string Estado { get; set; } = "active";                // active · inactive (RN-03)
    public DateTime? TerminosAceptadosEn { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }

    // Navegaciones
    public List<UsuarioCompetencia> Competencias { get; set; } = new List<UsuarioCompetencia>();
    public List<UsuarioInteres> Intereses { get; set; } = new List<UsuarioInteres>();
    public List<Iniciativa> IniciativasPropias { get; set; } = new List<Iniciativa>();     // las que es propietario
    public List<IniciativaMiembro> Membresias { get; set; } = new List<IniciativaMiembro>(); // los equipos donde está
    public List<Solicitud> Solicitudes { get; set; } = new List<Solicitud>();               // las que envió
}