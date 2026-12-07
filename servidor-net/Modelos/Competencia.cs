// Modelos/Competencia.cs · Una competencia del catálogo (Id de texto: 'comp-cloud')
namespace InnovationHubApi.Modelos;

public class Competencia
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string? Area { get; set; }

    // Muchos a muchos sin datos propios: las iniciativas que la requieren (tabla IniciativaCompetencias)
    public List<Iniciativa> Iniciativas { get; set; } = new List<Iniciativa>();
}