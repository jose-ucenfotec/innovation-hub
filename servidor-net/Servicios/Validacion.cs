// Servicios/Validacion.cs · Las revisiones que comparten los servicios (antes: validators/comunes.js).
// Cada Revisar… devuelve el mensaje de error, o null si el valor está bien.
using System.Text.RegularExpressions;
using InnovationHubApi.Dtos;

namespace InnovationHubApi.Servicios;

public static class Validacion
{
    public const string Obligatorio = "Este campo es obligatorio.";
    public const string OpcionInvalida = "Elegí una opción válida.";

    private static readonly Regex RegexCorreo = new Regex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$");

    // Texto obligatorio entre min y max caracteres, sin contar los espacios del inicio y del final
    public static string? RevisarLargo(string? valor, int min, int max)
    {
        if (valor == null) return Obligatorio;
        int largo = valor.Trim().Length;
        if (largo < min) return $"Debe tener al menos {min} caracteres.";
        if (largo > max) return $"No debe superar los {max} caracteres.";
        return null;
    }

    public static string? RevisarCorreo(string? valor)
    {
        if (valor == null) return Obligatorio;
        if (valor.Trim().Length > 120) return "No debe superar los 120 caracteres.";
        if (!RegexCorreo.IsMatch(valor.Trim())) return "Ingresá un correo válido.";
        return null;
    }

    // El correo se guarda y se busca siempre en minúsculas
    public static string LimpiarCorreo(string? valor)
    {
        return (valor ?? "").Trim().ToLowerInvariant();
    }

    public static string? Limpiar(string? valor)
    {
        return valor?.Trim();
    }

    // ── La dirección (?page=2&type=idea…): todo llega como texto ──

    // page ≥ 1 (1 por defecto); size ≥ 1 (12 por defecto, tope 50). Como revisarPaginacion de Express.
    public static (int Page, int Size) RevisarPaginacion(string? page, string? size, List<DetalleCampo> errores)
    {
        int pagina = 1, tamano = 12;
        if (page != null)
        {
            if (!int.TryParse(page, out pagina)) Agregar(errores, "page", "Debe ser un número entero.");
            else if (pagina < 1) Agregar(errores, "page", "Debe ser 1 o mayor.");
        }
        if (size != null)
        {
            if (!int.TryParse(size, out tamano)) Agregar(errores, "size", "Debe ser un número entero.");
            else if (tamano < 1) Agregar(errores, "size", "Debe ser 1 o mayor.");
        }
        return (pagina, Math.Min(tamano, 50));
    }

    // Filtro de texto opcional (?q=, ?skill=…): el texto limpio, o null
    public static string? RevisarFiltro(string? valor, string campo, int max, List<DetalleCampo> errores)
    {
        if (valor == null) return null;
        if (valor.Trim().Length > max)
        {
            Agregar(errores, campo, $"Debe ser un texto de hasta {max} caracteres.");
            return null;
        }
        return valor.Trim();
    }

    // Filtro opcional con valores fijos (?type=idea, ?status=pending…)
    public static string? RevisarOpcion(string? valor, string campo, List<string> opciones, List<DetalleCampo> errores)
    {
        if (valor == null) return null;
        if (!opciones.Contains(valor))
        {
            Agregar(errores, campo, OpcionInvalida);
            return null;
        }
        return valor;
    }

    // Un identificador numérico en la dirección (?owner=3, ?initiativeId=2)
    public static int? RevisarId(string? valor, string campo, List<DetalleCampo> errores)
    {
        if (valor == null) return null;
        if (!int.TryParse(valor, out int id) || id < 1)
        {
            Agregar(errores, campo, "Identificador inválido.");
            return null;
        }
        return id;
    }

    // Agrega un error a la lista solo si hay mensaje (mantiene el orden en que se revisó, como Express)
    public static void Agregar(List<DetalleCampo> errores, string campo, string? mensaje)
    {
        if (mensaje != null) errores.Add(new DetalleCampo(campo, mensaje));
    }
}