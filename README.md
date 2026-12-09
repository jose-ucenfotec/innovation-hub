# Innovation Hub

Proyecto del curso SOFT-12 — Programación web avanzada · Universidad CENFOTEC

**Estudiante:** Jose Ricardo Barrantes Sáenz · **Sección:** SCV2 · **Periodo:** III cuatrimestre 2026
**Docente:** Álvaro Cordero Peña

## Descripción

Aplicación web para publicar ideas, necesidades y retos, declarar las competencias que cada iniciativa
requiere, solicitar participación, conformar equipos interdisciplinarios y convertir iniciativas en
proyectos con su repositorio de GitHub.

| Avance | Tecnología | Carpeta |
|---|---|---|
| 1 — Prototipo | HTML, Sass + Bootstrap, JavaScript, JSON | `avance1/` |
| 2 — Cliente-servidor | React (Vite) + Node.js/Express + MongoDB | `cliente/`, `servidor-js/` |
| 3 — Diseño relacional (Tarea 3) | SQL Server (diseño para EF Core) | `docs/` |
| 4 — Entrega final | React (sin cambios) + ASP.NET Core + Entity Framework Core + SQL Server | `servidor-net/` |

## Arquitectura

```
                         ┌─▶  servidor-js/  (Express)       ──Mongoose──────▶  MongoDB      (Avance 2)
cliente/ (React + Vite) ─┤      HTTP/JSON, el mismo contrato (docs/api-contract.md)
                         └─▶  servidor-net/ (ASP.NET Core)  ──EF Core──────▶  SQL Server   (entrega final)
                         ──HTTPS──▶  API pública de GitHub (desde el cliente, como en el Avance 2)
```

El cliente elige el servidor solo con `VITE_API_URL`: `http://localhost:3000/api` para Express o `http://localhost:5080/api` para .NET.

El cliente nunca accede a la base de datos. Toda regla de negocio, permiso y validación definitiva
ocurre en el servidor.

## Estructura

```
innovation-hub/
├── docs/            api-contract.md · seguridad.md · modelo-datos.md · respuestas.md · consultas.sql · rutas.md · investigacion-efcore.md
├── avance1/         prototipo del Avance 1 (sin cambios)
├── cliente/         src/api · components · context · features · hooks · styles · utils
├── servidor-js/     Express + MongoDB (Avance 2, se conserva): src/config · controllers · db · middleware · models · repositories · routes · seed · services · utils · validators
├── servidor-net/    ASP.NET Core + EF Core (entrega final): Program.cs · Controllers · Modelos · Datos · Dtos · Servicios · sql · *.http
└── pruebas/         colección y entorno de Postman + generador
```

## Requisitos (Windows)

- Node.js 20.6 o superior (los scripts cargan el `.env` con `--env-file`).
- MongoDB: Community Server 8 instalado como servicio (con mongosh) **o** un clúster gratuito de MongoDB Atlas.
- Git.

## Arrancar servidor Express (Avance 2)

Para la entrega final, ver más abajo **«Entrega final: el servidor .NET»**.

### 1. Base de datos

Verificar que el servicio esté activo:

```powershell
Get-Service MongoDB
mongosh "mongodb://127.0.0.1:27017" --eval "db.runCommand({ ping: 1 })"
```

Si está detenido: `Start-Service MongoDB` (PowerShell como administrador).

**Con MongoDB Atlas:** crear un usuario de base de datos, agregar tu IP en *Network Access* y copiar
la cadena de *Connect → Drivers*. En `servidor-js/.env` va con el nombre de la base antes del `?`:

```
MONGODB_URI=mongodb+srv://<usuario>:<contraseña>@<cluster>.mongodb.net/innovation_hub?retryWrites=true&w=majority
```

### 2. Servidor

```powershell
cd servidor-js
npm install
Copy-Item .env.example .env
```

Editar `servidor-js/.env`:

