// Modelos/TokenRevocado.cs · Un token cerrado con POST /auth/logout
namespace InnovationHubApi.Modelos;

public class TokenRevocado
{
    public Guid Jti { get; set; }                                 // el identificador del JWT
    public DateTime ExpiraEn { get; set; }                        // cuándo vence el token
}