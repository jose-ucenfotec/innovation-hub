// Servicios/UsuarioServicio.cs · Antes: usuarios.service.js (perfilPropio) + serializarUsuarioPropio
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Servicios;

public class UsuarioServicio
{
    private InnovationHubContext contexto;

    public UsuarioServicio(InnovationHubContext contexto)
    {
        this.contexto = contexto;
    }

    // UserMe de un usuario activo, o null si no existe o está inactivo.
    // Select a DTO: EF arma un solo SELECT con lo necesario y nunca trae ContrasenaHash.
    public async Task<UsuarioPropioDto?> PerfilPropioAsync(int id)
    {
        return await contexto.Usuarios
            .Where(u => u.Id == id && u.Estado == "active")
            .Select(u => new UsuarioPropioDto(
                u.Id.ToString(),
                u.Nombre,
                u.PrimerApellido,
                u.SegundoApellido,
                u.Nombre + " " + u.PrimerApellido + (u.SegundoApellido != null ? " " + u.SegundoApellido : ""),
                u.TipoMiembro,
                u.Carrera,
                u.Biografia ?? "",
                u.Competencias
                    .OrderBy(c => c.Competencia.Nombre)
                    .Select(c => new CompetenciaUsuarioDto(c.CompetenciaId, c.Competencia.Nombre, c.Nivel))
                    .ToList(),
                u.Intereses.OrderBy(i => i.Interes).Select(i => i.Interes).ToList(),
                new DisponibilidadDto(u.HorasDisponibles, u.DetalleDisponibilidad ?? ""),
                u.PortafolioUrl,
                u.Correo,
                u.Estado,
                u.CreadoEn,
                u.ActualizadoEn))
            .AsSplitQuery()
            .FirstOrDefaultAsync();
    }
}