| Variable | Valor |
|---|---|
| `PORT` | `3000` |
| `NODE_ENV` | `development` |
| `MONGODB_URI` | `mongodb://127.0.0.1:27017/innovation_hub` o la cadena de Atlas |
| `CLIENT_ORIGIN` | `http://localhost:5173` |
| `JWT_SECRET` | cadena aleatoria: `node -e "console.log(require('crypto').randomBytes(48).toString('hex'))"` |
| `JWT_EXPIRES_IN` | `2h` |
| `BCRYPT_ROUNDS` | `12` |

```powershell
npm run seed     # borra y carga los datos de prueba
npm run dev      # http://localhost:3000/api
```

### 3. Cliente

En otra terminal:

```powershell
cd cliente
npm install
Copy-Item .env.example .env   # VITE_API_URL y VITE_GITHUB_API_URL
npm run dev                   # http://localhost:5173
```

### Usuarios de prueba

Contraseña de todos: `Prueba123!` (definida en `servidor-js/src/seed/seed.js` y en `servidor-net/sql/02-datos.sql`).

| Usuario | Correo | Para probar |
|---|---|---|
| Leonardo Brenes | leonardo.brenes@ucenfotec.ac.cr | propietario con equipo; miembro de una privada |
| Donatello Quirós | donatello.quiros@ucenfotec.ac.cr | propietario que recibe solicitudes |
| Rafael Montero | rafael.montero@ucenfotec.ac.cr | solicitante; propietario de una privada |
| Miguel Solano | miguel.solano@ucenfotec.ac.cr | propietario de una restringida |

### 4. Pruebas de la API

Con el servidor en marcha:

```powershell
cd servidor-js
npm run test:api   # recarga el seed y ejecuta la colección con Newman
```

Para abrirla en Postman: Import → `pruebas/innovation-hub.postman_collection.json` y
`pruebas/innovation-hub.postman_environment.json`. Si se modifica, regenerarla con
`node pruebas/generar-coleccion.mjs`.

### Avance 1

Abrir la raíz del repositorio en VS Code → clic derecho sobre `avance1/index.html` →
**Open with Live Server** → `http://127.0.0.1:5500/avance1/index.html`.
Para recompilar sus estilos: `npm install` y `npm run css` en la raíz.

## Entrega final: el servidor .NET

El servidor de JavaScript se migró **en parte** a ASP.NET Core con Entity Framework Core sobre SQL Server. El contrato de la API no cambia, y el cliente React del Avance 2 se usa **sin modificar su código**: solo se cambia `VITE_API_URL`.

### Qué se migró

| Parte | Rutas | Reglas de negocio |
|---|---|---|
| **Inicio de sesión** | `POST /auth/register`, `POST /auth/login`, `POST /auth/logout`, `GET /auth/me` | RN-01 (correo único) y RN-03. La contraseña se guarda con el hash de `PasswordHasher`. El token es un JWT con `sub` y `jti`, y el logout lo revoca |
| **CRUD categoría A: Iniciativas** | `GET /initiatives` (filtros, orden y paginación en la base), `GET /initiatives/{id}`, `POST`, `PUT`, `DELETE /initiatives/{id}`, `POST /initiatives/{id}/archive`, y el equipo: `GET /initiatives/{id}/members`, `DELETE /initiatives/{id}/members/{userId}` | RN-02, RN-04 a RN-09, RN-16 y RN-20 (visibilidad: `full`, `summary`, 401 y 404) |
| **CRUD categoría B: Solicitudes de participación** | `POST /initiatives/{id}/requests`, `GET /requests/mine`, `GET /requests/received`, `GET /requests/{id}`, `PUT /requests/{id}`, `POST /requests/{id}/cancel`, `POST /requests/{id}/decision` | RN-10 a RN-15. Aceptar es una transacción que incorpora al equipo (RN-14). «Eliminar» es cancelar: la solicitud se conserva (RN-13) |
| **GET que usan esas pantallas** | `GET /categories`, `GET /skills`, `GET /roles` | — |

**Nivel de autorización: completo.**
- Las rutas protegidas responden **401** sin un token válido.
- Solo el propietario modifica, elimina, archiva o decide; si no, **403**.
- Cada usuario ve solo lo que le corresponde según la visibilidad: las privadas ajenas dan **404** y las institucionales sin sesión, **401**.

