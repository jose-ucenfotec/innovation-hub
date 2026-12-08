// Dtos/SolicitudDtos.cs · Lo que entra y sale en las rutas de solicitudes.
namespace InnovationHubApi.Dtos;

// ── Entrada ──────────────────────────────────────────────────
// POST /initiatives/{id}/requests y PUT /requests/{id}: el mismo cuerpo
public record GuardarSolicitudDto(string? Message, string? OfferedSkillId, string? RoleId, string? Availability);

// POST /requests/{id}/decision
public record DecisionDto(string? Decision, string? Comment);

// GET /requests/mine y /requests/received: los filtros llegan como texto
public record ConsultaSolicitudesDto(
    string? Status, string? Skill, string? Role, string? From, string? To, string? InitiativeId,
    string? Page, string? Size, string? Sort);

// ── Salida: la representación Request del contrato ───────────
public record IniciativaRefDto(string Id, string Title);
public record SolicitanteDto(string Id, string FullName, string Career, List<CompetenciaUsuarioDto> Skills);
public record DecisionInfoDto(string? Comment, DateTime DecidedAt);

public record SolicitudDto(
    string Id,
    IniciativaRefDto Initiative,
    SolicitanteDto Applicant,
    string Message,
    CompetenciaDto OfferedSkill,
    RolDto Role,
    string Availability,
    string Status,
    DecisionInfoDto? Decision,      // null mientras está pendiente o si se canceló
    DateTime CreatedAt,
    DateTime UpdatedAt);