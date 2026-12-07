// Controllers/CatalogosController.cs · Antes: catalogos.routes.js. Rutas públicas.
using InnovationHubApi.Dtos;
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHubApi.Controllers;

[ApiController]
[Route("api")]
public class CatalogosController : ControllerBase
{
    private CatalogoServicio servicio;

    public CatalogosController(CatalogoServicio servicio)
    {
        this.servicio = servicio;
    }

    // GET /api/categories
    [HttpGet("categories")]
    public async Task<ActionResult<List<CategoriaDto>>> Categorias()
    {
        return Ok(await servicio.CategoriasAsync());
    }

    // GET /api/skills
    [HttpGet("skills")]
    public async Task<ActionResult<List<CompetenciaCatalogoDto>>> Competencias()
    {
        return Ok(await servicio.CompetenciasAsync());
    }

    // GET /api/roles
    [HttpGet("roles")]
    public async Task<ActionResult<List<RolDto>>> Roles()
    {
        return Ok(await servicio.RolesAsync());
    }
}