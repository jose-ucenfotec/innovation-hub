# Documento de respuestas · Entrega final

## Pregunta 1 · Arquitectura

> *Explique la arquitectura del servidor .NET siguiendo una petición real de su proyecto, por ejemplo crear un registro de su CRUD de la categoría B. Muestre los extractos del controlador, el servicio, el DbContext o la entidad y el DTO, e indique qué responsabilidad tiene cada pieza y en qué orden participa, desde que llega la petición hasta que se envía la respuesta.*

### ¿Qué petición real escogí?

Escogí crear un registro de mi CRUD de la categoría B, que es Solicitudes. En los datos de prueba, Rafael pide entrar a la iniciativa 6.

```http
POST /api/initiatives/6/requests
Authorization: Bearer <token de Rafael>
{ "message": "Quiero coordinar los sprints del equipo.", "offeredSkillId": "comp-gestion-agil",
  "roleId": "rol-coordinacion", "availability": "3 h/semana" }
```

### ¿Qué piezas participan y en qué orden?

**1. `Program.cs`, antes de que llegue la petición.** Al arrancar, registra el `DbContext` con la cadena que está en User Secrets y registra los servicios. Así ASP.NET Core es el que los crea y se los entrega a cada controlador por el constructor.

`servidor-net/Program.cs` · líneas 59–66

```csharp
builder.Services.AddDbContext<InnovationHubContext>(opciones => opciones.UseSqlServer(cadena));

// ── 3. Servicios: ASP.NET Core los crea y los entrega por el constructor ──
builder.Services.AddScoped<CatalogoServicio>();
builder.Services.AddScoped<UsuarioServicio>();
builder.Services.AddScoped<AuthServicio>();
builder.Services.AddScoped<IniciativaServicio>();
builder.Services.AddScoped<SolicitudServicio>();
```

Cuando llega la petición, pasa en orden por CORS, por `UseAuthentication` y por `UseAuthorization`. `UseAuthentication` valida el JWT y revisa que no esté revocado. Hasta después de eso llega al controlador.

**2. El controlador recibe la petición HTTP, pero no toca la base.** `[Authorize]`, que está en la clase, exige el token. ASP.NET Core convierte el JSON del cuerpo en el record `GuardarSolicitudDto`. Lo que hace el controlador es validar la forma, convertir el `{id}` a número y llamar al servicio.

`servidor-net/Controllers/SolicitudesController.cs` · líneas 24–34

```csharp
    // POST /api/initiatives/5/requests   (la ruta cuelga de la iniciativa, como en el contrato)
    [HttpPost("/api/initiatives/{id}/requests")]
    public async Task<ActionResult> Crear(string id, GuardarSolicitudDto? datos)
    {
        datos ??= Vacia;
        List<DetalleCampo> errores = servicio.Validar(datos);
        if (errores.Count > 0) return BadRequest(Errores.Validacion(errores));                       // 400
        if (!int.TryParse(id, out int iniciativaId)) return NotFound(Errores.NoEncontrado());          // 404
        Resultado<SolicitudDto> resultado = await servicio.CrearAsync(iniciativaId, datos, User.IdUsuario()!.Value);
        return this.Responder(resultado, $"/api/requests/{resultado.Valor?.Id}");                      // 201 · 404 · 409 · 400
    }
```

**3. El DTO de entrada** es un record con todos los campos nullable. Lo dejé así a propósito, porque si un campo viene vacío, igual llega al servicio, y el servicio responde con un mensaje por campo en el formato del contrato. Si no fueran nullable, ASP.NET Core cortaría antes con su propio formato de error.

`servidor-net/Dtos/SolicitudDtos.cs` · líneas 5–6

```csharp
// POST /initiatives/{id}/requests y PUT /requests/{id}: el mismo cuerpo
public record GuardarSolicitudDto(string? Message, string? OfferedSkillId, string? RoleId, string? Availability);
```

**4. El servicio aplica las reglas y trabaja con EF.** Primero revisa la visibilidad, y si la iniciativa es privada y ajena, responde 404. Después aplica las reglas en el mismo orden del contrato, que es `SELF_REQUEST`, `ALREADY_MEMBER`, `INITIATIVE_CLOSED`, `NO_SPOTS`, `DUPLICATE_PENDING` y, de último, la competencia ofrecida. Si todo está bien, crea la entidad con `Add` y la guarda con `SaveChangesAsync`. El solicitante siempre sale del token, nunca del cuerpo.

