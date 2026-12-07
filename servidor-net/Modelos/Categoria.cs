// Modelos/Categoria.cs · Una categoría del catálogo (Id de texto: 'cat-educacion')
namespace InnovationHubApi.Modelos;

public class Categoria
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string? Icono { get; set; }

    public List<Iniciativa> Iniciativas { get; set; } = new List<Iniciativa>();
}