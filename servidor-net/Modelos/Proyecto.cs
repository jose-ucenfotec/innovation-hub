// Modelos/Proyecto.cs · Un proyecto: una fila de la tabla Proyectos.
// Su CRUD no se migra en esta entrega, pero la tabla se usa para projectId y RN-09 / RN-19.
namespace InnovationHubApi.Modelos;

public class Proyecto
{
    public int Id { get; set; }
    public int IniciativaId { get; set; }                         // llave foránea UNIQUE → Iniciativas (RN-18)
    public string Nombre { get; set; } = "";
    public string Objetivo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public DateOnly FechaInicio { get; set; }                     // DATE
    public DateOnly? FechaFinEstimada { get; set; }
    public string? RepositorioUrl { get; set; }
    public string Estado { get; set; } = "planning";
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }

    public Iniciativa Iniciativa { get; set; } = null!;
    public List<ProyectoTecnologia> Tecnologias { get; set; } = new List<ProyectoTecnologia>();
}