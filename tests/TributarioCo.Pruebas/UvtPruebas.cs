using TributarioCo.Dominio;

namespace TributarioCo.Pruebas;

public class UvtPruebas
{
    [Fact]
    public void Convierte_uvt_a_pesos_con_el_valor_del_anio() =>
        Assert.Equal(73_323_600m, Uvt.APesos(1_400m, 2026));

    [Fact]
    public void Ida_y_vuelta_conserva_el_monto() =>
        Assert.Equal(1_400m, Uvt.AUvt(Uvt.APesos(1_400m, 2025), 2025));

    // Un año sin resolución definitiva no se inventa ni se extrapola.
    [Fact]
    public void Un_anio_sin_resolucion_falla_y_dice_cuales_hay()
    {
        var error = Assert.Throws<AnioSinUvtException>(() => Uvt.Del(2027));
        Assert.Contains("2026", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cada_valor_cita_su_resolucion_y_sube_frente_al_anterior()
    {
        var valores = Uvt.AniosDisponibles.Order().Select(Uvt.Del).ToList();
        Assert.All(valores, v => Assert.StartsWith("Resolución DIAN", v.Fuente, StringComparison.Ordinal));
        Assert.All(valores.Zip(valores.Skip(1)), par => Assert.True(par.Second.Pesos > par.First.Pesos));
    }
}