**No se migró** (reto final): Proyectos (convertir, listar y detalle), Personas (`GET /users`), Perfil (`GET /users/{id}`, `PUT /users/me`) y la integración con GitHub, que sigue en el cliente. Contra el servidor .NET esas pantallas responden 404 `NOT_FOUND`. La tabla `Proyectos` sí existe y tiene datos, porque la iniciativa la necesita para `projectId` y para RN-09 y RN-19.

**Cambios en el cliente:** ninguno. Solo `cliente/.env` apunta al nuevo servidor.

### Requisitos

| | Windows (nativo) | Mac |
|---|---|---|
| .NET | SDK 10 | SDK 10 |
| SQL Server | SQL Server 2022 Express o Developer instalado, o LocalDB | Docker Desktop con `mcr.microsoft.com/mssql/server:2022-latest` |
| Scripts | VS Code con la extensión *SQL Server (mssql)*, como en los laboratorios, SSMS o `sqlcmd` | VS Code (*SQL Server (mssql)*) o `sqlcmd` en el contenedor |
| Pruebas | Extensión REST Client de VS Code | La misma |

### 1. Crear la base desde cero

Los scripts están en `servidor-net/sql/` y se ejecutan **en orden**:
1. `00-borrar.sql` borra la base `InnovationHub` si existe.
2. `01-crear.sql` crea las 14 tablas, con PK, FK, CHECK, UNIQUE y el índice filtrado.
3. `02-datos.sql` carga los datos de prueba (contraseña de todos: `Prueba123!`).

**Windows**, desde `servidor-net`, con tu usuario de Windows:

```powershell
foreach ($f in '00-borrar', '01-crear', '02-datos') { sqlcmd -S localhost\SQLEXPRESS -E -C -f 65001 -i "sql\$f.sql" }
```

**Mac**: primero se levanta SQL Server en Docker, una sola vez. Las veces siguientes basta con `docker start sqlserver`.

```bash
docker run -d --name sqlserver --platform linux/amd64 -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=<una contraseña fuerte>' -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

Después, desde `servidor-net`:

```bash
for f in 00-borrar 01-crear 02-datos; do docker cp sql/$f.sql sqlserver:/tmp/; docker exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P '<tu contraseña>' -f 65001 -i /tmp/$f.sql; done
```

El último `SELECT` de `02-datos.sql` debe mostrar **4 · 8 · 8 · 8 · 9 · 7 · 8 · 18 · 17 · 5 · 5 · 1 · 3** filas.

### 2. Configurar los secretos con User Secrets

La cadena de conexión y la clave del token **no están en el repositorio**. Desde `servidor-net`:

```powershell
# Windows (SQL Server Express con tu usuario de Windows)
dotnet user-secrets set "ConnectionStrings:InnovationHub" "Server=localhost\SQLEXPRESS;Database=InnovationHub;Trusted_Connection=True;TrustServerCertificate=True"
```

```bash
# Mac (Docker)
dotnet user-secrets set 'ConnectionStrings:InnovationHub' 'Server=localhost,1433;Database=InnovationHub;User Id=sa;Password=<tu contraseña>;TrustServerCertificate=True'
```

```bash
# Los dos: la clave del token, de al menos 32 caracteres
dotnet user-secrets set "Jwt:Clave" "<una clave de al menos 32 caracteres>"
```

### 3. Ejecutar el servidor .NET

```bash
cd servidor-net
dotnet run        # http://localhost:5080/api
```

Para probar sin el cliente, abre `catalogos.http`, `auth.http`, `iniciativas.http` y `solicitudes.http` con REST Client y envía las peticiones en orden. Antes de repetir las pruebas, vuelve a ejecutar los tres scripts.

### 4. Ejecutar el cliente contra .NET

En `cliente/.env`, cambia solo la dirección:

```
VITE_API_URL=http://localhost:5080/api
```

```bash
cd cliente
npm run dev       # http://localhost:5173
```

Si ya estaba corriendo, reinícialo: Vite lee el `.env` solo al arrancar. Para volver a Express, pon `http://localhost:3000/api`.

