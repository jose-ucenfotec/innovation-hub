// Dtos/UsuarioDtos.cs · Las representaciones de un usuario del contrato (UserPublic y UserMe).
// Ninguna incluye la contraseña ni su hash.
namespace InnovationHubApi.Dtos;

public record CompetenciaUsuarioDto(string SkillId, string Name, string Level);     // { skillId, name, level }
public record DisponibilidadDto(int HoursPerWeek, string Detail);                  // { hoursPerWeek, detail }

// UserMe = UserPublic + email, status, createdAt, updatedAt (GET /auth/me, login y registro)
public record UsuarioPropioDto(
    string Id,
    string FirstName,
    string LastName,
    string? SecondLastName,
    string FullName,
    string MemberType,
    string Career,
    string Bio,
    List<CompetenciaUsuarioDto> Skills,
    List<string> Interests,
    DisponibilidadDto Availability,
    string? PortfolioUrl,
    string Email,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);