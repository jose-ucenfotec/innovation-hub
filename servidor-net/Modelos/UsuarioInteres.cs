// Modelos/UsuarioInteres.cs · Un interés de un usuario (antes, un texto del arreglo users.interests)
namespace InnovationHubApi.Modelos;

public class UsuarioInteres
{
    public int UsuarioId { get; set; }
    public string Interes { get; set; } = "";

    public Usuario Usuario { get; set; } = null!;
}