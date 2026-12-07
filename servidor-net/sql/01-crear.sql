-- 01-crear.sql · Crea la base InnovationHub y sus 14 tablas.
-- El diseño completo (tipos, reglas y qué pasa al borrar) está en docs/modelo-datos.md, sección «Tablas».
-- Las tablas se crean por niveles: una llave foránea solo puede apuntar a una tabla que ya existe.
-- Los valores de los enumerados quedan en inglés porque son los del contrato de la API.

CREATE DATABASE InnovationHub;
GO

USE InnovationHub;
GO

-- El índice único filtrado de Solicitudes exige QUOTED_IDENTIFIER ON (SSMS lo trae así; sqlcmd no).
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- ═══════════════════════════════════════════════════════════════════════
-- Nivel 1 · Tablas que no apuntan a ninguna otra
-- ═══════════════════════════════════════════════════════════════════════

CREATE TABLE Usuarios (
    Id                    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
    Nombre                NVARCHAR(60)  NOT NULL,
    PrimerApellido        NVARCHAR(60)  NOT NULL,
    SegundoApellido       NVARCHAR(60)  NULL,
    Correo                NVARCHAR(120) NOT NULL CONSTRAINT UQ_Usuarios_Correo UNIQUE,      -- RN-01
    ContrasenaHash        NVARCHAR(100) NOT NULL,                                           -- hash de PasswordHasher, nunca la contraseña
    TipoMiembro           NVARCHAR(10)  NOT NULL
        CONSTRAINT CK_Usuarios_TipoMiembro CHECK (TipoMiembro IN ('student', 'teacher', 'staff')),
    Carrera               NVARCHAR(60)  NOT NULL,
    Biografia             NVARCHAR(500) NULL,
    HorasDisponibles      TINYINT       NOT NULL CONSTRAINT DF_Usuarios_Horas DEFAULT 0
        CONSTRAINT CK_Usuarios_Horas CHECK (HorasDisponibles BETWEEN 0 AND 40),
    DetalleDisponibilidad NVARCHAR(100) NULL,
    PortafolioUrl         NVARCHAR(200) NULL,
    Estado                NVARCHAR(10)  NOT NULL CONSTRAINT DF_Usuarios_Estado DEFAULT 'active'
        CONSTRAINT CK_Usuarios_Estado CHECK (Estado IN ('active', 'inactive')),           -- RN-03
    TerminosAceptadosEn   DATETIME2     NULL,
    CreadoEn              DATETIME2     NOT NULL CONSTRAINT DF_Usuarios_CreadoEn DEFAULT SYSUTCDATETIME(),
    ActualizadoEn         DATETIME2     NOT NULL CONSTRAINT DF_Usuarios_ActualizadoEn DEFAULT SYSUTCDATETIME()
);

-- Catálogos: conservan el id de texto del contrato ('cat-educacion', 'comp-cloud', 'rol-frontend')
CREATE TABLE Categorias (
    Id     NVARCHAR(40) NOT NULL CONSTRAINT PK_Categorias PRIMARY KEY,
    Nombre NVARCHAR(60) NOT NULL CONSTRAINT UQ_Categorias_Nombre UNIQUE,
    Icono  NVARCHAR(40) NULL
);

CREATE TABLE Competencias (
    Id     NVARCHAR(40) NOT NULL CONSTRAINT PK_Competencias PRIMARY KEY,
    Nombre NVARCHAR(60) NOT NULL CONSTRAINT UQ_Competencias_Nombre UNIQUE,
    Area   NVARCHAR(60) NULL
);

CREATE TABLE Roles (
    Id     NVARCHAR(40) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Nombre NVARCHAR(60) NOT NULL CONSTRAINT UQ_Roles_Nombre UNIQUE
);

-- Tokens cerrados con POST /auth/logout. Una tarea programada borra las filas vencidas.
CREATE TABLE TokensRevocados (
    Jti      UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TokensRevocados PRIMARY KEY,
    ExpiraEn DATETIME2        NOT NULL
);
GO

-- ═══════════════════════════════════════════════════════════════════════
-- Nivel 2 · Apuntan a Usuarios, Categorias y Competencias
-- ═══════════════════════════════════════════════════════════════════════

-- Muchos a muchos usuario–competencia, con dato propio (Nivel)
CREATE TABLE UsuarioCompetencias (
    UsuarioId     INT          NOT NULL
        CONSTRAINT FK_UsuarioCompetencias_Usuarios REFERENCES Usuarios (Id) ON DELETE CASCADE,
    CompetenciaId NVARCHAR(40) NOT NULL
        CONSTRAINT FK_UsuarioCompetencias_Competencias REFERENCES Competencias (Id),   -- NO ACTION: se impide
    Nivel         NVARCHAR(15) NOT NULL
        CONSTRAINT CK_UsuarioCompetencias_Nivel CHECK (Nivel IN ('basic', 'intermediate', 'advanced')),
    CONSTRAINT PK_UsuarioCompetencias PRIMARY KEY (UsuarioId, CompetenciaId)
);

