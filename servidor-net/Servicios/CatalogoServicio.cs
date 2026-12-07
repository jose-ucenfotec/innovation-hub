// Servicios/CatalogoServicio.cs · Antes: catalogos.repository.js + catalogos.controller.js
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Servicios;

public class CatalogoServicio
{
    private InnovationHubContext contexto;

    public CatalogoServicio(InnovationHubContext contexto)
    {
        this.contexto = contexto;
    }

    // Los tres catálogos ordenados por nombre, como Express (sort({ name: 1 }))
    public async Task<List<CategoriaDto>> CategoriasAsync()
    {
        return await contexto.Categorias
            .OrderBy(c => c.Nombre)
            .Select(c => new CategoriaDto(c.Id, c.Nombre, c.Icono))
            .ToListAsync();
    }

    public async Task<List<CompetenciaCatalogoDto>> CompetenciasAsync()
    {
        return await contexto.Competencias
            .OrderBy(c => c.Nombre)
            .Select(c => new CompetenciaCatalogoDto(c.Id, c.Nombre, c.Area))
            .ToListAsync();
    }

    public async Task<List<RolDto>> RolesAsync()
    {
        return await contexto.Roles
            .OrderBy(r => r.Nombre)
            .Select(r => new RolDto(r.Id, r.Nombre))
            .ToListAsync();
    }
}