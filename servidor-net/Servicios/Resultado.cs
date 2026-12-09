// Servicios/Resultado.cs · Lo que devuelve un servicio cuando la operación puede terminar de varias formas.
// Es la idea de ResultadoOperacion de la Veterinaria (Hecho, NoExiste, SinPermiso), con los casos del contrato.
// El servicio decide QUÉ pasó (y arma el error con el código y el mensaje del contrato);
// el controlador lo traduce al código HTTP (Controllers/Respuestas.cs).
using InnovationHubApi.Dtos;

namespace InnovationHubApi.Servicios;

public enum TipoResultado
{
    Hecho,          // 200 con el dato
    Creado,         // 201 con el dato
    SinContenido,   // 204
    Invalido,       // 400: datos inválidos
    NoAutenticado,  // 401: hace falta iniciar sesión
    SinPermiso,     // 403: hay sesión, pero no hay permiso
    NoExiste,       // 404: no existe o no es visible para quien pregunta
    Conflicto       // 409: el estado actual impide la operación
}

public record Resultado<T>(TipoResultado Tipo, T? Valor = default, RespuestaError? Error = null)
{
    public static Resultado<T> Hecho(T valor) => new Resultado<T>(TipoResultado.Hecho, valor);
    public static Resultado<T> Creado(T valor) => new Resultado<T>(TipoResultado.Creado, valor);
    public static Resultado<T> SinContenido() => new Resultado<T>(TipoResultado.SinContenido);
    public static Resultado<T> Invalido(List<DetalleCampo> detalles) => new Resultado<T>(TipoResultado.Invalido, default, Errores.Validacion(detalles));
    public static Resultado<T> NoAutenticado(string mensaje) => new Resultado<T>(TipoResultado.NoAutenticado, default, Errores.NoAutenticado(mensaje));
    public static Resultado<T> SinPermiso(string mensaje) => new Resultado<T>(TipoResultado.SinPermiso, default, Errores.Prohibido(mensaje));
    public static Resultado<T> NoExiste(string mensaje = "El recurso no existe.") => new Resultado<T>(TipoResultado.NoExiste, default, Errores.NoEncontrado(mensaje));
    public static Resultado<T> Conflicto(string codigo, string mensaje) => new Resultado<T>(TipoResultado.Conflicto, default, Errores.Conflicto(codigo, mensaje));

    // Para pasar un error de un tipo de resultado a otro (por ejemplo, de una revisión de permisos)
    public Resultado<TOtro> Como<TOtro>() => new Resultado<TOtro>(Tipo, default, Error);
    public bool EsError => Error != null;
}