`servidor-net/Servicios/SolicitudServicio.cs` · líneas 68–106

```csharp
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
```

**5. La entidad y el DbContext representan la tabla.** `Solicitud` es una fila de la tabla `Solicitudes`, con sus llaves foráneas y sus propiedades de navegación. En el contexto describo esas relaciones y lo que pasa al borrar.

`servidor-net/Modelos/Solicitud.cs` · líneas 4–23

```csharp
public class Solicitud
{
    public int Id { get; set; }
    public int IniciativaId { get; set; }                         // llave foránea → Iniciativas
    public int UsuarioId { get; set; }                            // llave foránea → Usuarios (el solicitante)
    public string Mensaje { get; set; } = "";
    public string CompetenciaOfrecidaId { get; set; } = "";       // llave foránea → Competencias
    public string RolId { get; set; } = "";                       // llave foránea → Roles
    public string Disponibilidad { get; set; } = "";              // "3 h/semana"
    public string Estado { get; set; } = "pending";               // pending · accepted · rejected · cancelled
    public string? ComentarioDecision { get; set; }
    public DateTime? DecididaEn { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }

    public Iniciativa Iniciativa { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
    public Competencia CompetenciaOfrecida { get; set; } = null!;
    public Rol Rol { get; set; } = null!;
}
```

`servidor-net/Datos/InnovationHubContext.cs` · líneas 109–120

```csharp
        modelBuilder.Entity<Solicitud>(s =>
        {
            s.ToTable("Solicitudes");
            s.HasOne(x => x.Iniciativa).WithMany(i => i.Solicitudes)
                .HasForeignKey(x => x.IniciativaId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Usuario).WithMany(u => u.Solicitudes)
                .HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.CompetenciaOfrecida).WithMany()
                .HasForeignKey(x => x.CompetenciaOfrecidaId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Rol).WithMany()
                .HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
        });
```

**6. El DTO de salida se arma con un `Select`.** EF traduce esa expresión a un `SELECT` con JOIN a `Iniciativas`, `Usuarios`, `Competencias` y `Roles`, y trae solamente lo que pide el contrato.

`servidor-net/Servicios/SolicitudServicio.cs` · líneas 297–316

```csharp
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
```

**7. El controlador traduce el resultado a un código HTTP.** En este caso el servicio devuelve `Resultado.Creado(dto)`, entonces el controlador responde 201 con `Location: /api/requests/6`. Si el servicio hubiera devuelto `Conflicto`, el mismo método respondería 409 con el error del contrato.

`servidor-net/Controllers/Respuestas.cs` · líneas 10–23

```csharp
    public static ActionResult Responder<T>(this ControllerBase controlador, Resultado<T> resultado, string? ubicacion = null)
    {
        return resultado.Tipo switch
        {
            TipoResultado.Hecho => controlador.Ok(resultado.Valor),                          // 200
            TipoResultado.Creado => controlador.Created(ubicacion, resultado.Valor),          // 201 + Location
            TipoResultado.SinContenido => controlador.NoContent(),                            // 204
            TipoResultado.Invalido => controlador.BadRequest(resultado.Error),                // 400
            TipoResultado.NoAutenticado => controlador.Unauthorized(resultado.Error),         // 401
            TipoResultado.SinPermiso => controlador.StatusCode(403, resultado.Error),         // 403
            TipoResultado.NoExiste => controlador.NotFound(resultado.Error),                  // 404
            _ => controlador.Conflict(resultado.Error)                                        // 409
        };
    }
```

### ¿Qué responsabilidad tiene cada pieza?

| Orden | Pieza | Responsabilidad |
|---|---|---|
| 1 | `Program.cs` | Arma la tubería con CORS, JWT, el DbContext y los servicios |
| 2 | `SolicitudesController` | Recibe la petición HTTP. No usa la base |
| 3 | `GuardarSolicitudDto` | Define qué puede entrar |
| 4 | `SolicitudServicio` | Valida y aplica las reglas de negocio |
| 5 | `InnovationHubContext` | Traduce a SQL y guarda. Hace el papel de repositorio |
| 6 | `Solicitud` | Es la fila de la tabla |
| 7 | `SolicitudDto` | Define qué sale |
| 8 | `Respuestas.Responder` | Escoge el código HTTP |

---

## Pregunta 2 · Entity Framework

