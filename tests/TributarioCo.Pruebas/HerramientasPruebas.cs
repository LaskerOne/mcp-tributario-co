using ModelContextProtocol;
using TributarioCo.Servidor;

namespace TributarioCo.Pruebas;

// Las herramientas no tienen reglas propias; lo que se prueba aquí es que
// traducen bien la entrada y los errores para el modelo.
public class HerramientasPruebas
{
    [Fact]
    public void Un_error_de_entrada_llega_al_modelo_como_McpException()
    {
        var error = Assert.Throws<McpException>(() => Herramientas.UvtAPesos(10, 2027));
        Assert.Contains("2027", error.Message, StringComparison.Ordinal);
        Assert.Throws<McpException>(() => Herramientas.DigitoVerificacion("abc"));
    }

    [Theory]
    [InlineData("27/12/2026")]
    [InlineData("2026-13-01")]
    public void Una_fecha_mal_escrita_pide_el_formato_correcto(string fecha)
    {
        var error = Assert.Throws<McpException>(() => Herramientas.EsDiaHabil(fecha));
        Assert.Contains("AAAA-MM-DD", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Es_dia_habil_dice_el_nombre_del_festivo()
    {
        var resultado = Herramientas.EsDiaHabil("2026-12-25");
        Assert.False(resultado.EsHabil);
        Assert.Equal("Navidad", resultado.Festivo);
    }

    [Fact]
    public void Pesos_a_uvt_cita_la_resolucion()
    {
        var resultado = Herramientas.PesosAUvt(52_374m, 2026);
        Assert.Equal(1m, resultado.Uvt);
        Assert.Contains("000238", resultado.ValorUvt.Fuente, StringComparison.Ordinal);
    }
}
