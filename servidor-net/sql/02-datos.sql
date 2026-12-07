-- 02-datos.sql · Los datos de prueba: los mismos del servidor Express (servidor-js/src/seed/datos).
-- Ejecutar después de 01-crear.sql. Se cargan en el orden de los niveles del 01.
-- Los Id se fijan con IDENTITY_INSERT (1, 2, 3…): son los de la tabla de equivalencias de docs/modelo-datos.md.
-- La contraseña de los cuatro usuarios es Prueba123!. ContrasenaHash es su hash en el formato de PasswordHasher.
USE InnovationHub;
GO

-- El índice único filtrado de Solicitudes exige QUOTED_IDENTIFIER ON (SSMS lo trae así; sqlcmd no).
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- ── Nivel 1 ─────────────────────────────────────────────
SET IDENTITY_INSERT Usuarios ON;
INSERT INTO Usuarios (Id, Nombre, PrimerApellido, SegundoApellido, Correo, ContrasenaHash, TipoMiembro, Carrera, Biografia,
    HorasDisponibles, DetalleDisponibilidad, PortafolioUrl, Estado, TerminosAceptadosEn, CreadoEn, ActualizadoEn) VALUES
    (1, N'Leonardo', N'Brenes', N'Arias', N'leonardo.brenes@ucenfotec.ac.cr', 'AQAAAAIAAYagAAAAEBUaojuttG5qfvkZGOeLQmcxNsxxrob64SprGvnbf5ykmJt7JV0e8f7da43a5wIfkg==', N'student', N'Ingeniería del Software', N'Cuarto cuatrimestre. Me interesa el desarrollo web y armar comunidades técnicas en Cenfotec.', 6, N'tardes y fines de semana', N'https://github.com/leonardobrenes', N'active', '2026-09-01 14:00:00.000', '2026-09-01 14:00:00.000', '2026-09-20 14:00:00.000'),
    (2, N'Donatello', N'Quirós', NULL, N'donatello.quiros@ucenfotec.ac.cr', 'AQAAAAIAAYagAAAAEBUaojuttG5qfvkZGOeLQmcxNsxxrob64SprGvnbf5ykmJt7JV0e8f7da43a5wIfkg==', N'teacher', N'Ciberseguridad', N'Docente de redes y seguridad. Busco proyectos aplicados para mis cursos.', 4, N'martes y jueves', NULL, N'active', '2026-09-01 14:00:00.000', '2026-09-01 14:00:00.000', '2026-09-01 14:00:00.000'),
    (3, N'Rafael', N'Montero', N'Chaves', N'rafael.montero@ucenfotec.ac.cr', 'AQAAAAIAAYagAAAAEBUaojuttG5qfvkZGOeLQmcxNsxxrob64SprGvnbf5ykmJt7JV0e8f7da43a5wIfkg==', N'student', N'Ingeniería en Ciberseguridad', N'Coordino el grupo estudiantil de seguridad informática.', 3, N'mañanas', NULL, N'active', '2026-09-02 14:00:00.000', '2026-09-02 14:00:00.000', '2026-09-02 14:00:00.000'),
    (4, N'Miguel', N'Solano', NULL, N'miguel.solano@ucenfotec.ac.cr', 'AQAAAAIAAYagAAAAEBUaojuttG5qfvkZGOeLQmcxNsxxrob64SprGvnbf5ykmJt7JV0e8f7da43a5wIfkg==', N'staff', N'Tecnologías de Información', NULL, 0, NULL, N'https://github.com/miguelsolano', N'active', '2026-09-03 14:00:00.000', '2026-09-03 14:00:00.000', '2026-09-03 14:00:00.000');
SET IDENTITY_INSERT Usuarios OFF;

INSERT INTO Categorias (Id, Nombre, Icono) VALUES
    (N'cat-software', N'Desarrollo de software', N'bi-code-slash'),
    (N'cat-ciberseguridad', N'Ciberseguridad', N'bi-shield-lock'),
    (N'cat-sistemas', N'Sistemas e infraestructura', N'bi-hdd-network'),
    (N'cat-diseno', N'Diseño y experiencia digital', N'bi-palette'),
    (N'cat-educacion', N'Educación y mentorías', N'bi-mortarboard'),
    (N'cat-emprendimiento', N'Emprendimiento tecnológico', N'bi-rocket-takeoff'),
    (N'cat-impacto-social', N'Impacto social', N'bi-people'),
    (N'cat-otro', N'Otro', N'bi-three-dots');