> *Muestre una relación entre tablas de sus CRUD (una llave foránea o una tabla intermedia) en su script SQL o en su migración, cómo la representan sus entidades y su DbContext, y una consulta con EF que la use: explique qué SQL genera y en qué momento se ejecuta. Muestre además un método que modifique datos y explique cómo sabe EF qué debe guardar al llamar a SaveChangesAsync.*

### ¿Qué relación escogí y cómo está en el script SQL?

La relación entre iniciativas y competencias, que es muchos a muchos, porque una iniciativa pide varias competencias y una competencia aparece en varias iniciativas. La resolví con la tabla intermedia `IniciativaCompetencias`. Su llave primaria es compuesta, así que una iniciativa no puede tener la misma competencia dos veces.

`servidor-net/sql/01-crear.sql` · líneas 121–128

```sql
-- Muchos a muchos iniciativa–competencia, sin datos propios
CREATE TABLE IniciativaCompetencias (
    IniciativaId  INT          NOT NULL
        CONSTRAINT FK_IniciativaCompetencias_Iniciativas REFERENCES Iniciativas (Id) ON DELETE CASCADE,
    CompetenciaId NVARCHAR(40) NOT NULL
        CONSTRAINT FK_IniciativaCompetencias_Competencias REFERENCES Competencias (Id),                       -- se impide
    CONSTRAINT PK_IniciativaCompetencias PRIMARY KEY (IniciativaId, CompetenciaId)
);
```

### ¿Cómo la representan las entidades?

Como una lista en cada lado. No hice una clase para la tabla intermedia, porque solo guarda las dos llaves y ningún dato propio. EF llama a esto *skip navigations*.

`servidor-net/Modelos/Iniciativa.cs` · línea 24

```csharp
    public List<Competencia> Competencias { get; set; } = new List<Competencia>();          // muchos a muchos (skip navigation)
```

`servidor-net/Modelos/Competencia.cs` · línea 11

```csharp
    public List<Iniciativa> Iniciativas { get; set; } = new List<Iniciativa>();
```

### ¿Y el DbContext?

Con `UsingEntity` le indico a EF cómo se llama la tabla intermedia, cuáles son sus dos llaves foráneas y qué pasa al borrar.

`servidor-net/Datos/InnovationHubContext.cs` · líneas 76–84

```csharp
            // Muchos a muchos iniciativa–competencia por la tabla intermedia IniciativaCompetencias
            i.HasMany(x => x.Competencias).WithMany(c => c.Iniciativas)
                .UsingEntity<Dictionary<string, object>>(
                    "IniciativaCompetencias",
                    derecha => derecha.HasOne<Competencia>().WithMany()
                        .HasForeignKey("CompetenciaId").OnDelete(DeleteBehavior.Restrict),
                    izquierda => izquierda.HasOne<Iniciativa>().WithMany()
                        .HasForeignKey("IniciativaId").OnDelete(DeleteBehavior.Cascade),
                    tabla => tabla.HasKey("IniciativaId", "CompetenciaId"));
```

### ¿Qué consulta la usa?

El catálogo, con `GET /api/initiatives?category=cat-sistemas&page=1&size=9`. `Filas()` proyecta a un record solo las columnas que usa la respuesta, y `i.Competencias.OrderBy(...).Select(...)` es la parte que recorre la relación muchos a muchos.

`servidor-net/Servicios/IniciativaServicio.cs` · líneas 328–342

```csharp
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
```

`servidor-net/Servicios/IniciativaServicio.cs` · líneas 120–135

```csharp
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
```

### ¿Qué SQL genera?

Lo copié del log del servidor (`Microsoft.EntityFrameworkCore.Database.Command`). Como uso `AsSplitQuery()`, EF manda una consulta para las iniciativas y otra para cada lista. La primera hace la paginación en la base, con `OFFSET … FETCH NEXT`.

```sql
SELECT [i0].[Id], [i0].[Titulo], … , (SELECT COUNT(*) FROM [IniciativaMiembros] AS [i1] WHERE [i0].[Id] = [i1].[IniciativaId]), …
FROM (
    SELECT [i].[Id], [i].[ActualizadoEn], [i].[CategoriaId], [i].[CreadoEn], …
    FROM [Iniciativas] AS [i]
    WHERE [i].[Visibilidad] <> N'private' AND [i].[Estado] NOT IN (N'draft', N'archived') AND [i].[CategoriaId] = @q_Category
    ORDER BY [i].[CreadoEn] DESC, [i].[Id]
    OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY
) AS [i0]
INNER JOIN [Categorias] AS [c] ON [i0].[CategoriaId] = [c].[Id]
INNER JOIN [Usuarios] AS [u] ON [i0].[PropietarioId] = [u].[Id]
LEFT JOIN [Proyectos] AS [p] ON [i0].[Id] = [p].[IniciativaId]
```

