// Modelos/UsuarioCompetencia.cs · Tabla intermedia usuario–competencia, con dato propio (Nivel).
// Por ese dato propio es una entidad y no solo una lista de competencias.
namespace InnovationHubApi.Modelos;

public class UsuarioCompetencia
{
    public int UsuarioId { get; set; }                            // llave primaria compuesta + foránea
    public string CompetenciaId { get; set; } = "";               // llave primaria compuesta + foránea
    public string Nivel { get; set; } = "";                       // basic · intermediate · advanced

    public Usuario Usuario { get; set; } = null!;
    public Competencia Competencia { get; set; } = null!;
}