INSERT INTO Competencias (Id, Nombre, Area) VALUES
    (N'comp-desarrollo-web', N'Desarrollo web (JavaScript y React)', N'Desarrollo'),
    (N'comp-diseno-ux', N'Diseño UX/UI', N'Diseño'),
    (N'comp-diseno-grafico', N'Diseño gráfico y multimedia', N'Diseño'),
    (N'comp-analisis-datos', N'Análisis de datos', N'Datos'),
    (N'comp-gestion-agil', N'Gestión ágil (Scrum)', N'Gestión'),
    (N'comp-redes', N'Redes y sistemas operativos', N'Infraestructura'),
    (N'comp-cloud', N'Cloud y DevOps', N'Infraestructura'),
    (N'comp-ciberseguridad', N'Ciberseguridad y hacking ético', N'Seguridad');

INSERT INTO Roles (Id, Nombre) VALUES
    (N'rol-frontend', N'Desarrollo frontend'),
    (N'rol-backend', N'Desarrollo backend'),
    (N'rol-ux', N'Diseño UX/UI'),
    (N'rol-datos', N'Análisis de datos'),
    (N'rol-coordinacion', N'Scrum Master / coordinación'),
    (N'rol-comunicacion', N'Documentación y difusión'),
    (N'rol-investigacion', N'Investigación'),
    (N'rol-infraestructura', N'Infraestructura y seguridad');
GO

-- ── Nivel 2 ─────────────────────────────────────────────
-- Qué competencias tiene cada usuario
INSERT INTO UsuarioCompetencias (UsuarioId, CompetenciaId, Nivel) VALUES
    (1, N'comp-desarrollo-web', N'advanced'),
    (1, N'comp-gestion-agil', N'intermediate'),
    (2, N'comp-analisis-datos', N'advanced'),
    (2, N'comp-redes', N'advanced'),
    (3, N'comp-gestion-agil', N'intermediate'),
    (3, N'comp-ciberseguridad', N'advanced'),
    (3, N'comp-analisis-datos', N'basic'),
    (4, N'comp-cloud', N'advanced'),
    (4, N'comp-diseno-ux', N'basic');

INSERT INTO UsuarioIntereses (UsuarioId, Interes) VALUES
    (1, N'software'),
    (1, N'mentorías'),
    (2, N'redes'),
    (2, N'monitoreo'),
    (3, N'hacking ético'),
    (3, N'certificaciones'),
    (4, N'infraestructura');

SET IDENTITY_INSERT Iniciativas ON;
INSERT INTO Iniciativas (Id, Titulo, Tipo, Resumen, Descripcion, Problema, Beneficiarios, CategoriaId,
    IntegrantesEstimados, Visibilidad, PropietarioId, Estado, CreadoEn, ActualizadoEn) VALUES
    (1, N'Plataforma de mentorías de programación', N'idea', N'Conectar estudiantes avanzados de software con quienes empiezan a programar.', N'Hoy las mentorías se coordinan por chat y dependen de conocidos. Proponemos una plataforma para publicar horarios, emparejar mentores por tecnología y registrar las sesiones.', N'Los estudiantes de primer ingreso no saben a quién pedir ayuda fuera de clase.', N'Estudiantes de primer ingreso de las carreras de software.', N'cat-educacion', 4, N'public', 1, N'forming', '2026-09-08 15:00:00.000', '2026-09-20 15:00:00.000'),
    (2, N'Monitoreo de la red de los laboratorios', N'challenge', N'Tablero en tiempo real del tráfico y la disponibilidad de la red de los laboratorios.', N'Cuando la red de un laboratorio se satura o se cae, el área de TI se entera por los estudiantes. Se busca un sistema de monitoreo con alertas tempranas.', N'Caídas y saturación de la red sin datos para prevenirlas.', N'Estudiantes, docentes y el área de TI.', N'cat-sistemas', 3, N'public', 2, N'project', '2026-08-30 15:00:00.000', '2026-09-20 15:00:00.000'),
    (3, N'Grupos de estudio para certificaciones de seguridad', N'need', N'Preparación entre pares para Security+, CCNA y CEH.', N'Muchos estudiantes quieren certificarse, pero estudian solos y abandonan. Se busca organizar grupos semanales con simulacros y laboratorios prácticos.', N'Baja tasa de aprobación de certificaciones por falta de acompañamiento.', N'Estudiantes de Ciberseguridad y de Redes.', N'cat-ciberseguridad', 5, N'institutional', 3, N'published', '2026-09-10 15:00:00.000', '2026-09-10 15:00:00.000'),
    (4, N'Galería web de proyectos de graduación', N'idea', N'Un sitio para mostrar los proyectos finales de todas las carreras de Cenfotec.', N'Los proyectos de graduación se presentan una vez y se pierden. Proponemos una galería pública con capturas, video y enlace al repositorio de cada proyecto.', N'El trabajo de los estudiantes no queda visible para empresas ni para nuevas generaciones.', N'Estudiantes que buscan empleo y futuros estudiantes.', N'cat-diseno', 3, N'public', 1, N'published', '2026-09-14 15:00:00.000', '2026-09-14 15:00:00.000'),
    (5, N'Reducir el tiempo de atención de la mesa de ayuda', N'challenge', N'Optimizar el proceso de tiquetes de soporte técnico del campus.', N'El tiempo promedio de resolución de un tiquete supera las 48 horas. Se busca analizar los tiquetes históricos para clasificar y priorizar mejor.', N'Insatisfacción de estudiantes y docentes por demoras en soporte técnico.', N'Personal administrativo, docentes y estudiantes.', N'cat-sistemas', 2, N'restricted', 4, N'published', '2026-09-12 15:00:00.000', '2026-09-18 15:00:00.000'),
    (6, N'Laboratorio de práctica en la nube', N'need', N'Un entorno compartido en la nube para practicar DevOps sin costo.', N'Los cursos de infraestructura necesitan servidores para practicar despliegues, pero cada estudiante paga su propia cuenta. Se busca un laboratorio común con cuotas y plantillas listas.', N'Practicar en la nube es caro y cada curso arma su entorno desde cero.', N'Estudiantes de Sistemas, Redes y Desarrollo de Software.', N'cat-sistemas', 6, N'public', 2, N'forming', '2026-09-05 15:00:00.000', '2026-09-13 15:00:00.000'),
    (7, N'Gestor de contraseñas para el grupo de investigación', N'idea', N'Herramienta privada para compartir credenciales del laboratorio de forma segura.', N'Las credenciales de los equipos del laboratorio se comparten por chat. Se propone un gestor cifrado con permisos por persona y registro de accesos.', N'Credenciales compartidas sin control ni trazabilidad.', N'Integrantes del grupo de investigación en seguridad.', N'cat-ciberseguridad', 3, N'private', 3, N'forming', '2026-09-16 15:00:00.000', '2026-09-19 15:00:00.000'),
    (8, N'CTF interuniversitario de ciberseguridad', N'challenge', N'Organizar una competencia Capture the Flag abierta a otras universidades.', N'Los estudiantes practican retos de seguridad por su cuenta. Se busca organizar un CTF anual con retos propios, tabla de posiciones e identidad visual del evento.', N'No hay un espacio para que los estudiantes midan sus habilidades de seguridad con otras universidades.', N'Estudiantes de Ciberseguridad y comunidad técnica universitaria.', N'cat-ciberseguridad', 4, N'public', 4, N'published', '2026-09-21 15:00:00.000', '2026-09-21 15:00:00.000');
