// Modelos/IniciativaEtiqueta.cs · Una etiqueta de una iniciativa (antes, un texto del arreglo tags)
namespace InnovationHubApi.Modelos;

public class IniciativaEtiqueta
{
    public int IniciativaId { get; set; }
    public string Etiqueta { get; set; } = "";

    public Iniciativa Iniciativa { get; set; } = null!;
}