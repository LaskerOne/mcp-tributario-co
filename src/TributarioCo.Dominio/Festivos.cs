namespace TributarioCo.Dominio;

public sealed record Festivo(DateOnly Fecha, string Nombre);

/// <summary>
/// Festivos de Colombia según la Ley 51 de 1983 ("Ley Emiliani"): seis fijos,
/// siete que se trasladan al lunes siguiente y cinco que dependen de la Pascua.
/// Se calculan en vez de guardarse en una tabla para que sirvan para cualquier
/// año sin mantenimiento.
/// </summary>
public static class Festivos
{
    public const string SeparadorNombres = " / ";

    public static IReadOnlyList<Festivo> DelAnio(int anio)
    {
        if (anio is < 1984 or > 2200)
        {
            throw new ArgumentOutOfRangeException(nameof(anio), anio, "La Ley 51 de 1983 rige desde 1984.");
        }

        var pascua = DomingoDePascua(anio);
        var festivos = new List<Festivo>
        {
            new(new DateOnly(anio, 1, 1), "Año Nuevo"),
            new(AlLunes(new DateOnly(anio, 1, 6)), "Día de los Reyes Magos"),
            new(AlLunes(new DateOnly(anio, 3, 19)), "Día de San José"),
            new(pascua.AddDays(-3), "Jueves Santo"),
            new(pascua.AddDays(-2), "Viernes Santo"),
            new(new DateOnly(anio, 5, 1), "Día del Trabajo"),
            new(AlLunes(pascua.AddDays(39)), "Ascensión del Señor"),
            new(AlLunes(pascua.AddDays(60)), "Corpus Christi"),
            new(AlLunes(pascua.AddDays(68)), "Sagrado Corazón de Jesús"),
            new(AlLunes(new DateOnly(anio, 6, 29)), "San Pedro y San Pablo"),
            new(new DateOnly(anio, 7, 20), "Día de la Independencia"),
            new(new DateOnly(anio, 8, 7), "Batalla de Boyacá"),
            new(AlLunes(new DateOnly(anio, 8, 15)), "Asunción de la Virgen"),
            new(AlLunes(new DateOnly(anio, 10, 12)), "Día de la Raza"),
            new(AlLunes(new DateOnly(anio, 11, 1)), "Día de Todos los Santos"),
            new(AlLunes(new DateOnly(anio, 11, 11)), "Independencia de Cartagena"),
            new(new DateOnly(anio, 12, 8), "Inmaculada Concepción"),
            new(new DateOnly(anio, 12, 25), "Navidad"),
        };

        // Dos festivos trasladables pueden caer el mismo lunes (Sagrado Corazón y
        // San Pedro, por ejemplo). La ley no compensa el día perdido: queda un
        // solo festivo con los dos nombres.
        return
        [
            .. festivos
                .GroupBy(f => f.Fecha)
                .OrderBy(g => g.Key)
                .Select(g => new Festivo(g.Key, string.Join(SeparadorNombres, g.Select(f => f.Nombre)))),
        ];
    }

    public static bool EsFestivo(DateOnly fecha) => DelAnio(fecha.Year).Any(f => f.Fecha == fecha);

    /// <summary>Hábil = de lunes a viernes y no festivo.</summary>
    public static bool EsDiaHabil(DateOnly fecha) =>
        fecha.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !EsFestivo(fecha);

    /// <summary>
    /// Fecha que resulta de contar <paramref name="dias"/> días hábiles después
    /// de <paramref name="desde"/>, sin contar el día de partida: así se cuentan
    /// los términos en días hábiles (por ejemplo, "dentro de los 10 días hábiles
    /// siguientes"). Con días negativos cuenta hacia atrás.
    /// </summary>
    public static DateOnly SumarDiasHabiles(DateOnly desde, int dias)
    {
        if (Math.Abs(dias) > 3650)
        {
            throw new ArgumentOutOfRangeException(nameof(dias), dias, "Máximo 3650 días hábiles.");
        }

        var paso = Math.Sign(dias);
        var fecha = desde;
        for (var restantes = Math.Abs(dias); restantes > 0;)
        {
            fecha = fecha.AddDays(paso);
            if (EsDiaHabil(fecha))
            {
                restantes--;
            }
        }

        return fecha;
    }

    private static DateOnly AlLunes(DateOnly fecha)
    {
        var faltan = ((int)DayOfWeek.Monday - (int)fecha.DayOfWeek + 7) % 7;
        return fecha.AddDays(faltan);
    }

    // Algoritmo anónimo gregoriano (Meeus/Jones/Butcher).
    internal static DateOnly DomingoDePascua(int anio)
    {
        var a = anio % 19;
        var b = anio / 100;
        var c = anio % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = ((19 * a) + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + (2 * e) + (2 * i) - h - k) % 7;
        var m = (a + (11 * h) + (22 * l)) / 451;
        var mes = (h + l - (7 * m) + 114) / 31;
        var dia = ((h + l - (7 * m) + 114) % 31) + 1;
        return new DateOnly(anio, mes, dia);
    }
}
