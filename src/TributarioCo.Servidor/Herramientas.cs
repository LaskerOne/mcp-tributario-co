using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using TributarioCo.Dominio;

namespace TributarioCo.Servidor;

/// <summary>
/// Herramientas MCP. Cada una es una capa delgada: valida la entrada, llama al
/// dominio y traduce los errores a un mensaje que el modelo pueda explicarle al
/// usuario. Ninguna regla tributaria vive aquí.
/// </summary>
[McpServerToolType]
public static class Herramientas
{
    // Colombia no tiene horario de verano: UTC-5 todo el año.
    private static readonly TimeSpan HoraColombia = TimeSpan.FromHours(-5);

    [McpServerTool(Name = "digito_verificacion_nit", ReadOnly = true, Idempotent = true)]
    [Description("Calcula el dígito de verificación (DV) de un NIT colombiano con el algoritmo de la DIAN.")]
    public static ResultadoDv DigitoVerificacion(
        [Description("NIT sin dígito de verificación. Acepta puntos y espacios, p. ej. 800.197.268")] string nit)
    {
        var dv = Errores.Traducir(() => Nit.DigitoVerificacion(nit));
        return new ResultadoDv(nit, dv);
    }

    [McpServerTool(Name = "validar_nit", ReadOnly = true, Idempotent = true)]
    [Description("Dice si un NIT escrito con su dígito de verificación al final es válido.")]
    public static ResultadoValidacion ValidarNit(
        [Description("NIT con su DV al final, con o sin guion, p. ej. 800197268-4")] string nitConDigito) =>
        new(nitConDigito, Errores.Traducir(() => Nit.EsValido(nitConDigito)));

    [McpServerTool(Name = "festivos_colombia", ReadOnly = true, Idempotent = true)]
    [Description("Lista los festivos de Colombia de un año (Ley 51 de 1983), con fecha y nombre.")]
    public static IReadOnlyList<Festivo> FestivosColombia(
        [Description("Año, p. ej. 2027")] int anio) =>
        Errores.Traducir(() => Festivos.DelAnio(anio));

    [McpServerTool(Name = "es_dia_habil", ReadOnly = true, Idempotent = true)]
    [Description("Dice si una fecha es día hábil en Colombia (lunes a viernes, no festivo).")]
    public static ResultadoDiaHabil EsDiaHabil(
        [Description("Fecha en formato AAAA-MM-DD")] string fecha)
    {
        var dia = LeerFecha(fecha);
        var festivo = Errores.Traducir(() => Festivos.DelAnio(dia.Year)).FirstOrDefault(f => f.Fecha == dia);
        return new ResultadoDiaHabil(dia, Festivos.EsDiaHabil(dia), festivo?.Nombre);
    }

    [McpServerTool(Name = "sumar_dias_habiles", ReadOnly = true, Idempotent = true)]
    [Description("Cuenta N días hábiles en Colombia desde una fecha, sin contar el día de partida, " +
                 "como se cuentan los términos legales. Con N negativo cuenta hacia atrás.")]
    public static ResultadoPlazo SumarDiasHabiles(
        [Description("Fecha de partida, AAAA-MM-DD")] string desde,
        [Description("Días hábiles a contar")] int dias)
    {
        var inicio = LeerFecha(desde);
        return new ResultadoPlazo(inicio, dias, Errores.Traducir(() => Festivos.SumarDiasHabiles(inicio, dias)));
    }

    [McpServerTool(Name = "uvt_a_pesos", ReadOnly = true, Idempotent = true)]
    [Description("Convierte una cantidad de UVT a pesos con el valor oficial de la UVT del año. " +
                 "Sin redondeo: cada norma define cómo redondear su cifra.")]
    public static ResultadoUvt UvtAPesos(
        [Description("Cantidad de UVT, p. ej. 1400")] decimal uvt,
        [Description("Año de la UVT, p. ej. 2026")] int anio)
    {
        var valor = Errores.Traducir(() => Uvt.Del(anio));
        return new ResultadoUvt(uvt, uvt * valor.Pesos, valor);
    }

    [McpServerTool(Name = "pesos_a_uvt", ReadOnly = true, Idempotent = true)]
    [Description("Convierte pesos a UVT con el valor oficial de la UVT del año.")]
    public static ResultadoUvt PesosAUvt(
        [Description("Monto en pesos colombianos")] decimal pesos,
        [Description("Año de la UVT, p. ej. 2026")] int anio)
    {
        var valor = Errores.Traducir(() => Uvt.Del(anio));
        return new ResultadoUvt(Math.Round(pesos / valor.Pesos, 4), pesos, valor);
    }

    [McpServerTool(Name = "consultar_trm", ReadOnly = true, OpenWorld = true)]
    [Description("Consulta la TRM (pesos por dólar) vigente en una fecha. Sin fecha, la de hoy en Colombia.")]
    public static async Task<Trm> ConsultarTrm(
        IFuenteTrm fuente,
        TimeProvider reloj,
        [Description("Fecha AAAA-MM-DD; si se omite, hoy")] string? fecha = null,
        CancellationToken cancelacion = default)
    {
        var dia = string.IsNullOrWhiteSpace(fecha)
            ? DateOnly.FromDateTime(reloj.GetUtcNow().ToOffset(HoraColombia).DateTime)
            : LeerFecha(fecha);

        Trm? trm;
        try
        {
            trm = await fuente.VigenteEnAsync(dia, cancelacion).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new McpException($"No se pudo consultar la TRM en datos.gov.co: {ex.Message}");
        }

        return trm ?? throw new McpException(
            $"datos.gov.co no tiene TRM para {dia:yyyy-MM-dd}. La TRM se publica el día hábil anterior; " +
            "una fecha futura no la tiene todavía.");
    }

    private static DateOnly LeerFecha(string texto) =>
        DateOnly.TryParseExact(texto.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
            ? fecha
            : throw new McpException($"Fecha inválida \"{texto}\": usa el formato AAAA-MM-DD.");
}

public sealed record ResultadoDv(string Nit, int DigitoVerificacion);

public sealed record ResultadoValidacion(string NitConDigito, bool EsValido);

public sealed record ResultadoDiaHabil(DateOnly Fecha, bool EsHabil, string? Festivo);

public sealed record ResultadoPlazo(DateOnly Desde, int DiasHabiles, DateOnly Resultado);

public sealed record ResultadoUvt(decimal Uvt, decimal Pesos, ValorUvt ValorUvt);

/// <summary>
/// El SDK oculta al cliente el mensaje de una excepción cualquiera y solo
/// muestra el de <see cref="McpException"/>. Los errores de entrada del dominio
/// se traducen para que el modelo sepa qué corregir.
/// </summary>
internal static class Errores
{
    public static T Traducir<T>(Func<T> accion)
    {
        try
        {
            return accion();
        }
        catch (Exception ex) when (ex is ArgumentException or AnioSinUvtException)
        {
            throw new McpException(ex.Message, ex);
        }
    }
}
