// Dtos/CatalogoDtos.cs · Lo que sale en GET /categories, /skills y /roles.
// Los nombres de las propiedades son los del contrato (en inglés); ASP.NET Core los escribe en camelCase.
namespace InnovationHubApi.Dtos;

public record CategoriaDto(string Id, string Name, string? Icon);     // { "id", "name", "icon" }
public record CompetenciaCatalogoDto(string Id, string Name, string? Area);
public record RolDto(string Id, string Name);