// Modelos/ProyectoTecnologia.cs · Una tecnología de un proyecto (antes, un texto del arreglo technologies)
namespace InnovationHubApi.Modelos;

public class ProyectoTecnologia
{
    public int ProyectoId { get; set; }
    public string Tecnologia { get; set; } = "";

    public Proyecto Proyecto { get; set; } = null!;
}