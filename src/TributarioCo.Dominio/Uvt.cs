namespace TributarioCo.Dominio;

public sealed record ValorUvt(int Anio, decimal Pesos, string Fuente);

/// <summary>
/// Unidad de Valor Tributario (art. 868 del Estatuto Tributario). La DIAN la
/// fija cada año por resolución, así que es dato y no fórmula.
/// </summary>
/// <remarks>
/// Solo se agregan valores con resolución definitiva. Un proyecto de
/// resolución no cuenta: si el servidor respondiera con una cifra propuesta,
/// alguien la usaría para declarar.
/// </remarks>
public static class Uvt
{
    private static readonly Dictionary<int, ValorUvt> Valores = new[]
    {
        new ValorUvt(2024, 47_065m, "Resolución DIAN 000187 de 2023"),
        new ValorUvt(2025, 49_799m, "Resolución DIAN 000193 de 2024"),
        new ValorUvt(2026, 52_374m, "Resolución DIAN 000238 de 2025"),
    }.ToDictionary(v => v.Anio);

    public static IReadOnlyCollection<int> AniosDisponibles => Valores.Keys;

    public static ValorUvt Del(int anio) =>
        Valores.TryGetValue(anio, out var valor)
            ? valor
            : throw new AnioSinUvtException(anio, Valores.Keys);

    /// <summary>Conversión exacta, sin redondeo: cada norma dice cómo redondear su cifra.</summary>
    public static decimal APesos(decimal uvt, int anio) => uvt * Del(anio).Pesos;

    public static decimal AUvt(decimal pesos, int anio) => pesos / Del(anio).Pesos;
}

public sealed class AnioSinUvtException(int anio, IEnumerable<int> disponibles)
    : Exception($"No hay UVT oficial para {anio}. Años disponibles: {string.Join(", ", disponibles.Order())}.")
{
    public int Anio { get; } = anio;
}
