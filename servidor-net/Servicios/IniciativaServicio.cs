// Servicios/IniciativaServicio.cs · El CRUD de iniciativas (categoría A) y su equipo.
// Antes: validators/iniciativas.schemas.js + services/iniciativas.service.js
//        + repositories/iniciativas.repository.js + serializarIniciativa del servidor Express.
using System.Text.RegularExpressions;
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using InnovationHubApi.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Servicios;

public class IniciativaServicio
{
    private static readonly Regex RegexEtiqueta = new Regex(@"^[\p{L}\p{N}][\p{L}\p{N}\- ]{1,29}$");
    private static readonly List<string> Ordenes = new List<string> { "createdAt", "updatedAt", "title" };

    private InnovationHubContext contexto;

    public IniciativaServicio(InnovationHubContext contexto)
    {
        this.contexto = contexto;
    }

    // ══ VALIDAR ═════════════════════════════════════════════════
    // El cuerpo de POST y PUT: un mensaje por campo, en el mismo orden que cuerpoIniciativa de Express
    public List<DetalleCampo> Validar(GuardarIniciativaDto d)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        Validacion.Agregar(errores, "title", Validacion.RevisarLargo(d.Title, 5, 80));
        Validacion.Agregar(errores, "summary", Validacion.RevisarLargo(d.Summary, 10, 160));
        Validacion.Agregar(errores, "description", Validacion.RevisarLargo(d.Description, 20, 2000));
        Validacion.Agregar(errores, "problem", Validacion.RevisarLargo(d.Problem, 10, 1000));
        Validacion.Agregar(errores, "beneficiaries", Validacion.RevisarLargo(d.Beneficiaries, 5, 500));

        if (d.Type == null || !Reglas.Tipos.Contains(d.Type)) Validacion.Agregar(errores, "type", Validacion.OpcionInvalida);
        if (d.Visibility == null || !Reglas.Visibilidades.Contains(d.Visibility)) Validacion.Agregar(errores, "visibility", Validacion.OpcionInvalida);
        if (string.IsNullOrEmpty(d.CategoryId)) Validacion.Agregar(errores, "categoryId", "Elegí una categoría.");

        List<string>? competencias = d.RequiredSkillIds;
        if (competencias == null || competencias.Count == 0) Validacion.Agregar(errores, "requiredSkillIds", "Agregá al menos 1.");
        else if (competencias.Count > 8) Validacion.Agregar(errores, "requiredSkillIds", "Podés agregar como máximo 8.");
        else if (competencias.Distinct().Count() != competencias.Count) Validacion.Agregar(errores, "requiredSkillIds", "No repitas competencias.");

        if (d.EstimatedMembers == null) Validacion.Agregar(errores, "estimatedMembers", Validacion.Obligatorio);
        else if (d.EstimatedMembers < 1 || d.EstimatedMembers > 20) Validacion.Agregar(errores, "estimatedMembers", "Debe estar entre 1 y 20.");

