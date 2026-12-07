// Servicios/AuthServicio.cs · Registro, inicio y cierre de sesión.
// Antes: validators/auth.schemas.js + services/auth.service.js + repositories/tokens.repository.js
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using InnovationHubApi.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace InnovationHubApi.Servicios;

public class AuthServicio
{
    public static readonly List<string> TiposMiembro = new List<string> { "student", "teacher", "staff" };

    private static readonly PasswordHasher<Usuario> hasher = new PasswordHasher<Usuario>();
    // Si el correo no existe se compara igual contra un hash falso, para que la respuesta tarde lo mismo
    // y no revele qué correos están registrados (igual que HASH_FALSO en Express).
    private static readonly string HashFalso = hasher.HashPassword(new Usuario(), "no-existe-este-usuario");

    private InnovationHubContext contexto;
    private IConfiguration configuracion;
    private UsuarioServicio usuarios;

    public AuthServicio(InnovationHubContext contexto, IConfiguration configuracion, UsuarioServicio usuarios)
    {
        this.contexto = contexto;
        this.configuracion = configuracion;
        this.usuarios = usuarios;
    }

    // ── REGISTRAR ────────────────────────────────────────────
    // Un mensaje por campo, en el mismo orden que cuerpoRegistro de Express. Lista vacía = todo bien.
    public List<DetalleCampo> ValidarRegistro(RegistroDto datos)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        Validacion.Agregar(errores, "firstName", Validacion.RevisarLargo(datos.FirstName, 2, 60));
        Validacion.Agregar(errores, "lastName", Validacion.RevisarLargo(datos.LastName, 2, 60));
        Validacion.Agregar(errores, "career", Validacion.RevisarLargo(datos.Career, 2, 60));
        if (datos.SecondLastName != null)                     // opcional: si viene, la misma regla
        {
            Validacion.Agregar(errores, "secondLastName", Validacion.RevisarLargo(datos.SecondLastName, 2, 60));
        }
        Validacion.Agregar(errores, "email", Validacion.RevisarCorreo(datos.Email));

        string? mensajeClave = RevisarClave(datos.Password);
        Validacion.Agregar(errores, "password", mensajeClave);
        if (datos.ConfirmPassword == null)
        {
            Validacion.Agregar(errores, "confirmPassword", Validacion.Obligatorio);
        }
        else if (mensajeClave == null && datos.ConfirmPassword != datos.Password)
        {
            Validacion.Agregar(errores, "confirmPassword", "Las contraseñas no coinciden.");
        }