SET IDENTITY_INSERT Iniciativas OFF;
GO

-- ── Nivel 3 ─────────────────────────────────────────────
-- Qué competencias requiere cada iniciativa
INSERT INTO IniciativaCompetencias (IniciativaId, CompetenciaId) VALUES
    (1, N'comp-desarrollo-web'),
    (1, N'comp-diseno-ux'),
    (1, N'comp-gestion-agil'),
    (2, N'comp-analisis-datos'),
    (2, N'comp-redes'),
    (2, N'comp-desarrollo-web'),
    (3, N'comp-gestion-agil'),
    (3, N'comp-ciberseguridad'),
    (4, N'comp-desarrollo-web'),
    (4, N'comp-diseno-grafico'),
    (5, N'comp-analisis-datos'),
    (6, N'comp-gestion-agil'),
    (6, N'comp-cloud'),
    (7, N'comp-diseno-ux'),
    (7, N'comp-desarrollo-web'),
    (8, N'comp-ciberseguridad'),
    (8, N'comp-diseno-grafico'),
    (8, N'comp-gestion-agil');

INSERT INTO IniciativaEtiquetas (IniciativaId, Etiqueta) VALUES
    (1, N'mentorías'),
    (1, N'programación'),
    (2, N'redes'),
    (2, N'monitoreo'),
    (3, N'certificaciones'),
    (3, N'tutorías'),
    (4, N'portafolio'),
    (4, N'graduación'),
    (5, N'soporte'),
    (5, N'procesos'),
    (6, N'cloud'),
    (6, N'devops'),
    (7, N'seguridad'),
    (7, N'contraseñas'),
    (8, N'ctf'),
    (8, N'competencia'),
    (8, N'evento');

-- Quién está en cada equipo (el propietario no va aquí: cuenta solo, RN-16)
INSERT INTO IniciativaMiembros (IniciativaId, UsuarioId, RolId, FechaIngreso) VALUES
    (1, 2, N'rol-backend', '2026-09-12 15:00:00.000'),
    (2, 1, N'rol-frontend', '2026-09-11 15:00:00.000'),
    (2, 3, N'rol-datos', '2026-09-11 15:00:00.000'),
    (6, 4, N'rol-infraestructura', '2026-09-13 15:00:00.000'),
    (7, 1, N'rol-frontend', '2026-09-17 15:00:00.000');
