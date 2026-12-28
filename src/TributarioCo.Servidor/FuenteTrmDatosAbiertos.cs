using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using TributarioCo.Dominio;

namespace TributarioCo.Servidor;

/// <summary>
/// TRM del conjunto "Tasa de Cambio Representativa del Mercado - Histórico"
/// de datos.gov.co, que publica la Superintendencia Financiera. Es público y
/// sin llave, por eso se eligió sobre los servicios SOAP del Banco de la República.
/// </summary>
internal sealed class FuenteTrmDatosAbiertos(HttpClient http) : IFuenteTrm
{
    internal const string Conjunto = "resource/32sa-8pi3.json";
    private const string NombreFuente = "Superintendencia Financiera vía datos.gov.co";

    public async Task<Trm?> VigenteEnAsync(DateOnly fecha, CancellationToken cancelacion)
    {
        // SoQL: la fila cuyo rango de vigencia contiene la fecha.
        var dia = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var consulta = Uri.EscapeDataString($"vigenciadesde <= '{dia}T00:00:00' AND vigenciahasta >= '{dia}T00:00:00'");
        var filas = await http.GetFromJsonAsync<FilaTrm[]>(
            $"{Conjunto}?$where={consulta}&$limit=1", cancelacion).ConfigureAwait(false);

        if (filas is not [var fila, ..])
        {
            return null;
        }

        return new Trm(
            decimal.Parse(fila.Valor, NumberStyles.Number, CultureInfo.InvariantCulture),
            DateOnly.FromDateTime(fila.VigenciaDesde),
            DateOnly.FromDateTime(fila.VigenciaHasta),
            NombreFuente);
    }

    // El API devuelve el valor como texto ("3386.6") para no perder precisión.
    private sealed record FilaTrm(
        [property: JsonPropertyName("valor")] string Valor,
        [property: JsonPropertyName("vigenciadesde")] DateTime VigenciaDesde,
        [property: JsonPropertyName("vigenciahasta")] DateTime VigenciaHasta);
}
