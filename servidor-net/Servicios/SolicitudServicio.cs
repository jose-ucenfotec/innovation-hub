// Servicios/SolicitudServicio.cs · El CRUD de solicitudes de participación (categoría B).
// Antes: validators/solicitudes.schemas.js + services/solicitudes.service.js
//        + repositories/solicitudes.repository.js + serializarSolicitud del servidor Express.
using System.Data;
using System.Text.RegularExpressions;
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using InnovationHubApi.Modelos;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Servicios;

public class SolicitudServicio
{
    private static readonly Regex RegexDisponibilidad = new Regex(@"^\d{1,2}\s?h\/semana$", RegexOptions.IgnoreCase);
    private static readonly Regex RegexFecha = new Regex(@"^\d{4}-\d{2}-\d{2}$");
    private static readonly List<string> Ordenes = new List<string> { "createdAt", "updatedAt" };

    private InnovationHubContext contexto;
    private IniciativaServicio iniciativas;

    public SolicitudServicio(InnovationHubContext contexto, IniciativaServicio iniciativas)
    {
        this.contexto = contexto;
        this.iniciativas = iniciativas;
    }

    // ══ VALIDAR ═════════════════════════════════════════════════
    // El cuerpo de crear y modificar: un mensaje por campo, como cuerpoSolicitud de Express
    public List<DetalleCampo> Validar(GuardarSolicitudDto d)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        Validacion.Agregar(errores, "message", Validacion.RevisarLargo(d.Message, 15, 300));
        if (string.IsNullOrEmpty(d.OfferedSkillId)) Validacion.Agregar(errores, "offeredSkillId", "Elegí una competencia.");
        if (string.IsNullOrEmpty(d.RoleId)) Validacion.Agregar(errores, "roleId", "Elegí un rol.");
        if (d.Availability == null) Validacion.Agregar(errores, "availability", Validacion.Obligatorio);
        else if (!RegexDisponibilidad.IsMatch(d.Availability.Trim()))
            Validacion.Agregar(errores, "availability", "Usá el formato \"N h/semana\", por ejemplo 4 h/semana.");
        return errores;
    }

    public List<DetalleCampo> ValidarDecision(DecisionDto d)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        if (d.Decision != "accepted" && d.Decision != "rejected")
            Validacion.Agregar(errores, "decision", "La decisión debe ser accepted o rejected.");
        if (d.Comment != null && d.Comment.Trim().Length > 300)
            Validacion.Agregar(errores, "comment", "No debe superar los 300 caracteres.");
        return errores;
    }

    // La competencia ofrecida debe estar en el perfil Y ser requerida por la iniciativa; el rol debe existir
    private async Task<List<DetalleCampo>> ValidarContenidoAsync(GuardarSolicitudDto d, int iniciativaId, int uid)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        bool ofrecible = await contexto.UsuarioCompetencias.AnyAsync(uc => uc.UsuarioId == uid && uc.CompetenciaId == d.OfferedSkillId
            && contexto.Iniciativas.Any(i => i.Id == iniciativaId && i.Competencias.Any(c => c.Id == d.OfferedSkillId)));
        if (!ofrecible)
            Validacion.Agregar(errores, "offeredSkillId", "Elegí una competencia que la iniciativa requiera y que tengas en tu perfil.");
        if (!await contexto.Roles.AnyAsync(r => r.Id == d.RoleId))
            Validacion.Agregar(errores, "roleId", "Elegí un rol válido.");
        return errores;
    }

    // ══ CREAR ═══════════════════════════════════════════════════
    // POST /initiatives/{id}/requests · las reglas en el orden del contrato, y después el contenido
    public async Task<Resultado<SolicitudDto>> CrearAsync(int iniciativaId, GuardarSolicitudDto d, int uid)
    {
        Resultado<IniciativaServicio.Acceso> acceso = await iniciativas.CargarVisibleAsync(iniciativaId, uid);
        if (acceso.EsError) return acceso.Como<SolicitudDto>();
        IniciativaServicio.Acceso a = acceso.Valor!;

        bool tienePendiente = await contexto.Solicitudes
            .AnyAsync(s => s.IniciativaId == iniciativaId && s.UsuarioId == uid && s.Estado == "pending");
        var regla = Reglas.VerificarSolicitud(a.PropietarioId == uid, a.SoyMiembro, a.Estado, a.IntegrantesEstimados, a.Miembros, tienePendiente);
        if (regla != null) return Resultado<SolicitudDto>.Conflicto(regla.Value.Codigo, regla.Value.Mensaje);

        List<DetalleCampo> errores = await ValidarContenidoAsync(d, iniciativaId, uid);
        if (errores.Count > 0) return Resultado<SolicitudDto>.Invalido(errores);

        DateTime ahora = DateTime.UtcNow;
        Solicitud nueva = new Solicitud
        {
            IniciativaId = iniciativaId,
            UsuarioId = uid,                           // el solicitante sale del token
            Mensaje = d.Message!.Trim(),
            CompetenciaOfrecidaId = d.OfferedSkillId!,
            RolId = d.RoleId!,
            Disponibilidad = d.Availability!.Trim(),
            Estado = "pending",
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };
        contexto.Solicitudes.Add(nueva);
        try
        {
            await contexto.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
        {
            // Dos peticiones al mismo tiempo: el índice único filtrado de la base rechaza la segunda (RN-11)
            return Resultado<SolicitudDto>.Conflicto("DUPLICATE_PENDING", "Ya tenés una solicitud pendiente para esta iniciativa.");
        }
        return Resultado<SolicitudDto>.Creado((await LeerAsync(nueva.Id))!);
    }

    // ══ LISTAR ══════════════════════════════════════════════════
    public record ConsultaLimpia(int Page, int Size, string? Sort, string? Status, string? Skill, string? Role,
        DateTime? Desde, DateTime? Hasta, int? IniciativaId);

    public (List<DetalleCampo> Errores, ConsultaLimpia Consulta) ValidarConsulta(ConsultaSolicitudesDto q, bool recibidas)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        (int page, int size) = Validacion.RevisarPaginacion(q.Page, q.Size, errores);
        string? estado = Validacion.RevisarOpcion(q.Status, "status", Reglas.EstadosSolicitud, errores);
        if (!recibidas) return (errores, new ConsultaLimpia(page, size, q.Sort, estado, null, null, null, null, null));

        string? competencia = Validacion.RevisarFiltro(q.Skill, "skill", 40, errores);
        string? rol = Validacion.RevisarFiltro(q.Role, "role", 40, errores);
        DateTime? desde = RevisarFecha(q.From, "from", errores);
        DateTime? hasta = RevisarFecha(q.To, "to", errores);
        int? iniciativaId = Validacion.RevisarId(q.InitiativeId, "initiativeId", errores);
        if (desde != null && hasta != null && desde > hasta)
            Validacion.Agregar(errores, "from", "La fecha inicial no puede ser posterior a la final.");
        return (errores, new ConsultaLimpia(page, size, q.Sort, estado, competencia, rol, desde, hasta, iniciativaId));
    }

    private static DateTime? RevisarFecha(string? valor, string campo, List<DetalleCampo> errores)
    {
        if (valor == null) return null;
        if (!RegexFecha.IsMatch(valor) || !DateTime.TryParse(valor, out DateTime fecha))
        {
            Validacion.Agregar(errores, campo, "Usá el formato AAAA-MM-DD.");
            return null;
        }
        return DateTime.SpecifyKind(fecha, DateTimeKind.Utc);
    }

    // GET /requests/mine · las que envió quien pregunta
    public async Task<PaginaDto<SolicitudDto>> MiasAsync(ConsultaLimpia q, int uid)
    {
        IQueryable<Solicitud> consulta = contexto.Solicitudes.Where(s => s.UsuarioId == uid);
        if (q.Status != null) consulta = consulta.Where(s => s.Estado == q.Status);
        return await PaginarAsync(consulta, q);
    }

    // GET /requests/received · las de las iniciativas propias, con filtros
    public async Task<PaginaDto<SolicitudDto>> RecibidasAsync(ConsultaLimpia q, int uid)
    {
        IQueryable<Solicitud> consulta = contexto.Solicitudes.Where(s => s.Iniciativa.PropietarioId == uid);
        if (q.IniciativaId != null) consulta = consulta.Where(s => s.IniciativaId == q.IniciativaId);
        if (q.Status != null) consulta = consulta.Where(s => s.Estado == q.Status);
        if (q.Skill != null) consulta = consulta.Where(s => s.CompetenciaOfrecidaId == q.Skill);
        if (q.Role != null) consulta = consulta.Where(s => s.RolId == q.Role);
        if (q.Desde != null) consulta = consulta.Where(s => s.CreadoEn >= q.Desde);
        if (q.Hasta != null)
        {
            DateTime finDelDia = q.Hasta.Value.AddDays(1);
            consulta = consulta.Where(s => s.CreadoEn < finDelDia);
        }
        return await PaginarAsync(consulta, q);
    }

    // Cuenta, ordena (lista blanca, desempata por Id) y trae solo la página con Skip y Take
    private async Task<PaginaDto<SolicitudDto>> PaginarAsync(IQueryable<Solicitud> consulta, ConsultaLimpia q)
    {
        int total = await consulta.CountAsync();
        string orden = q.Sort != null && Ordenes.Contains(q.Sort.TrimStart('-')) ? q.Sort : "-createdAt";
        bool descendente = orden.StartsWith('-');
        IOrderedQueryable<Solicitud> ordenada = orden.TrimStart('-') == "updatedAt"
            ? (descendente ? consulta.OrderByDescending(s => s.ActualizadoEn) : consulta.OrderBy(s => s.ActualizadoEn))
            : (descendente ? consulta.OrderByDescending(s => s.CreadoEn) : consulta.OrderBy(s => s.CreadoEn));
        List<SolicitudDto> items = await AProyeccion(ordenada.ThenBy(s => s.Id).Skip((q.Page - 1) * q.Size).Take(q.Size))
            .AsSplitQuery()
            .ToListAsync();
        return new PaginaDto<SolicitudDto>(items, q.Page, q.Size, total, Math.Max(1, (int)Math.Ceiling(total / (double)q.Size)));
    }

    // ══ CONSULTAR UNA ═══════════════════════════════════════════
    // GET /requests/{id} · solo el solicitante o el propietario de la iniciativa
    public async Task<Resultado<SolicitudDto>> ObtenerAsync(int id, int uid)
    {
        Resultado<Partes> partes = await CargarAsync(id, uid);
        if (partes.EsError) return partes.Como<SolicitudDto>();
        if (!partes.Valor!.EsSolicitante && !partes.Valor.EsDueno)
            return Resultado<SolicitudDto>.SinPermiso("No tenés acceso a esta solicitud.");
        return Resultado<SolicitudDto>.Hecho((await LeerAsync(id))!);
    }

    // ══ MODIFICAR ═══════════════════════════════════════════════
    // PUT /requests/{id} · RN-12: solo el solicitante y solo mientras está pendiente
    public async Task<Resultado<SolicitudDto>> ModificarAsync(int id, GuardarSolicitudDto d, int uid)
    {
        Resultado<Partes> partes = await CargarPropiaPendienteAsync(id, uid, "Solo las solicitudes pendientes pueden modificarse.");
        if (partes.EsError) return partes.Como<SolicitudDto>();
        List<DetalleCampo> errores = await ValidarContenidoAsync(d, partes.Valor!.IniciativaId, uid);
        if (errores.Count > 0) return Resultado<SolicitudDto>.Invalido(errores);

        Solicitud solicitud = (await contexto.Solicitudes.FindAsync(id))!;     // traer, cambiar y guardar
        solicitud.Mensaje = d.Message!.Trim();
        solicitud.CompetenciaOfrecidaId = d.OfferedSkillId!;
        solicitud.RolId = d.RoleId!;
        solicitud.Disponibilidad = d.Availability!.Trim();
        solicitud.ActualizadoEn = DateTime.UtcNow;
        await contexto.SaveChangesAsync();
        return Resultado<SolicitudDto>.Hecho((await LeerAsync(id))!);
    }

    // ══ CANCELAR (el «eliminar» de este CRUD: la solicitud se conserva con estado cancelled) ══
    // POST /requests/{id}/cancel · RN-13: solo las pendientes
    public async Task<Resultado<SolicitudDto>> CancelarAsync(int id, int uid)
    {
        Resultado<Partes> partes = await CargarPropiaPendienteAsync(id, uid, "Solo las solicitudes pendientes pueden modificarse.");
        if (partes.EsError) return partes.Como<SolicitudDto>();
        Solicitud solicitud = (await contexto.Solicitudes.FindAsync(id))!;
        solicitud.Estado = "cancelled";
        solicitud.ActualizadoEn = DateTime.UtcNow;
        await contexto.SaveChangesAsync();
        return Resultado<SolicitudDto>.Hecho((await LeerAsync(id))!);
    }

    // ══ DECIDIR ═════════════════════════════════════════════════
    // POST /requests/{id}/decision · solo el propietario. RN-14: aceptar incorpora al equipo.
    // Son dos cambios (la solicitud y el equipo): van en UNA transacción. Si algo falla, no queda ninguno.
    // En MongoDB esto eran dos actualizaciones condicionales y una compensación manual (revertirAPendiente).
    public async Task<Resultado<SolicitudDto>> DecidirAsync(int id, DecisionDto d, int uid)
    {
        Resultado<Partes> partes = await CargarAsync(id, uid);
        if (partes.EsError) return partes.Como<SolicitudDto>();
        if (!partes.Valor!.EsDueno)
            return Resultado<SolicitudDto>.SinPermiso("Solo el propietario de la iniciativa puede resolver solicitudes.");

        // Serializable: dos aceptaciones al mismo tiempo no pueden pasar las dos el control de cupo
        await using var transaccion = await contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        Solicitud solicitud = (await contexto.Solicitudes.FindAsync(id))!;
        if (solicitud.Estado != "pending")
            return Resultado<SolicitudDto>.Conflicto("NOT_PENDING", "La solicitud ya fue resuelta o cancelada.");

        DateTime ahora = DateTime.UtcNow;
        solicitud.Estado = d.Decision!;
        solicitud.ComentarioDecision = string.IsNullOrWhiteSpace(d.Comment) ? null : d.Comment.Trim();
        solicitud.DecididaEn = ahora;
        solicitud.ActualizadoEn = ahora;

        if (d.Decision == "accepted")
        {
            Iniciativa ini = (await contexto.Iniciativas.FindAsync(solicitud.IniciativaId))!;
            int miembros = await contexto.IniciativaMiembros.CountAsync(m => m.IniciativaId == ini.Id);
            bool yaEsMiembro = await contexto.IniciativaMiembros.AnyAsync(m => m.IniciativaId == ini.Id && m.UsuarioId == solicitud.UsuarioId);
            if (!Reglas.EstadosQueReciben.Contains(ini.Estado))
                return Resultado<SolicitudDto>.Conflicto("INITIATIVE_CLOSED", "La iniciativa ya no recibe integrantes.");
            if (yaEsMiembro || Reglas.EspaciosDisponibles(ini.IntegrantesEstimados, miembros) == 0)
                return Resultado<SolicitudDto>.Conflicto("NO_SPOTS", "La iniciativa ya completó los espacios previstos.");

            contexto.IniciativaMiembros.Add(new IniciativaMiembro
            {
                IniciativaId = ini.Id,
                UsuarioId = solicitud.UsuarioId,
                RolId = solicitud.RolId,
                FechaIngreso = ahora
            });
            ini.Estado = "forming";
            ini.ActualizadoEn = ahora;
        }

        await contexto.SaveChangesAsync();             // un solo SaveChanges: UPDATE de la solicitud, INSERT del miembro, UPDATE de la iniciativa
        await transaccion.CommitAsync();               // si no se llega aquí, la transacción se deshace sola
        return Resultado<SolicitudDto>.Hecho((await LeerAsync(id))!);
    }

    // ══ PERMISOS (antes: cargar y cargarPropiaPendiente) ════════
    private record Partes(int IniciativaId, string Estado, bool EsSolicitante, bool EsDueno);

    private async Task<Resultado<Partes>> CargarAsync(int id, int uid)
    {
        Partes? partes = await contexto.Solicitudes
            .Where(s => s.Id == id)
            .Select(s => new Partes(s.IniciativaId, s.Estado, s.UsuarioId == uid, s.Iniciativa.PropietarioId == uid))
            .FirstOrDefaultAsync();
        return partes == null ? Resultado<Partes>.NoExiste("La solicitud no existe.") : Resultado<Partes>.Hecho(partes);
    }

    private async Task<Resultado<Partes>> CargarPropiaPendienteAsync(int id, int uid, string mensajeNoPendiente)
    {
        Resultado<Partes> partes = await CargarAsync(id, uid);
        if (partes.EsError) return partes;
        if (!partes.Valor!.EsSolicitante)
            return Resultado<Partes>.SinPermiso("Solo quien envió la solicitud puede modificarla.");
        if (partes.Valor.Estado != "pending")
            return Resultado<Partes>.Conflicto("NOT_PENDING", mensajeNoPendiente);
        return partes;
    }

    // ══ LEER Y CONVERTIR A DTO (antes: serializarSolicitud) ═════
    private static IQueryable<SolicitudDto> AProyeccion(IQueryable<Solicitud> consulta)
    {
        return consulta.Select(s => new SolicitudDto(
            s.Id.ToString(),
            new IniciativaRefDto(s.IniciativaId.ToString(), s.Iniciativa.Titulo),
            new SolicitanteDto(
                s.UsuarioId.ToString(),
                s.Usuario.Nombre + " " + s.Usuario.PrimerApellido + (s.Usuario.SegundoApellido != null ? " " + s.Usuario.SegundoApellido : ""),
                s.Usuario.Carrera,
                s.Usuario.Competencias.OrderBy(c => c.Competencia.Nombre)
                    .Select(c => new CompetenciaUsuarioDto(c.CompetenciaId, c.Competencia.Nombre, c.Nivel)).ToList()),
            s.Mensaje,
            new CompetenciaDto(s.CompetenciaOfrecidaId, s.CompetenciaOfrecida.Nombre),
            new RolDto(s.RolId, s.Rol.Nombre),
            s.Disponibilidad,
            s.Estado,
            s.DecididaEn != null ? new DecisionInfoDto(s.ComentarioDecision, s.DecididaEn.Value) : null,
            s.CreadoEn,
            s.ActualizadoEn));
    }

    private async Task<SolicitudDto?> LeerAsync(int id)
    {
        return await AProyeccion(contexto.Solicitudes.Where(s => s.Id == id)).AsSplitQuery().FirstOrDefaultAsync();
    }
}