La de las competencias es la que pasa por la tabla intermedia.

```sql
SELECT [s0].[Id], [s0].[Nombre], [i0].[Id], …
FROM ( …la misma página… ) AS [i0]
…
INNER JOIN (
    SELECT [c1].[Id], [c1].[Nombre], [i2].[IniciativaId]
    FROM [IniciativaCompetencias] AS [i2]
    INNER JOIN [Competencias] AS [c1] ON [i2].[CompetenciaId] = [c1].[Id]
) AS [s0] ON [i0].[Id] = [s0].[IniciativaId]
ORDER BY [i0].[CreadoEn] DESC, [i0].[Id], …, [s0].[Nombre]
```

### ¿En qué momento se ejecuta?

Escribir `Where`, `OrderBy`, `Skip`, `Take` y `Select` no consulta nada todavía. Solo va armando un `IQueryable`, que es la descripción de la consulta. El SQL se manda a la base hasta que el código pide los datos, y en este servicio eso pasa en dos lugares, en `await consulta.CountAsync()` (línea 120) y `ToListAsync()` (línea 135). Por eso puse `Skip` y `Take` **antes** de `ToListAsync()`. De esta manera la base devuelve solo los 9 registros de la página y no la tabla completa.

### ¿Qué método modifica datos?

El de modificar una iniciativa. Sigue el mismo patrón de los laboratorios de traer, cambiar y guardar.

`servidor-net/Servicios/IniciativaServicio.cs` · líneas 198–217

```csharp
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
```

### ¿Cómo sabe EF qué debe guardar al llamar a `SaveChangesAsync`?

1. Cuando `FindAsync` trae la iniciativa, EF la empieza a **rastrear**. El *change tracker* se guarda una copia de cómo venía cada propiedad.
2. Las listas las cargo con `Entry(ini).Collection(...).LoadAsync()`. Así EF también sabe qué competencias y etiquetas tenía antes del cambio.
3. Al llamar a `SaveChangesAsync`, EF compara cada propiedad con su copia y arma **solo** lo necesario:
   - un `UPDATE Iniciativas SET …` con las columnas que cambiaron;
   - un `DELETE` o un `INSERT` en `IniciativaCompetencias` por cada competencia que se quitó o se agregó;
   - lo mismo en `IniciativaEtiquetas`.
4. Todo eso va dentro de una transacción.

En ningún momento tuve que escribir un `UPDATE` a mano.

---

## Pregunta 3 · DTO

> *Muestre una entidad y los DTO de entrada y de salida de una misma ruta. Explique qué campos difieren y por qué, en qué lugar convierte la entidad en DTO y qué problema tendría si la ruta devolviera la entidad directamente.*

### ¿Qué entidad y qué DTO muestro?

Los de la ruta `POST /api/initiatives`, que crea una iniciativa, y su respuesta.

**La entidad** es la fila de `Iniciativas`, con todo lo que hay en la base y sus navegaciones.

`servidor-net/Modelos/Iniciativa.cs` · líneas 4–29

```csharp
public class Iniciativa
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Tipo { get; set; } = "";                        // idea · need · challenge (RN-04)
    public string Resumen { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Problema { get; set; } = "";
    public string Beneficiarios { get; set; } = "";
    public string CategoriaId { get; set; } = "";                 // llave foránea → Categorias
    public byte IntegrantesEstimados { get; set; }                // TINYINT, incluye al propietario
    public string Visibilidad { get; set; } = "";                 // public · institutional · restricted · private
    public int PropietarioId { get; set; }                        // llave foránea → Usuarios (RN-02)
    public string Estado { get; set; } = "published";             // draft · published · forming · project · archived
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }

    // Navegaciones
    public Categoria Categoria { get; set; } = null!;
    public Usuario Propietario { get; set; } = null!;
    public List<Competencia> Competencias { get; set; } = new List<Competencia>();          // muchos a muchos (skip navigation)
    public List<IniciativaEtiqueta> Etiquetas { get; set; } = new List<IniciativaEtiqueta>();
    public List<IniciativaMiembro> Miembros { get; set; } = new List<IniciativaMiembro>();  // el equipo, sin el propietario
    public List<Solicitud> Solicitudes { get; set; } = new List<Solicitud>();
    public Proyecto? Proyecto { get; set; }                                                  // 1 a 0..1 (RN-18)
}
```

