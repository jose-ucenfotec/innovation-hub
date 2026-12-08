# servidor-net · Innovation Hub en ASP.NET Core + Entity Framework Core + SQL Server

El mismo contrato del Avance 2 (`docs/api-contract.md`), ahora en C#. El cliente React no cambia: solo su `VITE_API_URL`.
Funciona igual en **Windows** (SQL Server instalado de forma nativa) y en **Mac** (SQL Server en Docker). El código es el mismo; solo cambian la forma de levantar SQL Server y la cadena de conexión.

## Requisitos

| | Windows | Mac |
|---|---|---|
| .NET | SDK 10 (`dotnet --version` → 10.x) | SDK 10 |
| SQL Server | **SQL Server 2022 Express o Developer** instalado, o **LocalDB** (viene con Visual Studio) | **Docker Desktop** con la imagen `mcr.microsoft.com/mssql/server:2022-latest` |
| Herramienta para los scripts | VS Code con la extensión *SQL Server (mssql)*, como en los laboratorios, SSMS o `sqlcmd` | VS Code con la extensión *SQL Server (mssql)*, como en los laboratorios, o `sqlcmd` dentro del contenedor |
| Pruebas | Extensión **REST Client** de VS Code (archivos `.http`) | La misma |

## 1. Levantar SQL Server

**Windows (nativo).**

**Mac (Docker).**

## 2. Crear la base desde cero

Ejecuta los tres scripts de `sql/` **en orden**:

| Script | Qué hace |
|---|---|
| `00-borrar.sql` | Borra la base `InnovationHub` si existe |
| `01-crear.sql` | Crea la base y sus 14 tablas, por niveles, con PK, FK, CHECK, UNIQUE e índice filtrado |
| `02-datos.sql` | Carga los datos de prueba. Contraseña de todos: `Prueba123!` |

**Windows**, desde la carpeta `servidor-net`, con usuario de Windows:

```powershell
foreach ($f in '00-borrar', '01-crear', '02-datos') { sqlcmd -S localhost\SQLEXPRESS -E -f 65001 -i "sql\$f.sql" }
```

**Mac**, copiando los scripts al contenedor:

```bash
for f in 00-borrar 01-crear 02-datos; do docker cp sql/$f.sql sqlserver:/tmp/; docker exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P '<tu contraseña>' -f 65001 -i /tmp/$f.sql; done
```

En VS Code (extensión *SQL Server (mssql)*) o SSMS, abre cada archivo y ejecútalo, en el mismo orden. El último `SELECT` de `02-datos.sql` debe mostrar **4 · 8 · 8 · 8 · 9 · 7 · 8 · 18 · 17 · 5 · 5 · 1 · 3** filas.

## 3. Los secretos van en User Secrets

La cadena de conexión y la clave del token **no están en ningún archivo del repositorio**. Desde la carpeta `servidor-net`:

**Windows** (SQL Server Express con usuario de Windows):

```powershell
dotnet user-secrets set "ConnectionStrings:InnovationHub" "Server=localhost\SQLEXPRESS;Database=InnovationHub;Trusted_Connection=True;TrustServerCertificate=True"
```

**Mac** (Docker, usuario `sa`):

```bash
dotnet user-secrets set 'ConnectionStrings:InnovationHub' 'Server=localhost,1433;Database=InnovationHub;User Id=sa;Password=<tu contraseña>;TrustServerCertificate=True'
```

**La clave del token**, en los dos sistemas: una clave de al menos 32 caracteres. 

```bash
dotnet user-secrets set "Jwt:Clave" "<una clave de al menos 32 caracteres>"
```

`dotnet user-secrets list` muestra lo guardado. Los secretos viven fuera del proyecto:
- **Windows:** `%APPDATA%\Microsoft\UserSecrets\innovation-hub-api\`
- **Mac:** `~/.microsoft/usersecrets/innovation-hub-api/`

## 4. Ejecutar

```bash
dotnet run
```

Debe decir `Now listening on: http://localhost:5080`. Para probar sin el cliente, abre `catalogos.http`, `auth.http`, `iniciativas.http` o `solicitudes.http` en VS Code y pulsa *Send Request* en cada petición, en orden. Antes de repetir las pruebas, vuelve a ejecutar `00`, `01` y `02` para partir de los datos de prueba.

## 5. El cliente React contra este servidor

En `cliente/.env`, cambia solo la dirección del API:

```
VITE_API_URL=http://localhost:5080/api
```

Si `npm run dev` ya estaba corriendo, deténlo y vuelve a ejecutarlo, porque Vite lee el `.env` solo al arrancar. Abre `http://localhost:5173` e inicia sesión con `rafael.montero@ucenfotec.ac.cr` / `Prueba123!`.

## Problemas comunes

| Síntoma | Causa y solución |
|---|---|
| `Falta ConnectionStrings:InnovationHub en User Secrets` | No se guardó la cadena, o se ejecutó fuera de *Development*. Revisa `dotnet user-secrets list` y usa `dotnet run` (el perfil ya pone *Development*) |
| `A network-related or instance-specific error` | SQL Server no está corriendo o el nombre del servidor está mal. En Windows, revisa el servicio y `localhost\SQLEXPRESS`. En Mac, `docker start sqlserver` |
| `CREATE INDEX failed … QUOTED_IDENTIFIER` | El script ya trae `SET QUOTED_IDENTIFIER ON`. Si copiaste solo una parte, ejecuta el archivo completo |
| Las tildes aparecen como `Ã©` en la base | Falta `-f 65001` en `sqlcmd`. Ejecuta `00` y luego `01` y `02` otra vez |
| El navegador dice *blocked by CORS policy* | El cliente no corre en `http://localhost:5173`. Cambia `OrigenCliente` en `appsettings.json` |
| Todo responde 401 después de recargar la base | El token del navegador es de antes y ese usuario ya no coincide. Cierra sesión o borra el `sessionStorage` y vuelve a entrar |