Más detalle, y una tabla de problemas comunes: [`servidor-net/README.md`](servidor-net/README.md).

## Documentación

- [Contrato de la API](docs/api-contract.md) — congelado desde la etiqueta `entrega-2`.
- [Seguridad](docs/seguridad.md) — medidas y autorización por punto de acceso.
- [Respuestas de la entrega final](docs/respuestas.md) — arquitectura, Entity Framework, DTO, records y la comparación de los dos servidores, con extractos del código.

### Diseño de la base de datos para la entrega final (Tarea 3)

El modelo de MongoDB del Avance 2 se diseñó en tablas de SQL Server (etiqueta `tarea-3`) y quedó implementado en la entrega final en `servidor-net/` (etiqueta `entrega-3`).

| Documento | Qué contiene |
|---|---|
| [Modelo de datos](docs/modelo-datos.md) | **Diagrama** entidad-relación en Mermaid con las 14 tablas y sus llaves, cómo se resuelve cada relación y la tabla «Del documento a la tabla». **Tablas**: columnas, tipos, obligatoriedad, llaves, reglas UNIQUE y CHECK, y qué pasa al borrar. **Plan de migración** de MongoDB a SQL Server en 6 pasos, con los datos de prueba. Al final, el modelo MongoDB anterior para comparar |
| [Consultas SQL](docs/consultas.sql) | Consultas escritas a mano y comentadas, con su resultado esperado: JOIN 1 a muchos, JOIN muchos a muchos, GROUP BY, UPDATE y DELETE con WHERE, e INSERT que la base rechaza |
| [Rutas de lectura](docs/rutas.md) | Diseño de `GET /api/initiatives/{id}` y `GET /api/initiatives?category=…`: tablas que leen, consulta SQL y JSON de respuesta con el formato del contrato |
| [Investigación sobre EF Core](docs/investigacion-efcore.md) | `Select` frente a `Include` y `AsNoTracking`, tabla intermedia frente a entidad intermedia, y paginación con `Skip`/`Take`, con fuentes de la documentación oficial |

## Decisiones de diseño del Avance 2

1. **Conversión primero.** El Avance 1 se migró a React contra un servidor simulado con el mismo
   contrato; luego se reemplazó por Express cambiando una variable, sin rehacer pantallas.
2. **Capas en el servidor.** Rutas → controladores → servicios → repositorios. Las reglas de negocio
   son funciones puras en `services/reglas.js`.
3. **Contrato pensado para .NET.** Recursos en inglés, enums en minúscula, ids opacos, errores con
   formato único, acciones de estado como subrecursos `POST`.
4. **Visibilidad en el servidor.** Las restringidas ajenas salen con proyección `summary`; las privadas
   ajenas responden 404.
5. **Equipo embebido, solicitudes referenciadas.** Ver `docs/modelo-datos.md`.
6. **JWT con revocación.** Cerrar sesión invalida el token aunque no haya vencido.
7. **Correcciones del Avance 1.** RN-03 estricta, visibilidad sin valor por defecto, contadores en todos
   los campos con límite, errores que se limpian al corregir, etiquetas y competencias como chips,
   eliminar desde la lista, competencias de la solicitud en intersección y roles de catálogo.
8. **Patrones de las prácticas de clase.** La validación del servidor está escrita a mano: cada función
   devuelve un mensaje por campo y copia solo los campos permitidos. El `.env` se carga con `--env-file`.

## Resumen de commits