        if (datos.MemberType == null || !TiposMiembro.Contains(datos.MemberType))
        {
            Validacion.Agregar(errores, "memberType", Validacion.OpcionInvalida);
        }
        if (datos.AcceptTerms != true)
        {
            Validacion.Agregar(errores, "acceptTerms", "Debés aceptar los términos de uso.");
        }
        return errores;
    }

    private static string? RevisarClave(string? clave)
    {
        if (clave == null) return Validacion.Obligatorio;
        if (clave.Length < 8) return "Debe tener al menos 8 caracteres.";
        if (clave.Length > 72) return "No debe superar los 72 caracteres.";
        if (!Regex.IsMatch(clave, "[A-Za-zÁÉÍÓÚáéíóúÑñ]")) return "Debe incluir al menos una letra.";
        if (!Regex.IsMatch(clave, @"\d")) return "Debe incluir al menos un número.";
        return null;
    }

    public async Task<bool> CorreoUsadoAsync(string? correo)
    {
        string limpio = Validacion.LimpiarCorreo(correo);
        return await contexto.Usuarios.AnyAsync(u => u.Correo == limpio);
    }

    // Se llama solo después de ValidarRegistro sin errores. Devuelve el Id nuevo,
    // o null si otra petición registró el mismo correo en ese instante (el UNIQUE de la base lo impide).
    public async Task<int?> RegistrarAsync(RegistroDto datos)
    {
        DateTime ahora = DateTime.UtcNow;
        Usuario nuevo = new Usuario
        {
            Nombre = datos.FirstName!.Trim(),
            PrimerApellido = datos.LastName!.Trim(),
            SegundoApellido = Validacion.Limpiar(datos.SecondLastName),
            Correo = Validacion.LimpiarCorreo(datos.Email),
            TipoMiembro = datos.MemberType!,
            Carrera = datos.Career!.Trim(),
            Estado = "active",
            TerminosAceptadosEn = ahora,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };
        nuevo.ContrasenaHash = hasher.HashPassword(nuevo, datos.Password!);   // se guarda el hash, no la contraseña
        contexto.Usuarios.Add(nuevo);
        try
        {
            await contexto.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
        {
            return null;
        }
        return nuevo.Id;
    }

    // ── INICIAR SESIÓN ───────────────────────────────────────
    public List<DetalleCampo> ValidarLogin(LoginDto datos)
    {
        List<DetalleCampo> errores = new List<DetalleCampo>();
        Validacion.Agregar(errores, "email", Validacion.RevisarCorreo(datos.Email));
        if (string.IsNullOrEmpty(datos.Password))
        {
            Validacion.Agregar(errores, "password", Validacion.Obligatorio);
        }
        return errores;
    }

    // El token y el usuario, o null si el correo o la contraseña no coinciden (o la cuenta está inactiva)
    public async Task<SesionDto?> IniciarSesionAsync(LoginDto datos)
    {
        string correo = Validacion.LimpiarCorreo(datos.Email);
        Usuario? usuario = await contexto.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Correo == correo);

        PasswordVerificationResult resultado = hasher.VerifyHashedPassword(
            usuario ?? new Usuario(), usuario?.ContrasenaHash ?? HashFalso, datos.Password!);
        if (usuario == null || resultado == PasswordVerificationResult.Failed || usuario.Estado != "active")
        {
            return null;
        }

        DateTime vence = DateTime.UtcNow.AddHours(configuracion.GetValue("Jwt:HorasDeValidez", 2));
        string token = CrearToken(usuario, vence);
        UsuarioPropioDto perfil = (await usuarios.PerfilPropioAsync(usuario.Id))!;
        return new SesionDto(token, "Bearer", vence, perfil);
    }

    // Arma y firma el token: sub = quién es, jti = identificador único del token (para poder revocarlo)
    private string CrearToken(Usuario usuario, DateTime vence)
    {
        string clave = configuracion["Jwt:Clave"]!;                 // Program.cs ya revisó que exista
        SymmetricSecurityKey llave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave));
        SecurityTokenDescriptor descripcion = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new List<Claim>
            {
                new Claim("sub", usuario.Id.ToString()),
                new Claim("jti", Guid.NewGuid().ToString())
            }),
            Expires = vence,
            SigningCredentials = new SigningCredentials(llave, SecurityAlgorithms.HmacSha256)
        };
        return new JsonWebTokenHandler().CreateToken(descripcion);
    }

    // ── CERRAR SESIÓN ────────────────────────────────────────
    // Guarda el jti en TokensRevocados: desde ese momento el token ya no sirve, aunque no haya vencido
    public async Task CerrarSesionAsync(Guid jti, DateTime venceEn)
    {
        bool yaEsta = await contexto.TokensRevocados.AnyAsync(t => t.Jti == jti);
        if (!yaEsta)
        {
            contexto.TokensRevocados.Add(new TokenRevocado { Jti = jti, ExpiraEn = venceEn });
            await contexto.SaveChangesAsync();
        }
    }

    // La usa Program.cs al validar cada token: ¿fue cerrado o su usuario ya no está activo?
    public async Task<string?> RevisarTokenAsync(Guid? jti, int? idUsuario)
    {
        if (jti == null || idUsuario == null) return "INVALIDO";
        if (await contexto.TokensRevocados.AnyAsync(t => t.Jti == jti)) return "REVOCADO";
        if (!await contexto.Usuarios.AnyAsync(u => u.Id == idUsuario && u.Estado == "active")) return "INACTIVO";
        return null;
    }
}