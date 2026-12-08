// Dtos/PaginaDto.cs · Una página de un listado: { items, page, size, totalItems, totalPages } (contrato, 1.2)
namespace InnovationHubApi.Dtos;

public record PaginaDto<T>(List<T> Items, int Page, int Size, int TotalItems, int TotalPages);