**El DTO de entrada** es lo único que el cliente puede mandar.

`servidor-net/Dtos/IniciativaDtos.cs` · líneas 8–20

```csharp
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
```

**El DTO de salida** es `InitiativeDetail`, tal como lo define el contrato.

`servidor-net/Dtos/IniciativaDtos.cs` · líneas 47–54

```csharp
// InitiativeDetail: GET /initiatives/{id} con acceso "full"
public record IniciativaDetalleDto(
    string Id, string AccessLevel, string Title, string Type, string Summary,
    CategoriaDto? Category, List<CompetenciaDto> RequiredSkills, string Visibility,
    List<string> Tags, string Status, int EstimatedMembers, int MemberCount, int AvailableSpots,
    PropietarioDto Owner, string? ProjectId, DateTime CreatedAt, DateTime UpdatedAt,
    string Description, string Problem, string Beneficiaries, List<MiembroDto> Members,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RelacionesDto? Relations);
```

### ¿Qué campos difieren y por qué?

| Campo | Entidad | Entrada | Salida | Por qué |
|---|---|---|---|---|
| `PropietarioId` | Sí | **No** | Como `owner { id, fullName }` | Por RN-02 el dueño sale del token. Si el cliente lo pudiera mandar, podría crear iniciativas a nombre de otra persona |
| `Estado` | Sí | **No** | `status` | Toda iniciativa nueva empieza en `published` y solo cambia por las reglas. Al aceptar una solicitud pasa a `forming`, y al archivarla a `archived` |
| `Id`, `CreadoEn`, `ActualizadoEn` | Sí | No | `id` como texto, fechas ISO | Los pone la base o el servidor. El contrato pide el `id` como texto |
| `Competencias` (entidades) | Sí | `requiredSkillIds` (solo los ids) | `requiredSkills [{ id, name }]` | Para crear basta con los ids, pero para mostrar, el cliente necesita el nombre |
| `Miembros`, `Solicitudes`, `Proyecto` (navegaciones) | Sí | No | `memberCount`, `availableSpots`, `members`, `projectId`, `relations` | La salida trae **valores calculados** con las reglas, no las filas completas |
| `accessLevel` | No | No | Sí | No es un dato de la base. Lo decide `Reglas.NivelDeAcceso` según quién pregunta (RN-20) |
| Los nombres | En español (`Titulo`) | En inglés (`title`) | En inglés | La base es nuestra, pero el contrato es el del Avance 2 y no cambia |

### ¿En qué lugar se convierte?

En dos lugares, uno para cada dirección.

**De la entrada a la entidad**, en `CrearAsync`. Ahí copio campo por campo, con `PropietarioId = uid` y `Estado = "published"`.

`servidor-net/Servicios/IniciativaServicio.cs` · líneas 158–179

```csharp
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
```

**De la entidad a la salida**, en dos pasos. El primero es el `Select` de `Filas()` (el de la pregunta 2), que lee solo las columnas necesarias y no carga ninguna entidad. El segundo es `Convertir()`, que aplica `NivelDeAcceso` y arma, según el caso, `IniciativaResumenDto`, `IniciativaItemDto` o `IniciativaDetalleDto`.

### ¿Qué problema tendría si la ruta devolviera la entidad directamente?

1. **Se filtrarían datos sensibles.** `Iniciativa.Propietario` es un `Usuario`, y el usuario tiene `ContrasenaHash` y `Correo`. La rúbrica pide que ninguna respuesta exponga contraseñas ni hashes.
2. **Habría ciclos infinitos.** `Iniciativa.Propietario.IniciativasPropias[0].Propietario…` hace que el serializador de JSON falle, o habría que cortarlo a mano.
3. **Se rompería el contrato.** Saldrían `titulo` y `propietarioId` en lugar de `title` y `owner`, y faltarían `accessLevel`, `memberCount` y `availableSpots`. Con eso el cliente React dejaría de funcionar.
4. **Se perdería RN-20.** Una iniciativa restringida que no es mía tiene que salir recortada a `summary`, y con la entidad saldría completa.
5. **Quedaría abierto el *over-posting*.** Si la entrada fuera la entidad, el cliente podría mandar `estado` o `propietarioId`.

---

## Pregunta 4 · Records

