using System.Net;
using System.Text;
using ModelContextProtocol;
using TributarioCo.Dominio;
using TributarioCo.Servidor;

namespace TributarioCo.Pruebas;

public class TrmPruebas
{
    [Fact]
    public async Task Lee_la_trm_vigente_y_consulta_por_rango_de_vigencia()
    {
        var api = new ApiFalsa("""
            [{"valor":"3386.6","unidad":"COP","vigenciadesde":"2026-12-25T00:00:00.000","vigenciahasta":"2026-12-28T00:00:00.000"}]
            """);
        var fuente = new FuenteTrmDatosAbiertos(new HttpClient(api) { BaseAddress = new Uri("https://datos.test/") });

        var trm = await fuente.VigenteEnAsync(new DateOnly(2026, 12, 27), CancellationToken.None);

        Assert.NotNull(trm);
        Assert.Equal(3386.6m, trm.PesosPorDolar);
        Assert.Equal(new DateOnly(2026, 12, 25), trm.VigenteDesde);
        Assert.Equal(new DateOnly(2026, 12, 28), trm.VigenteHasta);
        var consulta = Uri.UnescapeDataString(api.UltimaUrl!.Query);
        Assert.Contains("vigenciadesde <= '2026-12-27T00:00:00'", consulta, StringComparison.Ordinal);
        Assert.Contains("vigenciahasta >= '2026-12-27T00:00:00'", consulta, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sin_filas_no_hay_trm()
    {
        var fuente = new FuenteTrmDatosAbiertos(new HttpClient(new ApiFalsa("[]")) { BaseAddress = new Uri("https://datos.test/") });
        Assert.Null(await fuente.VigenteEnAsync(new DateOnly(2030, 1, 1), CancellationToken.None));
    }

    // A las 10 p. m. del 27 en Colombia ya es 28 en UTC: "hoy" es el 27.
    [Fact]
    public async Task Sin_fecha_consulta_el_dia_de_hoy_en_Colombia()
    {
        var fuente = new FuenteFalsa();
        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 28, 3, 0, 0, TimeSpan.Zero));

        await Herramientas.ConsultarTrm(fuente, reloj);

        Assert.Equal(new DateOnly(2026, 12, 27), fuente.FechaPedida);
    }

    [Fact]
    public async Task Una_fecha_sin_trm_da_un_error_que_el_modelo_puede_explicar()
    {
        var error = await Assert.ThrowsAsync<McpException>(() =>
            Herramientas.ConsultarTrm(new FuenteFalsa { Responde = null }, TimeProvider.System, "2030-01-01"));
        Assert.Contains("2030-01-01", error.Message, StringComparison.Ordinal);
    }

    private sealed class ApiFalsa(string json) : HttpMessageHandler
    {
        public Uri? UltimaUrl { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            UltimaUrl = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class FuenteFalsa : IFuenteTrm
    {
        public DateOnly? FechaPedida { get; private set; }

        public Trm? Responde { get; init; } = new(4000m, default, default, "prueba");

        public Task<Trm?> VigenteEnAsync(DateOnly fecha, CancellationToken cancelacion)
        {
            FechaPedida = fecha;
            return Task.FromResult(Responde);
        }
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }
}