CREATE TABLE UsuarioIntereses (
    UsuarioId INT          NOT NULL
        CONSTRAINT FK_UsuarioIntereses_Usuarios REFERENCES Usuarios (Id) ON DELETE CASCADE,
    Interes   NVARCHAR(30) NOT NULL CONSTRAINT CK_UsuarioIntereses_Largo CHECK (LEN(Interes) >= 2),
    CONSTRAINT PK_UsuarioIntereses PRIMARY KEY (UsuarioId, Interes)
);

CREATE TABLE Iniciativas (
    Id                   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Iniciativas PRIMARY KEY,
    Titulo               NVARCHAR(80)   NOT NULL CONSTRAINT CK_Iniciativas_Titulo CHECK (LEN(Titulo) >= 5),
    Tipo                 NVARCHAR(10)   NOT NULL
        CONSTRAINT CK_Iniciativas_Tipo CHECK (Tipo IN ('idea', 'need', 'challenge')),                       -- RN-04
    Resumen              NVARCHAR(160)  NOT NULL CONSTRAINT CK_Iniciativas_Resumen CHECK (LEN(Resumen) >= 10),
    Descripcion          NVARCHAR(2000) NOT NULL CONSTRAINT CK_Iniciativas_Descripcion CHECK (LEN(Descripcion) >= 20),
    Problema             NVARCHAR(1000) NOT NULL CONSTRAINT CK_Iniciativas_Problema CHECK (LEN(Problema) >= 10),
    Beneficiarios        NVARCHAR(500)  NOT NULL CONSTRAINT CK_Iniciativas_Beneficiarios CHECK (LEN(Beneficiarios) >= 5),
    CategoriaId          NVARCHAR(40)   NOT NULL
        CONSTRAINT FK_Iniciativas_Categorias REFERENCES Categorias (Id),                                     -- se impide
    IntegrantesEstimados TINYINT        NOT NULL
        CONSTRAINT CK_Iniciativas_Integrantes CHECK (IntegrantesEstimados BETWEEN 1 AND 20),
    Visibilidad          NVARCHAR(15)   NOT NULL
        CONSTRAINT CK_Iniciativas_Visibilidad CHECK (Visibilidad IN ('public', 'institutional', 'restricted', 'private')),  -- RN-05
    PropietarioId        INT            NOT NULL
        CONSTRAINT FK_Iniciativas_Usuarios REFERENCES Usuarios (Id),                                         -- RN-02, se impide
    Estado               NVARCHAR(10)   NOT NULL CONSTRAINT DF_Iniciativas_Estado DEFAULT 'published'
        CONSTRAINT CK_Iniciativas_Estado CHECK (Estado IN ('draft', 'published', 'forming', 'project', 'archived')),
    CreadoEn             DATETIME2      NOT NULL CONSTRAINT DF_Iniciativas_CreadoEn DEFAULT SYSUTCDATETIME(),
    ActualizadoEn        DATETIME2      NOT NULL CONSTRAINT DF_Iniciativas_ActualizadoEn DEFAULT SYSUTCDATETIME()
);

CREATE INDEX IX_Iniciativas_Estado_Tipo_Categoria ON Iniciativas (Estado, Tipo, CategoriaId);
CREATE INDEX IX_Iniciativas_Propietario ON Iniciativas (PropietarioId);
GO

-- ═══════════════════════════════════════════════════════════════════════
-- Nivel 3 · Apuntan a Iniciativas (y a Competencias, Usuarios o Roles)
-- ═══════════════════════════════════════════════════════════════════════

-- Muchos a muchos iniciativa–competencia, sin datos propios
CREATE TABLE IniciativaCompetencias (
    IniciativaId  INT          NOT NULL
        CONSTRAINT FK_IniciativaCompetencias_Iniciativas REFERENCES Iniciativas (Id) ON DELETE CASCADE,
    CompetenciaId NVARCHAR(40) NOT NULL
        CONSTRAINT FK_IniciativaCompetencias_Competencias REFERENCES Competencias (Id),                       -- se impide
    CONSTRAINT PK_IniciativaCompetencias PRIMARY KEY (IniciativaId, CompetenciaId)
);
CREATE INDEX IX_IniciativaCompetencias_Competencia ON IniciativaCompetencias (CompetenciaId);

CREATE TABLE IniciativaEtiquetas (
    IniciativaId INT          NOT NULL
        CONSTRAINT FK_IniciativaEtiquetas_Iniciativas REFERENCES Iniciativas (Id) ON DELETE CASCADE,
    Etiqueta     NVARCHAR(30) NOT NULL CONSTRAINT CK_IniciativaEtiquetas_Largo CHECK (LEN(Etiqueta) >= 2),
    CONSTRAINT PK_IniciativaEtiquetas PRIMARY KEY (IniciativaId, Etiqueta)
);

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
GO