> *Muestre al menos dos records de su proyecto. Explique por qué usó record y no class en esos casos, qué significa que sean inmutables, qué genera el compilador a partir de la declaración posicional y por qué las entidades de EF no se declaran como records.*

### ¿Qué records muestro?

El primero son los DTO de inicio de sesión.

`servidor-net/Dtos/AuthDtos.cs` · líneas 18–22

```csharp
// Entrada: POST /api/auth/login
public record LoginDto(string? Email, string? Password);

// Salida: POST /api/auth/login → { token, tokenType, expiresAt, user }
public record SesionDto(string Token, string TokenType, DateTime ExpiresAt, UsuarioPropioDto User);
```

El segundo es el formato de error del contrato, que uso en todas las respuestas de error.

`servidor-net/Dtos/RespuestaError.cs` · líneas 6–8

```csharp
public record DetalleCampo(string Field, string Message);                        // un mensaje por campo
public record CuerpoError(string Code, string Message, List<DetalleCampo> Details); // details siempre es un arreglo
public record RespuestaError(CuerpoError Error);                                 // la envoltura { "error": … }
```

### ¿Por qué usé `record` y no `class`?

Porque estos tipos son **datos que viajan**, como el cuerpo que llega, la respuesta que sale y el error. No tienen identidad propia ni comportamiento, y nadie los cambia después de crearlos. Además de eso:
- se declaran en una sola línea;
- dos `LoginDto` con el mismo correo y la misma contraseña son **iguales por valor**;
- `ToString()` muestra su contenido, lo que me ayuda al depurar.

### ¿Qué significa que sean inmutables?

La declaración posicional genera propiedades `init`, que se asignan al crear el objeto y después ya no se pueden cambiar. Por ejemplo, `login.Email = "otro"` no compila. Si necesito una variante, creo una copia con `with`, como `datos with { Email = "otro" }`, y el original se mantiene igual. Así nadie puede modificar a mitad de camino una respuesta que el servicio ya armó.

### ¿Qué genera el compilador a partir de la declaración posicional?

A partir de `public record LoginDto(string? Email, string? Password);` el compilador genera:
1. un **constructor** con esos dos parámetros, en ese orden;
2. dos **propiedades públicas**, `Email` y `Password`, con `get` e `init`;
3. **igualdad por valor**, porque `Equals`, `GetHashCode`, `==` y `!=` comparan las propiedades y no la referencia;
4. un **`ToString()`** del tipo `LoginDto { Email = …, Password = … }`;
5. un **`Deconstruct`**, que permite escribir `var (correo, clave) = datos;`;
6. el soporte para **`with`**, que es un constructor de copia que se usa al crear copias modificadas.

System.Text.Json usa ese constructor para crear el record cuando lee el JSON del cuerpo, y usa las propiedades para escribirlo en camelCase.

### ¿Por qué las entidades de EF no se declaran como records?

Tomo como ejemplo `public class Solicitud`, que es la del punto 5 de la pregunta 1.
1. **EF necesita cambiarlas.** El patrón de modificar es traer, cambiar y guardar, por ejemplo `solicitud.Estado = "cancelled"`. Con propiedades `init` eso no se podría.
2. **La identidad es la llave, no los valores.** Dos solicitudes con los mismos datos pero con distinto `Id` son filas distintas. Con la igualdad por valor de un record, EF y las colecciones las podrían confundir. El *change tracker* necesita identidad por referencia, es decir, una sola instancia por fila.
3. **Las navegaciones se llenan después** (`Usuario`, `Iniciativa` y las listas). EF crea el objeto vacío y después le asigna propiedad por propiedad.
4. **`ToString()`, `Equals` y `GetHashCode` generados** recorrerían las navegaciones. Como esas forman ciclos (`Iniciativa → Solicitudes → Iniciativa…`), se podría terminar en un desbordamiento de pila.

---

## Pregunta 5 · Comparación de los dos servidores y de las dos bases de datos

> *Muestre la misma operación en sus dos servidores (Express con MongoDB y ASP.NET Core con EF Core y SQL Server). Explique qué tuvo que construir a mano en uno que el otro resuelve por usted, cómo se guardaba una relación concreta del dominio en MongoDB (documento incrustado o referencia) y cómo se guarda ahora en tablas, y qué se ganó y qué se perdió con cada sistema de base de datos.*

### ¿Qué operación comparo?

Aceptar una solicitud, con `POST /api/requests/{id}/decision` con `"accepted"`. Es la regla RN-14, en la que la solicitud queda aceptada y el solicitante entra al equipo.

