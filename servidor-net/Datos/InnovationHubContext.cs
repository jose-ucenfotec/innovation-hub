// Datos/InnovationHubContext.cs · La puerta de entrada a la base InnovationHub.
// La base la crean los scripts de sql/ (01-crear.sql). Este contexto solo describe esas tablas
// para que EF sepa cómo leerlas y escribirlas: no crea ni modifica la base.
using InnovationHubApi.Modelos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace InnovationHubApi.Datos;

public class InnovationHubContext : DbContext
{
    public InnovationHubContext(DbContextOptions<InnovationHubContext> opciones) : base(opciones)
    {
    }

    // Un DbSet por tabla. IniciativaCompetencias no tiene DbSet propio: es una tabla intermedia
    // sin datos propios y EF la maneja por dentro con las listas Iniciativa.Competencias y Competencia.Iniciativas.
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Competencia> Competencias => Set<Competencia>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<TokenRevocado> TokensRevocados => Set<TokenRevocado>();
    public DbSet<UsuarioCompetencia> UsuarioCompetencias => Set<UsuarioCompetencia>();
    public DbSet<UsuarioInteres> UsuarioIntereses => Set<UsuarioInteres>();
    public DbSet<Iniciativa> Iniciativas => Set<Iniciativa>();
    public DbSet<IniciativaEtiqueta> IniciativaEtiquetas => Set<IniciativaEtiqueta>();
    public DbSet<IniciativaMiembro> IniciativaMiembros => Set<IniciativaMiembro>();
    public DbSet<Solicitud> Solicitudes => Set<Solicitud>();
    public DbSet<Proyecto> Proyectos => Set<Proyecto>();
    public DbSet<ProyectoTecnologia> ProyectoTecnologias => Set<ProyectoTecnologia>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ── Nivel 1 ──────────────────────────────────────────
        modelBuilder.Entity<Usuario>(u =>
        {
            u.ToTable("Usuarios");
            u.HasIndex(x => x.Correo).IsUnique();                       // RN-01
        });
        modelBuilder.Entity<Categoria>().ToTable("Categorias");
        modelBuilder.Entity<Competencia>().ToTable("Competencias");
        modelBuilder.Entity<Rol>().ToTable("Roles");
        modelBuilder.Entity<TokenRevocado>(t =>
        {
            t.ToTable("TokensRevocados");
            t.HasKey(x => x.Jti);
        });

        // ── Nivel 2 ──────────────────────────────────────────
        modelBuilder.Entity<UsuarioCompetencia>(uc =>
        {
            uc.ToTable("UsuarioCompetencias");
            uc.HasKey(x => new { x.UsuarioId, x.CompetenciaId });       // llave compuesta: no se repite
            uc.HasOne(x => x.Usuario).WithMany(u => u.Competencias)
                .HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            uc.HasOne(x => x.Competencia).WithMany()
                .HasForeignKey(x => x.CompetenciaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UsuarioInteres>(ui =>
        {
            ui.ToTable("UsuarioIntereses");
            ui.HasKey(x => new { x.UsuarioId, x.Interes });
            ui.HasOne(x => x.Usuario).WithMany(u => u.Intereses)
                .HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Iniciativa>(i =>
        {
            i.ToTable("Iniciativas");
            i.HasOne(x => x.Categoria).WithMany(c => c.Iniciativas)
                .HasForeignKey(x => x.CategoriaId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne(x => x.Propietario).WithMany(u => u.IniciativasPropias)
                .HasForeignKey(x => x.PropietarioId).OnDelete(DeleteBehavior.Restrict);

            // Muchos a muchos iniciativa–competencia por la tabla intermedia IniciativaCompetencias
            i.HasMany(x => x.Competencias).WithMany(c => c.Iniciativas)
                .UsingEntity<Dictionary<string, object>>(
                    "IniciativaCompetencias",
                    derecha => derecha.HasOne<Competencia>().WithMany()
                        .HasForeignKey("CompetenciaId").OnDelete(DeleteBehavior.Restrict),
                    izquierda => izquierda.HasOne<Iniciativa>().WithMany()
                        .HasForeignKey("IniciativaId").OnDelete(DeleteBehavior.Cascade),
                    tabla => tabla.HasKey("IniciativaId", "CompetenciaId"));
        });

        // ── Nivel 3 ──────────────────────────────────────────
        modelBuilder.Entity<IniciativaEtiqueta>(e =>
        {
            e.ToTable("IniciativaEtiquetas");
            e.HasKey(x => new { x.IniciativaId, x.Etiqueta });
            e.HasOne(x => x.Iniciativa).WithMany(i => i.Etiquetas)
                .HasForeignKey(x => x.IniciativaId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<IniciativaMiembro>(m =>
        {
            m.ToTable("IniciativaMiembros");
            m.HasKey(x => new { x.IniciativaId, x.UsuarioId });          // RN-15: nadie entra dos veces
            m.HasOne(x => x.Iniciativa).WithMany(i => i.Miembros)
                .HasForeignKey(x => x.IniciativaId).OnDelete(DeleteBehavior.Restrict);
            m.HasOne(x => x.Usuario).WithMany(u => u.Membresias)
                .HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            m.HasOne(x => x.Rol).WithMany()
                .HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
        });

        // ── Nivel 4 ──────────────────────────────────────────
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

        modelBuilder.Entity<Proyecto>(p =>
        {
            p.ToTable("Proyectos");
            p.HasOne(x => x.Iniciativa).WithOne(i => i.Proyecto)       // 1 a 0..1: IniciativaId UNIQUE (RN-18)
                .HasForeignKey<Proyecto>(x => x.IniciativaId).OnDelete(DeleteBehavior.Restrict);
        });

        // ── Nivel 5 ──────────────────────────────────────────
        modelBuilder.Entity<ProyectoTecnologia>(t =>
        {
            t.ToTable("ProyectoTecnologias");
            t.HasKey(x => new { x.ProyectoId, x.Tecnologia });
            t.HasOne(x => x.Proyecto).WithMany(p => p.Tecnologias)
                .HasForeignKey(x => x.ProyectoId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── Fechas en UTC ────────────────────────────────────
        ValueConverter<DateTime, DateTime> utc = new ValueConverter<DateTime, DateTime>(
            v => v.ToUniversalTime(), v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        ValueConverter<DateTime?, DateTime?> utcNulo = new ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue ? v.Value.ToUniversalTime() : v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
        foreach (var entidad in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var propiedad in entidad.GetProperties())
            {
                if (propiedad.ClrType == typeof(DateTime)) propiedad.SetValueConverter(utc);
                else if (propiedad.ClrType == typeof(DateTime?)) propiedad.SetValueConverter(utcNulo);
            }
        }
    }
}