-- ═══════════════════════════════════════════════════════════════════════
-- Nivel 4 · Solicitudes y Proyectos
-- ═══════════════════════════════════════════════════════════════════════

CREATE TABLE Solicitudes (
    Id                    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Solicitudes PRIMARY KEY,
    IniciativaId          INT           NOT NULL
        CONSTRAINT FK_Solicitudes_Iniciativas REFERENCES Iniciativas (Id),            -- se impide (RN-09)
    UsuarioId             INT           NOT NULL
        CONSTRAINT FK_Solicitudes_Usuarios REFERENCES Usuarios (Id),                  -- se impide
    Mensaje               NVARCHAR(300) NOT NULL CONSTRAINT CK_Solicitudes_Mensaje CHECK (LEN(Mensaje) >= 15),
    CompetenciaOfrecidaId NVARCHAR(40)  NOT NULL
        CONSTRAINT FK_Solicitudes_Competencias REFERENCES Competencias (Id),          -- se impide
    RolId                 NVARCHAR(40)  NOT NULL
        CONSTRAINT FK_Solicitudes_Roles REFERENCES Roles (Id),                        -- se impide
    Disponibilidad        NVARCHAR(20)  NOT NULL,
    Estado                NVARCHAR(10)  NOT NULL CONSTRAINT DF_Solicitudes_Estado DEFAULT 'pending'
        CONSTRAINT CK_Solicitudes_Estado CHECK (Estado IN ('pending', 'accepted', 'rejected', 'cancelled')),
    ComentarioDecision    NVARCHAR(300) NULL,
    DecididaEn            DATETIME2     NULL,
    CreadoEn              DATETIME2     NOT NULL CONSTRAINT DF_Solicitudes_CreadoEn DEFAULT SYSUTCDATETIME(),
    ActualizadoEn         DATETIME2     NOT NULL CONSTRAINT DF_Solicitudes_ActualizadoEn DEFAULT SYSUTCDATETIME(),
    -- Tiene fecha de decisión si y solo si fue aceptada o rechazada
    CONSTRAINT CK_Solicitudes_Decision CHECK (
        (Estado IN ('accepted', 'rejected') AND DecididaEn IS NOT NULL)
        OR (Estado IN ('pending', 'cancelled') AND DecididaEn IS NULL))
);

-- RN-11: una sola solicitud pendiente por usuario e iniciativa (sí puede volver a pedir tras un rechazo)
CREATE UNIQUE INDEX UX_Solicitudes_PendienteUnica ON Solicitudes (IniciativaId, UsuarioId) WHERE Estado = 'pending';
CREATE INDEX IX_Solicitudes_Usuario_Creado ON Solicitudes (UsuarioId, CreadoEn DESC);

CREATE TABLE Proyectos (
    Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Proyectos PRIMARY KEY,
    IniciativaId     INT            NOT NULL
        CONSTRAINT FK_Proyectos_Iniciativas REFERENCES Iniciativas (Id)               -- se impide (RN-19)
        CONSTRAINT UQ_Proyectos_Iniciativa UNIQUE,                                    -- RN-18
    Nombre           NVARCHAR(80)   NOT NULL CONSTRAINT CK_Proyectos_Nombre CHECK (LEN(Nombre) >= 5),
    Objetivo         NVARCHAR(300)  NOT NULL CONSTRAINT CK_Proyectos_Objetivo CHECK (LEN(Objetivo) >= 10),
    Descripcion      NVARCHAR(2000) NOT NULL CONSTRAINT CK_Proyectos_Descripcion CHECK (LEN(Descripcion) >= 20),
    FechaInicio      DATE           NOT NULL,
    FechaFinEstimada DATE           NULL,
    RepositorioUrl   NVARCHAR(200)  NULL,
    Estado           NVARCHAR(15)   NOT NULL CONSTRAINT DF_Proyectos_Estado DEFAULT 'planning'
        CONSTRAINT CK_Proyectos_Estado CHECK (Estado IN ('planning', 'in_progress', 'paused', 'finished', 'archived')),
    CreadoEn         DATETIME2      NOT NULL CONSTRAINT DF_Proyectos_CreadoEn DEFAULT SYSUTCDATETIME(),
    ActualizadoEn    DATETIME2      NOT NULL CONSTRAINT DF_Proyectos_ActualizadoEn DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Proyectos_Fechas CHECK (FechaFinEstimada IS NULL OR FechaFinEstimada >= FechaInicio)
);
GO

-- ═══════════════════════════════════════════════════════════════════════
-- Nivel 5 · Apunta a Proyectos
-- ═══════════════════════════════════════════════════════════════════════

CREATE TABLE ProyectoTecnologias (
    ProyectoId INT          NOT NULL
        CONSTRAINT FK_ProyectoTecnologias_Proyectos REFERENCES Proyectos (Id) ON DELETE CASCADE,
    Tecnologia NVARCHAR(40) NOT NULL,
    CONSTRAINT PK_ProyectoTecnologias PRIMARY KEY (ProyectoId, Tecnologia)
);
GO