**En Express con MongoDB**, este es el servicio.

`servidor-js/src/services/solicitudes.service.js` · líneas 92–112

```js
export async function decidir(id, { decision, comment }, usuario) {
  const { solicitud, ini, esDueno } = await cargar(id, usuario);
  if (!esDueno) throw ErrorApi.prohibido('Solo el propietario de la iniciativa puede resolver solicitudes.');
  if (solicitud.status !== 'pending') throw ErrorApi.conflicto('NOT_PENDING', 'La solicitud ya fue resuelta o cancelada.');

  const resuelta = await repo.actualizarSiPendiente(id, { status: decision, decisionComment: comment || null, decidedAt: new Date() });
  if (!resuelta) throw ErrorApi.conflicto('NOT_PENDING', 'La solicitud ya fue resuelta o cancelada.');

  if (decision === 'accepted') {
    // RN-14: aceptar incorpora automáticamente al equipo, con control de cupo atómico.
    const actualizada = await iniciativasRepo.agregarMiembroSiHayCupo(ini._id, { userId: solicitud.userId, roleId: solicitud.roleId, joinedAt: new Date() });
    if (!actualizada) {
      await repo.revertirAPendiente(id); // sin transacciones: compensación manual
      const cerrada = !['published', 'forming'].includes(ini.status);
      throw cerrada
        ? ErrorApi.conflicto('INITIATIVE_CLOSED', 'La iniciativa ya no recibe integrantes.')
        : ErrorApi.conflicto('NO_SPOTS', 'La iniciativa ya completó los espacios previstos.');
    }
  }
  return serializarUna(resuelta);
}
```

Y estas son las dos actualizaciones condicionales del repositorio.

`servidor-js/src/repositories/solicitudes.repository.js` · líneas 43–48

```js
// Cambio de estado condicionado a que siga pendiente: si otra petición ya la resolvió, no modifica nada.
export const actualizarSiPendiente = (id, cambios) =>
  Request.findOneAndUpdate({ _id: id, status: 'pending' }, cambios, { new: true, runValidators: true }).lean();

export const revertirAPendiente = (id) =>
  Request.updateOne({ _id: id }, { status: 'pending', decisionComment: null, decidedAt: null });
```

`servidor-js/src/repositories/iniciativas.repository.js` · líneas 62–74

```js
// RN-14 y RN-15 en una sola operación atómica: solo agrega si sigue abierta, hay cupo y no es miembro.
export function agregarMiembroSiHayCupo(id, miembro) {
  return Initiative.findOneAndUpdate(
    {
      _id: id,
      status: { $in: ['published', 'forming'] },
      'members.userId': { $ne: miembro.userId },
      $expr: { $gt: ['$estimatedMembers', { $add: [{ $size: '$members' }, 1] }] },
    },
    { $push: { members: miembro }, $set: { status: 'forming' } },
    { new: true }
  ).lean();
}
```

**En ASP.NET Core con EF Core y SQL Server** es así.

`servidor-net/Servicios/SolicitudServicio.cs` · líneas 227–271

```csharp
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
```

### ¿Qué tuve que construir a mano en uno que el otro resuelve por mí?

| Tema | Express + MongoDB (a mano) | ASP.NET Core + EF (ya resuelto) |
|---|---|---|
| Atomicidad de dos cambios | Sin transacciones, porque uso MongoDB local en un solo servidor. Son dos `findOneAndUpdate` con la condición en el filtro, y una **compensación manual** (`revertirAPendiente`) si el segundo falla | **Una transacción** con `BeginTransactionAsync`, un `SaveChangesAsync` y `CommitAsync`. Si algo falla antes del commit, SQL Server deshace todo |
| Saber qué cambió | Escribir cada `$set`, `$push` y `$pull` | Con el *change tracker*, cambio la propiedad y `SaveChangesAsync` genera el `UPDATE` o el `INSERT` |
| Leer el cuerpo y su tipo | Revisar con `typeof` cada campo en el validador | El *model binding* crea el record y responde 400 si un tipo no corresponde |
| Crear las dependencias | Un `import` por cada módulo | Inyección de dependencias, con `AddScoped<SolicitudServicio>()` y el constructor |
| El token | `jwt.verify` y el middleware `identificar`, escritos a mano | `AddJwtBearer` valida la firma y la fecha. Lo único que agregué fue la revisión de tokens revocados en `OnTokenValidated` |

