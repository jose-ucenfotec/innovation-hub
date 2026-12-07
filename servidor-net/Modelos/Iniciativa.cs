// Modelos/Iniciativa.cs · Una iniciativa: una fila de la tabla Iniciativas
namespace InnovationHubApi.Modelos;

public class Iniciativa
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Tipo { get; set; } = "";                        // idea · need · challenge (RN-04)
    public string Resumen { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Problema { get; set; } = "";
    public string Beneficiarios { get; set; } = "";
    public string CategoriaId { get; set; } = "";                 // llave foránea → Categorias
    public byte IntegrantesEstimados { get; set; }                // TINYINT, incluye al propietario
    public string Visibilidad { get; set; } = "";                 // public · institutional · restricted · private
    public int PropietarioId { get; set; }                        // llave foránea → Usuarios (RN-02)
    public string Estado { get; set; } = "published";             // draft · published · forming · project · archived
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }

    // Navegaciones
    public Categoria Categoria { get; set; } = null!;
    public Usuario Propietario { get; set; } = null!;
    public List<Competencia> Competencias { get; set; } = new List<Competencia>();          // muchos a muchos (skip navigation)
    public List<IniciativaEtiqueta> Etiquetas { get; set; } = new List<IniciativaEtiqueta>();
    public List<IniciativaMiembro> Miembros { get; set; } = new List<IniciativaMiembro>();  // el equipo, sin el propietario
    public List<Solicitud> Solicitudes { get; set; } = new List<Solicitud>();
    public Proyecto? Proyecto { get; set; }                                                  // 1 a 0..1 (RN-18)
}