// Dtos/IniciativaDtos.cs · Lo que entra y sale en /api/initiatives.
// Los nombres son los del contrato (en inglés); ASP.NET Core los escribe en camelCase.
using System.Text.Json.Serialization;

namespace InnovationHubApi.Dtos;

// ── Entrada ──────────────────────────────────────────────────
// POST y PUT /initiatives: el mismo cuerpo. No trae ownerId, status ni members: no se pueden enviar.
public record GuardarIniciativaDto(
    string? Title,
    string? Type,
    string? Summary,
    string? Description,
    string? Problem,
    string? Beneficiaries,
    string? CategoryId,
    List<string>? RequiredSkillIds,
    int? EstimatedMembers,
    string? Visibility,
    List<string>? Tags);

// GET /initiatives?q=…&type=…: todo llega como texto de la dirección, y el servicio revisa cada valor
public record ConsultaIniciativasDto(
    string? Q, string? Type, string? Category, string? Skill, string? Status, string? HasSpots,
    string? Owner, string? Member, string? Page, string? Size, string? Sort);

// ── Partes de las respuestas ─────────────────────────────────
public record CompetenciaDto(string Id, string Name);                                   // { id, name }
public record PropietarioDto(string Id, string FullName);                               // owner
public record MiembroDto(string UserId, string FullName, string Career, RolDto Role, DateTime JoinedAt);
public record RelacionesDto(int Members, int Requests, bool HasProject);                // solo para el propietario

// ── Salida: las tres representaciones del contrato (sección 3) ──
// InitiativeSummary: lo único que ve quien tiene acceso "summary" (RN-20)
public record IniciativaResumenDto(
    string Id, string AccessLevel, string Title, string Type, string Summary,
    CategoriaDto? Category, List<CompetenciaDto> RequiredSkills, string Visibility);

// InitiativeItem: en los listados, con acceso "full"
public record IniciativaItemDto(
    string Id, string AccessLevel, string Title, string Type, string Summary,
    CategoriaDto? Category, List<CompetenciaDto> RequiredSkills, string Visibility,
    List<string> Tags, string Status, int EstimatedMembers, int MemberCount, int AvailableSpots,
    PropietarioDto Owner, string? ProjectId, DateTime CreatedAt, DateTime UpdatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RelacionesDto? Relations);

// InitiativeDetail: GET /initiatives/{id} con acceso "full"
public record IniciativaDetalleDto(
    string Id, string AccessLevel, string Title, string Type, string Summary,
    CategoriaDto? Category, List<CompetenciaDto> RequiredSkills, string Visibility,
    List<string> Tags, string Status, int EstimatedMembers, int MemberCount, int AvailableSpots,
    PropietarioDto Owner, string? ProjectId, DateTime CreatedAt, DateTime UpdatedAt,
    string Description, string Problem, string Beneficiaries, List<MiembroDto> Members,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RelacionesDto? Relations);