GO

-- ── Nivel 4 ─────────────────────────────────────────────
SET IDENTITY_INSERT Solicitudes ON;
INSERT INTO Solicitudes (Id, IniciativaId, UsuarioId, Mensaje, CompetenciaOfrecidaId, RolId, Disponibilidad, Estado,
    ComentarioDecision, DecididaEn, CreadoEn, ActualizadoEn) VALUES
    (1, 2, 3, N'Puedo analizar los registros de tráfico y detectar patrones de saturación.', N'comp-analisis-datos', N'rol-datos', N'6 h/semana', N'accepted', N'Bienvenido al equipo.', '2026-09-11 15:00:00.000', '2026-09-10 15:00:00.000', '2026-09-11 15:00:00.000'),
    (2, 6, 4, N'Administro servidores del campus y puedo preparar las plantillas de despliegue.', N'comp-cloud', N'rol-infraestructura', N'4 h/semana', N'accepted', NULL, '2026-09-13 15:00:00.000', '2026-09-12 15:00:00.000', '2026-09-13 15:00:00.000'),
    (3, 1, 3, N'Me gustaría coordinar los sprints y la asignación de mentores.', N'comp-gestion-agil', N'rol-coordinacion', N'3 h/semana', N'pending', NULL, NULL, '2026-09-16 15:00:00.000', '2026-09-16 15:00:00.000'),
    (4, 2, 1, N'Puedo construir el tablero web con React.', N'comp-desarrollo-web', N'rol-frontend', N'5 h/semana', N'accepted', NULL, '2026-09-11 15:00:00.000', '2026-09-10 16:00:00.000', '2026-09-11 15:00:00.000'),
    (5, 6, 3, N'Quisiera coordinar el uso del laboratorio entre los cursos.', N'comp-gestion-agil', N'rol-coordinacion', N'3 h/semana', N'rejected', N'Por ahora ya cubrimos la coordinación.', '2026-09-15 15:00:00.000', '2026-09-14 15:00:00.000', '2026-09-15 15:00:00.000');
SET IDENTITY_INSERT Solicitudes OFF;

SET IDENTITY_INSERT Proyectos ON;
INSERT INTO Proyectos (Id, IniciativaId, Nombre, Objetivo, Descripcion, FechaInicio, FechaFinEstimada, RepositorioUrl, Estado,
    CreadoEn, ActualizadoEn) VALUES
    (1, 2, N'Monitoreo de la red de los laboratorios', N'Detectar caídas y saturación de la red de los laboratorios en menos de 5 minutos.', N'Agentes ligeros en cada laboratorio, tablero web en tiempo real y alertas por correo cuando un enlace se satura o se cae.', '2026-09-20', '2026-12-15', N'https://github.com/twbs/bootstrap', N'in_progress', '2026-09-20 15:00:00.000', '2026-09-20 15:00:00.000');
SET IDENTITY_INSERT Proyectos OFF;
GO

-- ── Nivel 5 ─────────────────────────────────────────────
INSERT INTO ProyectoTecnologias (ProyectoId, Tecnologia) VALUES
    (1, N'Node.js'),
    (1, N'Prometheus'),
    (1, N'Grafana');
GO

-- Verificación rápida (Paso 6 del plan de migración): filas esperadas
SELECT 'Usuarios' AS Tabla, COUNT(*) AS Filas FROM Usuarios UNION ALL
SELECT 'Categorias', COUNT(*) FROM Categorias UNION ALL
SELECT 'Competencias', COUNT(*) FROM Competencias UNION ALL
SELECT 'Roles', COUNT(*) FROM Roles UNION ALL
SELECT 'UsuarioCompetencias', COUNT(*) FROM UsuarioCompetencias UNION ALL
SELECT 'UsuarioIntereses', COUNT(*) FROM UsuarioIntereses UNION ALL
SELECT 'Iniciativas', COUNT(*) FROM Iniciativas UNION ALL
SELECT 'IniciativaCompetencias', COUNT(*) FROM IniciativaCompetencias UNION ALL
SELECT 'IniciativaEtiquetas', COUNT(*) FROM IniciativaEtiquetas UNION ALL
SELECT 'IniciativaMiembros', COUNT(*) FROM IniciativaMiembros UNION ALL
SELECT 'Solicitudes', COUNT(*) FROM Solicitudes UNION ALL
SELECT 'Proyectos', COUNT(*) FROM Proyectos UNION ALL
SELECT 'ProyectoTecnologias', COUNT(*) FROM ProyectoTecnologias;
-- Esperado: 4 · 8 · 8 · 8 · 9 · 7 · 8 · 18 · 17 · 5 · 5 · 1 · 3
GO