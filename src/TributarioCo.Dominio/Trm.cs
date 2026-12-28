namespace TributarioCo.Dominio;

/// <summary>
/// Tasa Representativa del Mercado. Una TRM cubre un rango de fechas: la del
/// viernes suele regir el fin de semana y el festivo siguiente.
/// </summary>
public sealed record Trm(decimal PesosPorDolar, DateOnly VigenteDesde, DateOnly VigenteHasta, string Fuente);

/// <summary>
/// De dónde sale la TRM. Es un puerto: el dominio no sabe si viene de datos
/// abiertos, de un banco o de un archivo de prueba.
/// </summary>
public interface IFuenteTrm
{
    /// <returns>La TRM vigente en esa fecha, o null si la fuente no la tiene (fecha futura).</returns>
    Task<Trm?> VigenteEnAsync(DateOnly fecha, CancellationToken cancelacion);
}
