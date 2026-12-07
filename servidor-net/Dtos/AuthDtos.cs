// Dtos/AuthDtos.cs · Lo que entra y sale en /api/auth.
// Los campos de entrada son nullables (string?, bool?): pueden llegar vacíos y el servicio revisa cada uno,
// con un mensaje por campo, igual que auth.schemas.js en Express.
namespace InnovationHubApi.Dtos;

// Entrada: POST /api/auth/register
public record RegistroDto(
    string? FirstName,
    string? LastName,
    string? SecondLastName,
    string? Email,
    string? Password,
    string? ConfirmPassword,
    string? MemberType,
    string? Career,
    bool? AcceptTerms);

// Entrada: POST /api/auth/login
public record LoginDto(string? Email, string? Password);

// Salida: POST /api/auth/login → { token, tokenType, expiresAt, user }
public record SesionDto(string Token, string TokenType, DateTime ExpiresAt, UsuarioPropioDto User);