También pasó al revés. En .NET tuve que hacer a mano el formato de error del contrato (`Errores` e `InvalidModelStateResponseFactory`), los 401 con cuerpo (`OnChallenge`) y el 401 cuando llega un token roto a una ruta pública. En Express todo eso lo resolvía un solo middleware, `manejadorErrores`.

### ¿Cómo se guardaba una relación concreta en MongoDB y cómo se guarda ahora en tablas?

Escogí el equipo de una iniciativa.

**En MongoDB era un documento incrustado.** `members[]` vivía dentro de la iniciativa. Lo decidí así porque es una lista acotada (máximo 20), siempre se lee junto con la iniciativa, y agregar un miembro con el control de cupo era **una sola** operación atómica sobre el documento.

`servidor-js/src/models/Initiative.js` · líneas 4–9

```js
// Equipo embebido: acotado a 20 y siempre se lee con la iniciativa.
const miembroSchema = new Schema({
  userId: { type: Schema.Types.ObjectId, ref: 'User', required: true },
  roleId: { type: String, ref: 'Role', required: true },
  joinedAt: { type: Date, default: Date.now },
}, { _id: false });
```

`servidor-js/src/models/Initiative.js` · línea 24

```js
  members: { type: [miembroSchema], default: [] },
```

**En SQL Server es una tabla intermedia** muchos a muchos entre `Iniciativas` y `Usuarios`, que además guarda datos propios, el rol y la fecha. Su llave compuesta impide que alguien entre dos veces (RN-15), y las llaves foráneas impiden que exista un miembro de un usuario que no existe.

`servidor-net/sql/01-crear.sql` · líneas 138–150

```sql
-- Muchos a muchos iniciativa–usuario (el equipo), con datos propios: rol y fecha.
-- El propietario NO se guarda aquí (RN-16). La llave compuesta impide entrar dos veces (RN-15).
CREATE TABLE IniciativaMiembros (
    IniciativaId INT          NOT NULL
        CONSTRAINT FK_IniciativaMiembros_Iniciativas REFERENCES Iniciativas (Id),     -- se impide: con equipo se archiva (RN-09)
    UsuarioId    INT          NOT NULL
        CONSTRAINT FK_IniciativaMiembros_Usuarios REFERENCES Usuarios (Id),           -- se impide
    RolId        NVARCHAR(40) NOT NULL
        CONSTRAINT FK_IniciativaMiembros_Roles REFERENCES Roles (Id),                 -- se impide
    FechaIngreso DATETIME2    NOT NULL CONSTRAINT DF_IniciativaMiembros_Fecha DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_IniciativaMiembros PRIMARY KEY (IniciativaId, UsuarioId)
);
CREATE INDEX IX_IniciativaMiembros_Usuario ON IniciativaMiembros (UsuarioId);
```

### ¿Qué se ganó y qué se perdió con cada base de datos?

**Con MongoDB se ganaba:**
- un esquema flexible, porque agregar un campo no obliga a migrar la base;
- leer el equipo **sin JOIN**, porque está dentro de la iniciativa;
- la atomicidad natural dentro de un documento, como el `$push` con el cupo en el filtro.

**Con MongoDB se perdía:**
- la base acepta cualquier cosa, así que todas las reglas dependen del código;
- no hay llaves foráneas, entonces un `userId` puede apuntar a un usuario borrado;
- las operaciones entre colecciones necesitan una compensación manual.

**Con SQL Server se gana:**
- que la base **protege los datos por sí sola**, con llaves foráneas (no hay miembros de usuarios inexistentes), `CHECK` de los enumerados, `UNIQUE` del correo y del proyecto, y el índice filtrado de RN-11;
- **transacciones** que abarcan varias tablas;
- poder consultar desde cualquier lado con **JOIN**. Por ejemplo, «¿en qué equipos está Leonardo?» es un `WHERE UsuarioId = 1` con índice;
- que **no hay datos duplicados**.

**Con SQL Server se pierde:**
- simplicidad, porque hay más piezas, con 14 tablas en lugar de 8 colecciones, y una tabla por cada arreglo;
- leer una iniciativa con su equipo exige JOIN o varias consultas (`AsSplitQuery`);
- cambiar el esquema exige un `ALTER TABLE` o una migración;
- los ids pasaron de ObjectId a `INT`, así que tuve que traducir las referencias con una tabla de equivalencias (`docs/modelo-datos.md`, paso 4).