using TributarioCo.Dominio;

namespace TributarioCo.Pruebas;

public class NitPruebas
{
    [Theory]
    [InlineData("800197268", 4)] // DIAN
    [InlineData("890903938", 8)]
    [InlineData("800.197.268", 4)] // como se copia de una factura
    [InlineData(" 890 903 938 ", 8)]
    public void Calcula_el_digito_de_verificacion(string nit, int esperado) =>
        Assert.Equal(esperado, Nit.DigitoVerificacion(nit));

    [Theory]
    [InlineData("800197268-4", true)]
    [InlineData("8001972684", true)]
    [InlineData("800197268-5", false)]
    [InlineData("4", false)]
    public void Valida_un_nit_con_su_digito(string nitConDigito, bool esperado) =>
        Assert.Equal(esperado, Nit.EsValido(nitConDigito));

    // Invariante: el DV calculado siempre valida. Cubre los residuos 0 y 1,
    // la rama que más se equivoca al implementar el algoritmo.
    [Fact]
    public void Todo_nit_con_su_digito_calculado_es_valido()
    {
        var aleatorio = new Random(20261228);
        var residuosVistos = new HashSet<int>();
        for (var i = 0; i < 5000; i++)
        {
            var nit = aleatorio.NextInt64(1, 999_999_999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var dv = Nit.DigitoVerificacion(nit);
            residuosVistos.Add(dv);
            Assert.True(Nit.EsValido($"{nit}-{dv}"), nit);
        }

        Assert.Equal(Enumerable.Range(0, 10), residuosVistos.Order());
    }

    [Theory]
    [InlineData("")]
    [InlineData("80019726A")]
    [InlineData("1234567890123456")] // 16 dígitos: más que los pesos oficiales
    public void Rechaza_entradas_que_no_son_un_nit(string nit) =>
        Assert.Throws<ArgumentException>(() => Nit.DigitoVerificacion(nit));
}