<!-- INICIO TABLA COMMITS -->
| # | Fecha | Hash | Mensaje | Sección del sistema | Cambio principal |
|---|-------|------|---------|---------------------|------------------|
| 1 | 2026-09-14 | 9726a0b | Crear estructura del avance 1 y documentacion inicial | Documentación | Estructura inicial del proyecto y README base |
| 2 | 2026-09-14 | f9593e9 | Automatizar la tabla de commits del README | Documentación | Script para generar automáticamente la tabla de commits |
| 3 | 2026-09-14 | f75aa83 | Marcar los scripts como ejecutables | Scripts | Permisos de ejecución en los scripts del repositorio |
| 4 | 2026-09-14 | 4ed592b | Actualizar tabla de commits | Documentación | Sincronizar tabla de commits con el historial actual |
| 5 | 2026-09-15 | 4526bff | Creacion de HTML base semantico y la seccion catalogo de manera estructurada | HTML / Catálogo | Estructura semántica base y sección catálogo |
| 6 | 2026-09-18 | 308f2ee | Modificar index.html con base en uso de bootstrap | HTML / Index | Adaptar index.html a clases de Bootstrap |
| 7 | 2026-09-24 | e045ca8 | Creacion de JSON para los key-value pair de esta primer entrega, con base en las necesidades de la pagina. Ajustes en index para reflejar el JS que los llamara | Datos / JSON | Archivos JSON de datos y ajustes en index para consumirlos vía JS |
| 8 | 2026-09-24 | 0a6e481 | Creacion de esqueleto para pagina catalogo. Con base en los JS mapeados necesarios de momento | Catálogo | Esqueleto HTML de la página catálogo |
| 9 | 2026-09-24 | 9cea2c6 | Creacion de esqueleto para pagina detalle. Con base en los JS mapeados necesarios de momento | Detalle | Esqueleto HTML de la página detalle |
| 10 | 2026-09-24 | dad34ec | Creacion de esqueleto para pagina formulario. Con base en los JS mapeados necesarios de momento | Formulario | Esqueleto HTML de la página formulario |
| 11 | 2026-09-25 | c944b09 | Creacion de navbar compartido | Navbar | Navbar reutilizable entre páginas |
| 12 | 2026-09-25 | 7bfb074 | Creacion de JS para carga de datos quemados en los JSON | JS / Datos | Carga de datos de prueba (hardcoded) desde JSON |
| 13 | 2026-09-25 | 7c8b13b | Creacion de JS para reglas de negocio en visibilidad | JS / Reglas de negocio | Lógica de visibilidad condicional de elementos |
| 14 | 2026-09-25 | c2357a1 | Creacion de JS para formulario, con validacion de campos | JS / Formulario | Validación de campos del formulario |
| 15 | 2026-09-25 | 65151dd | Creacion de JS para validacion | JS / Validación | Funciones de validación general |
| 16 | 2026-09-25 | 947a13d | Creacion de pagina base en HTML semantico para solicitud | Solicitud | Estructura semántica base de la página solicitud |
| 17 | 2026-09-25 | 3be9179 | Creacion de JS para perfil de usuario | JS / Perfil | Lógica JS para la página de perfil de usuario |
| 18 | 2026-09-26 | d52bd44 | Creacion de JS para solicitud | JS / Solicitud | Lógica JS para la página de solicitud |
| 19 | 2026-09-26 | 7004692 | Creacion de pagina HTML semantico para perfil y JS de catalogo | Perfil / Catálogo | HTML de perfil y JS del catálogo |
| 20 | 2026-09-26 | 1a2bcd7 | Agregar CDN de bootstrap a las paginas, para luego empatar y cambiar en CSS | Estilos | Inclusión del CDN de Bootstrap en todas las páginas |
| 21 | 2026-09-26 | 1d41874 | Creacion de JS para manejar reglas de negocio | JS / Reglas de negocio | Ampliación de la lógica de reglas de negocio |
| 22 | 2026-09-26 | 2b398fd | Editar el gitignore, para remover la compilacion de Sass | Configuración | Excluir archivos compilados de Sass del control de versiones |
| 23 | 2026-09-26 | dffd008 | Creaciones de paginas SCSS, usando bootstrap como base. Para compilar el CSS | Estilos / SCSS | Archivos SCSS base sobre Bootstrap para compilar el CSS |
| 24 | 2026-09-26 | 6db0da3 | Correciones en elementos y clases de Index.html, para matchear bootstrap | HTML / Index | Ajuste de elementos y clases para alinear con Bootstrap |
| 25 | 2026-09-26 | 4cd4ff6 | Cambio Sass y Bootstrap como dependencias, con nodejs | Configuración | Sass y Bootstrap gestionados como dependencias de npm |
| 26 | 2026-09-26 | e594c6b | CSS compilado con npm run css -- ls -la avance1/css/main.css | Estilos | Compilación del CSS final (main.css) desde SCSS |
| 27 | 2026-09-26 | fe01469 | Imagenes para el header y acorde a la identidad del hub | Imágenes / Header | Imágenes de header acorde a la identidad visual del hub |
| 28 | 2026-09-26 | 7e48e6a | Ajustes en HTML semantico para matchear botones/icones de Bootstrap y CSS compilado | HTML | Ajuste de botones e íconos para coincidir con Bootstrap y CSS compilado |
| 29 | 2026-09-26 | f060ab1 | Ajustes en archivos de JS acorde a las clases de Bootstrap y correciones en bugs de carga | JS | Ajustes de JS a clases de Bootstrap y corrección de bugs de carga |
| 30 | 2026-09-26 | 06e3d05 | Ajustes en datos JSON, para terminar con categorias con iconos | Datos / JSON | Categorías con íconos agregados en los datos JSON |
| 31 | 2026-09-26 | 7bda382 | Creacion de sesion.js para arreglar bug de visualizacion, al no existir una sesion en este Avance | JS / Sesión | sesion.js para manejar ausencia de sesión activa en este avance |
| 32 | 2026-09-26 | 3f53f5b | Ajustes en mensaje de error al cargar datos. Mejora de UX | JS / UX | Mensaje de error mejorado al fallar la carga de datos |
| 33 | 2026-09-26 | 7563611 | Agregar imagenes genai para landing page. Mejora visual | Imágenes / Landing | Imágenes generadas con IA para la landing page |
| 34 | 2026-09-27 | 575d11a | Ajustes en readme | Documentación | Ajustes en el README |
| 35 | 2026-09-27 | 0714c8c | Ajustes en readme | Documentación | Ajustes en el README |
| 36 | 2026-09-27 | 6be2a8e | Ajustes en readme | Documentación | Ajustes en el README |
| 37 | 2026-09-27 | f6127af | Ajustes en readme | Documentación | Ajustes en el README |
| 38 | 2026-09-27 | ab02b3b | Ajustes en readme y bug en el script de bash | Documentación | Ajustes en el README y corrección de bug en el script de bash |
| 39 | 2026-09-27 | 544c9e2 | Ajustes en readme y bug en el script de bash | General | Ajustes en readme y bug en el script de bash |
| 40 | 2026-09-27 | 7c0ab47 | Dejar de trackear herramientas/ y ajuste en readme segun consigna | General | Dejar de trackear herramientas/ y ajuste en readme segun consigna |
| 41 | 2026-10-26 | e437e75 | Crear el cliente React con Vite y dependencias | Cliente | Proyecto Vite con React Router, Bootstrap y Sass |
| 42 | 2026-10-26 | 685f5bc | Trasladar los estilos Sass y las imágenes del Avance 1 al cliente | Estilos | Mismo diseño compilado por Vite |
| 43 | 2026-10-26 | 70c9d9c | Agregar layout, navbar, pie y manejo de rutas inexistentes | General | Agregar layout, navbar, pie y manejo de rutas inexistentes |
| 44 | 2026-10-27 | 96e5633 | Mover la portada del Avance 1 a componentes React | General | Mover la portada del Avance 1 a componentes React |
| 45 | 2026-10-28 | 88faa2b | Traducir los datos del Avance 1 al formato del contrato del API | Datos | JSON con enums en inglés, equipo embebido y catálogo de roles, como mockup antes de BD |
| 46 | 2026-10-28 | 7ba54ab | Agregar reglas de negocio y servidor simulado con las rutas del contrato. Luego migrarlas a BD. | Cliente | Simulado temporal con visibilidad, solicitudes y proyectos |
| 47 | 2026-11-02 | 88fad42 | Agregar la capa de API y consulta | General | Agregar la capa de API y consulta |
| 48 | 2026-11-02 | 55a339e | Agregar componentes de estado, modal, badges, paginación y selector de sesión | Cliente | Componentes reutilizables con props y children |
| 49 | 2026-11-03 | 5b17281 | Agregar catálogo con filtros en la URL, orden y paginación | Catálogo | Filtros combinados resueltos por la API con estados de carga, error y vacío |
| 50 | 2026-11-03 | 2491dd4 | Agregar detalle completo y restringido, equipo y acciones del propietario | Detalle | RN-03 estricta y eliminación desde la lista |
| 51 | 2026-11-03 | 9e161f9 | Agregar formulario controlado para crear y editar iniciativas | Formulario | Visibilidad vacía, etiquetas como chips, confirmación al quitar y Cancelar como botón |
| 52 | 2026-11-03 | 6abc5f4 | Agregar mis solicitudes y solicitudes recibidas con filtros y resolución | Solicitudes | Modificar, cancelar, aceptar y rechazar con confirmación |
| 53 | 2026-11-03 | 9a483cd | Agregar proyectos, consumo de GitHub con manejo de errores y todas las rutas | Proyectos | Conversión del Avance 1 a React completa sobre el servidor simulado |
| 54 | 2026-11-03 | 061bfea | Documentar el modelo de datos con decisiones de embebido y referencia | Modelo de datos | Colecciones, índices, atomicidad y equivalencia en SQL |
| 55 | 2026-11-03 | 2058476 | Restaurar el layout de solicitudes con pestañas | Cliente | SolicitudesLayout con NavLink y Outlet para enviadas y recibidas |
| 56 | 2026-11-03 | b01861f | Crear el servidor Express con configuración, manejo central de errores y modelos | Servidor | Esquemas Mongoose con índices y formato de error del contrato |
| 57 | 2026-11-03 | 5cbeb06 | Agregar seed con los datos del Avance 1, catálogos y arranque del servidor | Servidor | Datos de prueba deterministas y CORS explícito |
| 58 | 2026-11-03 | 6ec68bd | Implementar iniciativas y equipo en el servidor con visibilidad y propiedad | Servidor | Filtros, orden y paginación en MongoDB; RN-03, RN-06 a RN-09 |
| 59 | 2026-11-04 | 8e485e2 | Implementar solicitudes, decisión con incorporación al equipo y proyectos | Servidor | RN-10 a RN-18 verificadas en el servidor con actualizaciones condicionales |
| 60 | 2026-11-04 | 52fe144 | Agregar colección Postman generada con casos por recurso | Pruebas | Correcto, inválido, inexistente y no autorizado; ejecución con Newman |
| 61 | 2026-11-04 | 611360b | Agregar login, registro, edición de perfil y búsqueda de personas en el cliente | Cliente | Sesión con token Bearer, rutas protegidas y gestión de competencias |
| 62 | 2026-11-05 | 91cb6d6 | Generar la colección de pruebas solo con autenticación JWT | Pruebas | Se elimina el modo de desarrollo X-Dev-User del generador |
| 63 | 2026-11-06 | 06bcc32 | Corregir README y verificar el build de producción | Cliente | Revisión de estados de interfaz, teclado y tamaños de pantalla |
| 64 | 2026-11-08 | 0587de3 | Validar las entradas | Servidor | Validadores con funciones que devuelven errores por campo y datos copiados campo por campo, como en las prácticas |
| 65 | 2026-11-08 | c17c8b2 | Actualizar el README | Documentación | README del Avance 2 completo |
| 66 | 2026-11-08 | 849c081 | Corregir documentación y estructura | Documentación | Readme y package.json de avance1 |
| 67 | 2026-11-08 | 83246ca | Actualizar los datos de prueba | Datos | Seed y colección con información de prueba |
| 68 | 2026-11-08 | f149b10 | Actualizar los datos de prueba | Datos | Seed y colección con información de prueba |
| 69 | 2026-11-08 | e0a82a2 | Actualizar los datos de prueba | Datos | Seed y colección con información de prueba |
| 70 | 2026-11-08 | 6aa645b | Actualizar los datos de prueba | Datos | Seed y colección con información de prueba |
| 71 | 2026-11-08 | 24e3fcf | "Actualizar los datos de prueba" --trailer "Seccion: Datos" --trailer "Cambio: Seed y colección con información de prueba" | General | "Actualizar los datos de prueba" --trailer "Seccion: Datos" --trailer "Cambio: Seed y colección con información de prueba" |
| 72 | 2026-11-08 | aefe0d4 | Actualizar el README | Documentación | README del Avance 2 completo |
| 73 | 2026-11-22 | 9bb5ec5 | Diseñar el modelo relacional con diagrama en mermaid, tablas y plan de migración | Modelo de datos en docs | Diagrama ER en Mermaid, 14 tablas con llaves y reglas, plan de migración en 6 pasos con datos de prueba. Ajustes en Readme |
| 74 | 2026-12-07 | c1f98c3 | Renombrar el servidor Express a servidor-js | Estructura | La consigna pide servidor-js y servidor-net en el mismo repositorio |
| 75 | 2026-12-07 | ecd5ae0 | Crear el proyecto servidor-net con su configuración | servidor-net | ASP.NET Core 10 con EF Core SqlServer y JwtBearer, puerto 5080 y User Secrets |
| 76 | 2026-12-07 | 982b08e | Agregar los scripts SQL de la base y los datos de prueba | Base de datos | 14 tablas con PK, FK, CHECK, UNIQUE e índice filtrado; datos de prueba |
| 77 | 2026-12-07 | 2c9b1d0 | Agregar las entidades del modelo | Entity Framework | Una entidad por tabla con sus navegaciones; IniciativaCompetencias como skip navigation |
| 78 | 2026-12-07 | 0b5662c | Agregar el DbContext con las relaciones de la base | Entity Framework | Un DbSet por tabla, llaves compuestas, ON DELETE igual al script y fechas leídas en UTC |
| 79 | 2026-12-07 | b085645 | Conectar el servidor a la base y agregar los catálogos | Catálogos | Cadena en User Secrets, CORS para el cliente y GET /categories, /skills y /roles con Select a DTO |
| 80 | 2026-12-07 | 12ca2c4 | Agregar el formato de error del contrato y el JSON igual a Express | servidor-net | Errores con code, message y details; JSON inválido 400, ruta inexistente 404 y 500 sin trazas |
| 81 | 2026-12-07 | e1a792b | Agregar registro, login, logout y /auth/me con JWT | Autenticación | PasswordHasher, token con sub y jti, revocación en TokensRevocados y 401 con el formato del contrato |
| 82 | 2026-12-08 | 98e9dd8 | Agregar el resultado de los servicios y las reglas de negocio | servidor-net | TipoResultado traducido a códigos HTTP; reglas.js en C# (visibilidad, integrantes y orden de las reglas) |
| 83 | 2026-12-08 | 2fb08dd | Agregar el CRUD de iniciativas con visibilidad y propiedad | Iniciativas | Listar con filtros y Skip/Take en la base, detalle por nivel de acceso, crear, modificar, eliminar o archivar y equipo |
| 84 | 2026-12-08 | c6fe30b | Agregar el CRUD de solicitudes con la decisión en una transacción | Solicitudes | Crear con las reglas en orden, mine, received, modificar, cancelar y aceptar o rechazar (RN-10 a RN-15) |
| 85 | 2026-12-08 | 7f0d485 | Documentar cómo levantar servidor-net en Windows y en Mac | Documentación | SQL Server nativo o en Docker, scripts, User Secrets y el .env del cliente |
| 86 | 2026-12-09 | 423dfe9 | Agregar el documento de respuestas y documentar la entrega final | Documentación | Las 5 preguntas con extractos del código; README con la base, User Secrets, los dos CRUD y el nivel de autorización |

<!-- FIN TABLA COMMITS -->