        List<string> etiquetas = d.Tags ?? new List<string>();                 // opcionales: sin tags, lista vacía
        if (etiquetas.Count > 5) Validacion.Agregar(errores, "tags", "Podés agregar como máximo 5.");
        else if (!etiquetas.All(e => e != null && RegexEtiqueta.IsMatch(e.Trim())))
            Validacion.Agregar(errores, "tags", "Usá letras, números, espacios o guiones (2 a 30 caracteres).");
        else if (etiquetas.Select(e => e.Trim()).Distinct().Count() != etiquetas.Count)
            Validacion.Agregar(errores, "tags", "No repitas etiquetas.");
        return errores;
    }

    // La categoría y las competencias tienen que existir en el catálogo (antes: validarReferencias)
    private async Task<List<DetalleCampo>> ValidarReferenciasAsync(GuardarIniciativaDto d)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        if (!await contexto.Categorias.AnyAsync(c => c.Id == d.CategoryId))
            Validacion.Agregar(errores, "categoryId", "La categoría no existe.");
        List<string> ids = d.RequiredSkillIds!;
        int existentes = await contexto.Competencias.CountAsync(c => ids.Contains(c.Id));
        if (existentes != ids.Count)
            Validacion.Agregar(errores, "requiredSkillIds", "Alguna competencia no existe.");
        return errores;
    }

    // ══ LISTAR ══════════════════════════════════════════════════
    public record ConsultaLimpia(int Page, int Size, string? Sort, string? Q, string? Type, string? Category, string? Skill,
        string? Status, string? HasSpots, string? Owner, int? OwnerId, string? Member);

    public (List<DetalleCampo> Errores, ConsultaLimpia Consulta) ValidarConsulta(ConsultaIniciativasDto q)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        (int page, int size) = Validacion.RevisarPaginacion(q.Page, q.Size, errores);
        string? texto = Validacion.RevisarFiltro(q.Q, "q", 100, errores);
        string? tipo = Validacion.RevisarOpcion(q.Type, "type", Reglas.Tipos, errores);
        string? categoria = Validacion.RevisarFiltro(q.Category, "category", 40, errores);
        string? competencia = Validacion.RevisarFiltro(q.Skill, "skill", 40, errores);
        string? estado = Validacion.RevisarOpcion(q.Status, "status", Reglas.EstadosIniciativa, errores);
        string? conCupo = Validacion.RevisarOpcion(q.HasSpots, "hasSpots", new List<string> { "true", "false" }, errores);
        string? miembro = Validacion.RevisarOpcion(q.Member, "member", new List<string> { "me" }, errores);
        int? propietarioId = null;
        if (q.Owner != null && q.Owner != "me") propietarioId = Validacion.RevisarId(q.Owner, "owner", errores);
        return (errores, new ConsultaLimpia(page, size, q.Sort, texto, tipo, categoria, competencia, estado, conCupo,
            q.Owner == "me" ? "me" : null, propietarioId, miembro));
    }

    // GET /initiatives · Los filtros, la visibilidad, el orden y la paginación se resuelven en la base
    public async Task<Resultado<PaginaDto<object>>> ListarAsync(ConsultaLimpia q, int? uid)
    {
        if ((q.Owner == "me" || q.Member == "me") && uid == null)
            return Resultado<PaginaDto<object>>.NoAutenticado("Necesitás iniciar sesión.");

        IQueryable<Iniciativa> consulta = contexto.Iniciativas.AsQueryable();

        // RN-20: las privadas solo las ven su propietario y su equipo
        consulta = uid == null
            ? consulta.Where(i => i.Visibilidad != "private")
            : consulta.Where(i => i.Visibilidad != "private" || i.PropietarioId == uid || i.Miembros.Any(m => m.UsuarioId == uid));

        if (q.Owner == "me") consulta = consulta.Where(i => i.PropietarioId == uid);
        else if (q.OwnerId != null) consulta = consulta.Where(i => i.PropietarioId == q.OwnerId);
        if (q.Member == "me") consulta = consulta.Where(i => i.Miembros.Any(m => m.UsuarioId == uid));
        // El listado general no muestra borradores ni archivadas, salvo que se filtre por estado o se pidan las propias
        if (q.Status != null) consulta = consulta.Where(i => i.Estado == q.Status);
        else if (q.Owner != "me" && q.Member != "me") consulta = consulta.Where(i => i.Estado != "draft" && i.Estado != "archived");
        if (q.Type != null) consulta = consulta.Where(i => i.Tipo == q.Type);
        if (q.Category != null) consulta = consulta.Where(i => i.CategoriaId == q.Category);
        if (q.Skill != null) consulta = consulta.Where(i => i.Competencias.Any(c => c.Id == q.Skill));
        if (q.HasSpots == "true") consulta = consulta.Where(i => i.IntegrantesEstimados > i.Miembros.Count() + 1);
        if (q.Q != null)
        {
            // Contains se traduce a LIKE '%texto%'; la intercalación de la base no distingue mayúsculas
            consulta = consulta.Where(i => i.Titulo.Contains(q.Q) || i.Resumen.Contains(q.Q)
                || i.Etiquetas.Any(e => e.Etiqueta.Contains(q.Q)));
        }

        int total = await consulta.CountAsync();

        // Orden con lista blanca (por defecto, las más nuevas primero) y el Id desempata: la página es estable
        string orden = q.Sort != null && Ordenes.Contains(q.Sort.TrimStart('-')) ? q.Sort : "-createdAt";
        bool descendente = orden.StartsWith('-');
        IOrderedQueryable<Iniciativa> ordenada = orden.TrimStart('-') switch
        {
            "title" => descendente ? consulta.OrderByDescending(i => i.Titulo) : consulta.OrderBy(i => i.Titulo),
            "updatedAt" => descendente ? consulta.OrderByDescending(i => i.ActualizadoEn) : consulta.OrderBy(i => i.ActualizadoEn),
            _ => descendente ? consulta.OrderByDescending(i => i.CreadoEn) : consulta.OrderBy(i => i.CreadoEn)
        };

        // Skip y Take antes de ToListAsync: la base devuelve solo esta página (OFFSET … FETCH NEXT …)
        List<FilaIniciativa> filas = await Filas(ordenada.ThenBy(i => i.Id).Skip((q.Page - 1) * q.Size).Take(q.Size), uid)
            .AsSplitQuery()
            .ToListAsync();

        List<object> items = filas.Select(f => Convertir(f, uid, null)).ToList();
        int paginas = Math.Max(1, (int)Math.Ceiling(total / (double)q.Size));
        return Resultado<PaginaDto<object>>.Hecho(new PaginaDto<object>(items, q.Page, q.Size, total, paginas));
    }

    // ══ CONSULTAR UNA ═══════════════════════════════════════════
    // GET /initiatives/{id} · InitiativeDetail o InitiativeSummary, según quién pregunta
    public async Task<Resultado<object>> ObtenerAsync(int id, int? uid)
    {
        Resultado<Acceso> acceso = await CargarVisibleAsync(id, uid);
        if (acceso.EsError) return acceso.Como<object>();
        return Resultado<object>.Hecho(await DetalleAsync(id, uid));
    }

    // ══ CREAR ═══════════════════════════════════════════════════
    // Se llama solo después de Validar sin errores
    public async Task<Resultado<object>> CrearAsync(GuardarIniciativaDto d, int uid)
    {
        List<DetalleCampo> referencias = await ValidarReferenciasAsync(d);
        if (referencias.Count > 0) return Resultado<object>.Invalido(referencias);

        DateTime ahora = DateTime.UtcNow;
        List<string> ids = d.RequiredSkillIds!;
        Iniciativa nueva = new Iniciativa
        {
            Titulo = d.Title!.Trim(),
            Tipo = d.Type!,
            Resumen = d.Summary!.Trim(),
            Descripcion = d.Description!.Trim(),
            Problema = d.Problem!.Trim(),
            Beneficiarios = d.Beneficiaries!.Trim(),
            CategoriaId = d.CategoryId!,
            IntegrantesEstimados = (byte)d.EstimatedMembers!.Value,
            Visibilidad = d.Visibility!,
            PropietarioId = uid,                      // RN-02: el propietario sale del token, nunca del cuerpo
            Estado = "published",
            CreadoEn = ahora,
            ActualizadoEn = ahora,
            Competencias = await contexto.Competencias.Where(c => ids.Contains(c.Id)).ToListAsync(),
            Etiquetas = (d.Tags ?? new List<string>()).Select(e => new IniciativaEtiqueta { Etiqueta = e.Trim() }).ToList()
        };
        contexto.Iniciativas.Add(nueva);               // EF inserta la fila y las de IniciativaCompetencias e IniciativaEtiquetas
        await contexto.SaveChangesAsync();
        return Resultado<object>.Creado(await DetalleAsync(nueva.Id, uid));
    }

    // ══ MODIFICAR ═══════════════════════════════════════════════
    // RN-06: solo el propietario. Traer con FindAsync, cambiar y guardar.
    public async Task<Resultado<object>> ModificarAsync(int id, GuardarIniciativaDto d, int uid)
    {
        Resultado<Acceso> acceso = await CargarPropiaAsync(id, uid);
        if (acceso.EsError) return acceso.Como<object>();
        Acceso a = acceso.Valor!;
        if (a.Estado == "archived")
            return Resultado<object>.Conflicto("ARCHIVED", "Una iniciativa archivada no se puede modificar.");
        if (d.EstimatedMembers < Reglas.Integrantes(a.Miembros))
            return Resultado<object>.Conflicto("PARTICIPANTS_BELOW_TEAM",
                $"El equipo ya tiene {Reglas.Integrantes(a.Miembros)} integrantes, incluido el propietario.");
        List<DetalleCampo> referencias = await ValidarReferenciasAsync(d);
        if (referencias.Count > 0) return Resultado<object>.Invalido(referencias);

        Iniciativa ini = (await contexto.Iniciativas.FindAsync(id))!;
        await contexto.Entry(ini).Collection(i => i.Competencias).LoadAsync();   // las listas que se reemplazan
        await contexto.Entry(ini).Collection(i => i.Etiquetas).LoadAsync();

        List<string> ids = d.RequiredSkillIds!;
        ini.Titulo = d.Title!.Trim();
        ini.Tipo = d.Type!;
        ini.Resumen = d.Summary!.Trim();
        ini.Descripcion = d.Description!.Trim();
        ini.Problema = d.Problem!.Trim();
        ini.Beneficiarios = d.Beneficiaries!.Trim();
        ini.CategoriaId = d.CategoryId!;
        ini.IntegrantesEstimados = (byte)d.EstimatedMembers!.Value;
        ini.Visibilidad = d.Visibility!;
        ini.ActualizadoEn = DateTime.UtcNow;
        ini.Competencias = await contexto.Competencias.Where(c => ids.Contains(c.Id)).ToListAsync();
        ini.Etiquetas.Clear();
        foreach (string e in d.Tags ?? new List<string>()) ini.Etiquetas.Add(new IniciativaEtiqueta { Etiqueta = e.Trim() });

        await contexto.SaveChangesAsync();             // EF compara con lo que trajo y genera solo los cambios
        return Resultado<object>.Hecho(await DetalleAsync(id, uid));
    }

    // ══ ELIMINAR O ARCHIVAR ═════════════════════════════════════
    // RN-07, RN-08 y RN-09: solo el propietario, y solo si no tiene equipo, solicitudes ni proyecto
    public async Task<Resultado<bool>> EliminarAsync(int id, int uid)
    {
        Resultado<Acceso> acceso = await CargarPropiaAsync(id, uid);
        if (acceso.EsError) return acceso.Como<bool>();
        Acceso a = acceso.Valor!;
        bool tieneSolicitudes = await contexto.Solicitudes.AnyAsync(s => s.IniciativaId == id);
        if (a.Miembros > 0 || tieneSolicitudes || a.ProyectoId != null)
            return Resultado<bool>.Conflicto("HAS_RELATED_DATA",
                "La iniciativa tiene equipo, solicitudes o proyecto: archivala en lugar de eliminarla.");

        Iniciativa ini = (await contexto.Iniciativas.FindAsync(id))!;
        contexto.Iniciativas.Remove(ini);              // ON DELETE CASCADE borra sus competencias y etiquetas
        await contexto.SaveChangesAsync();
        return Resultado<bool>.SinContenido();
    }

    public async Task<Resultado<object>> ArchivarAsync(int id, int uid)
    {
        Resultado<Acceso> acceso = await CargarPropiaAsync(id, uid);
        if (acceso.EsError) return acceso.Como<object>();
        if (acceso.Valor!.Estado == "archived")
            return Resultado<object>.Conflicto("ARCHIVED", "La iniciativa ya está archivada.");

        Iniciativa ini = (await contexto.Iniciativas.FindAsync(id))!;
        ini.Estado = "archived";                       // se conserva: RN-09 y RN-19
        ini.ActualizadoEn = DateTime.UtcNow;
        await contexto.SaveChangesAsync();
        return Resultado<object>.Hecho(await DetalleAsync(id, uid));
    }

    // ══ EQUIPO ══════════════════════════════════════════════════
    // GET /initiatives/{id}/members · solo con acceso "full"
    public async Task<Resultado<List<MiembroDto>>> MiembrosAsync(int id, int? uid)
    {
        Resultado<Acceso> acceso = await CargarVisibleAsync(id, uid);
        if (acceso.EsError) return acceso.Como<List<MiembroDto>>();
        if (acceso.Valor!.Nivel != "full")
            return Resultado<List<MiembroDto>>.SinPermiso("No tenés acceso al equipo de esta iniciativa.");
        return Resultado<List<MiembroDto>>.Hecho(await MiembrosDeAsync(id));
    }

    // DELETE /initiatives/{id}/members/{userId} · solo el propietario; el propietario no se retira
    public async Task<Resultado<bool>> RetirarMiembroAsync(int id, string userId, int uid)
    {
        Resultado<Acceso> acceso = await CargarPropiaAsync(id, uid);
        if (acceso.EsError) return acceso.Como<bool>();
        if (!int.TryParse(userId, out int miembroId)) return Resultado<bool>.NoExiste();
        if (miembroId == acceso.Valor!.PropietarioId)
            return Resultado<bool>.Conflicto("CANNOT_REMOVE_OWNER", "El propietario no puede retirarse del equipo.");

        IniciativaMiembro? miembro = await contexto.IniciativaMiembros.FindAsync(id, miembroId);
        if (miembro == null) return Resultado<bool>.NoExiste("Esa persona no es miembro del equipo.");
        contexto.IniciativaMiembros.Remove(miembro);
        Iniciativa ini = (await contexto.Iniciativas.FindAsync(id))!;
        ini.ActualizadoEn = DateTime.UtcNow;
        // Si el equipo queda vacío, la iniciativa vuelve de forming a published
        if (acceso.Valor.Miembros == 1 && ini.Estado == "forming") ini.Estado = "published";
        await contexto.SaveChangesAsync();
        return Resultado<bool>.SinContenido();
    }

    // ══ PERMISOS (antes: cargarVisible y cargarPropia) ══════════
    public record Acceso(int Id, string Visibilidad, int PropietarioId, string Estado, int IntegrantesEstimados,
        int Miembros, bool SoyMiembro, int? ProyectoId, string Nivel);

    // La iniciativa, si quien pregunta puede verla: 404 si no existe o es privada ajena, 401 si es institucional sin sesión
    public async Task<Resultado<Acceso>> CargarVisibleAsync(int id, int? uid)
    {
        var fila = await contexto.Iniciativas
            .Where(i => i.Id == id)
            .Select(i => new
            {
                i.Id, i.Visibilidad, i.PropietarioId, i.Estado, i.IntegrantesEstimados,
                Miembros = i.Miembros.Count(),
                SoyMiembro = uid != null && i.Miembros.Any(m => m.UsuarioId == uid),
                ProyectoId = i.Proyecto != null ? (int?)i.Proyecto.Id : null
            })
            .FirstOrDefaultAsync();
        if (fila == null) return Resultado<Acceso>.NoExiste("La iniciativa no existe.");

        string nivel = Reglas.NivelDeAcceso(fila.Visibilidad, fila.PropietarioId == uid || fila.SoyMiembro, uid != null);
        if (nivel == "none") return Resultado<Acceso>.NoExiste("La iniciativa no existe.");
        if (nivel == "login") return Resultado<Acceso>.NoAutenticado("Esta iniciativa es institucional: iniciá sesión para verla.");
        return Resultado<Acceso>.Hecho(new Acceso(fila.Id, fila.Visibilidad, fila.PropietarioId, fila.Estado,
            fila.IntegrantesEstimados, fila.Miembros, fila.SoyMiembro, fila.ProyectoId, nivel));
    }

    // RN-06 y RN-07: visible y, además, propia; si no, 403
    public async Task<Resultado<Acceso>> CargarPropiaAsync(int id, int uid)
    {
        Resultado<Acceso> acceso = await CargarVisibleAsync(id, uid);
        if (acceso.EsError) return acceso;
        if (acceso.Valor!.PropietarioId != uid)
            return Resultado<Acceso>.SinPermiso("Solo el propietario puede realizar esta acción.");
        return acceso;
    }

    // ══ LEER Y CONVERTIR A DTO (antes: serializarIniciativa) ════
    // Lo que se lee de cada iniciativa: solo las columnas que usa la respuesta, nunca el hash del propietario
    private record FilaIniciativa(
        int Id, string Titulo, string Tipo, string Resumen, string CategoriaId, string CategoriaNombre, string? CategoriaIcono,
        int IntegrantesEstimados, string Visibilidad, int PropietarioId, string PropietarioNombre, string Estado,
        DateTime CreadoEn, DateTime ActualizadoEn, List<CompetenciaDto> Competencias, List<string> Etiquetas,
        int CantidadMiembros, bool SoyMiembro, int? ProyectoId, int CantidadSolicitudes);

    private static IQueryable<FilaIniciativa> Filas(IQueryable<Iniciativa> consulta, int? uid)
    {
        return consulta.Select(i => new FilaIniciativa(
            i.Id, i.Titulo, i.Tipo, i.Resumen, i.CategoriaId, i.Categoria.Nombre, i.Categoria.Icono,
            i.IntegrantesEstimados, i.Visibilidad, i.PropietarioId,
            i.Propietario.Nombre + " " + i.Propietario.PrimerApellido
                + (i.Propietario.SegundoApellido != null ? " " + i.Propietario.SegundoApellido : ""),
            i.Estado, i.CreadoEn, i.ActualizadoEn,
            i.Competencias.OrderBy(c => c.Nombre).Select(c => new CompetenciaDto(c.Id, c.Nombre)).ToList(),
            i.Etiquetas.OrderBy(e => e.Etiqueta).Select(e => e.Etiqueta).ToList(),
            i.Miembros.Count(),
            uid != null && i.Miembros.Any(m => m.UsuarioId == uid),
            i.Proyecto != null ? (int?)i.Proyecto.Id : null,
            i.Solicitudes.Count()));
    }

    private record Textos(string Descripcion, string Problema, string Beneficiarios);

    private async Task<object> DetalleAsync(int id, int? uid)
    {
        FilaIniciativa fila = await Filas(contexto.Iniciativas.Where(i => i.Id == id), uid).AsSplitQuery().FirstAsync();
        bool completo = Reglas.NivelDeAcceso(fila.Visibilidad, fila.PropietarioId == uid || fila.SoyMiembro, uid != null) == "full";
        if (!completo) return Convertir(fila, uid, null);

        Textos textos = await contexto.Iniciativas
            .Where(i => i.Id == id)
            .Select(i => new Textos(i.Descripcion, i.Problema, i.Beneficiarios))
            .FirstAsync();
        return Convertir(fila, uid, (textos, await MiembrosDeAsync(id)));
    }

    private async Task<List<MiembroDto>> MiembrosDeAsync(int id)
    {
        return await contexto.IniciativaMiembros
            .Where(m => m.IniciativaId == id)
            .OrderBy(m => m.FechaIngreso).ThenBy(m => m.UsuarioId)
            .Select(m => new MiembroDto(
                m.UsuarioId.ToString(),
                m.Usuario.Nombre + " " + m.Usuario.PrimerApellido + (m.Usuario.SegundoApellido != null ? " " + m.Usuario.SegundoApellido : ""),
                m.Usuario.Carrera,
                new RolDto(m.Rol.Id, m.Rol.Nombre),
                m.FechaIngreso))
            .ToListAsync();
    }

    // La fila leída → InitiativeSummary, InitiativeItem o InitiativeDetail
    private static object Convertir(FilaIniciativa f, int? uid, (Textos Textos, List<MiembroDto> Miembros)? detalle)
    {
        bool esPropietario = uid == f.PropietarioId;
        string nivel = Reglas.NivelDeAcceso(f.Visibilidad, esPropietario || f.SoyMiembro, uid != null);
        string id = f.Id.ToString();
        CategoriaDto categoria = new CategoriaDto(f.CategoriaId, f.CategoriaNombre, f.CategoriaIcono);

        // RN-20: con acceso "summary" no sale nada más que el resumen
        if (nivel != "full")
            return new IniciativaResumenDto(id, "summary", f.Titulo, f.Tipo, f.Resumen, categoria, f.Competencias, f.Visibilidad);

        int integrantes = Reglas.Integrantes(f.CantidadMiembros);
        int espacios = Reglas.EspaciosDisponibles(f.IntegrantesEstimados, f.CantidadMiembros);
        PropietarioDto propietario = new PropietarioDto(f.PropietarioId.ToString(), f.PropietarioNombre);
        string? proyectoId = f.ProyectoId?.ToString();
        RelacionesDto? relaciones = esPropietario
            ? new RelacionesDto(f.CantidadMiembros, f.CantidadSolicitudes, f.ProyectoId != null)
            : null;                                    // solo el propietario las recibe

        if (detalle == null)
            return new IniciativaItemDto(id, "full", f.Titulo, f.Tipo, f.Resumen, categoria, f.Competencias, f.Visibilidad,
                f.Etiquetas, f.Estado, f.IntegrantesEstimados, integrantes, espacios, propietario, proyectoId,
                f.CreadoEn, f.ActualizadoEn, relaciones);

        return new IniciativaDetalleDto(id, "full", f.Titulo, f.Tipo, f.Resumen, categoria, f.Competencias, f.Visibilidad,
            f.Etiquetas, f.Estado, f.IntegrantesEstimados, integrantes, espacios, propietario, proyectoId,
            f.CreadoEn, f.ActualizadoEn, detalle.Value.Textos.Descripcion, detalle.Value.Textos.Problema,
            detalle.Value.Textos.Beneficiarios, detalle.Value.Miembros, relaciones);
    }
}